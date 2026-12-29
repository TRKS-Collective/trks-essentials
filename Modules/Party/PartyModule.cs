using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TrksEssentials.Shared;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.API.Util;

namespace TrksEssentials.Modules.Party;

/// <summary>
/// /party opens a window for the player groups of the game. There is no second list of groups: the window shows what the
/// game knows and runs the commands of /group, so both always match and the rules of the game stay in force.
/// </summary>
public sealed class PartyModule : IEssentialsModule
{
    private const string SelectedKey = "trksessentials:party";
    private const int RefreshMs = 1000;

    private readonly ICoreServerAPI api;
    private readonly PartyConfig config;
    private readonly ClientPresence clients;
    private readonly ILogger logger;

    // Players with an open window and what they were sent last.
    private readonly Dictionary<string, byte[]> viewers = new();
    private IServerNetworkChannel? channel;
    private GroupInvites? invites;
    private long refreshListener;

    public PartyModule(ICoreServerAPI api, PartyConfig config, ClientPresence clients, ILogger logger)
    {
        this.api = api;
        this.config = config;
        this.clients = clients;
        this.logger = logger;
    }

    public string Name => "Party";
    public bool Enabled => config.Enabled;
    public string[] Commands => ["party"];

    public void Start()
    {
        invites = new GroupInvites(api, logger);

        channel = api.Network.RegisterChannel(PartyNetwork.ChannelName);
        foreach (var type in PartyNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<PartyRequest>(OnRequest);

        api.ChatCommands.Create("party")
            .WithDescription(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:party-description"))
            .RequiresPrivilege(Privilege.chat)
            .RequiresPlayer()
            .HandleWith(OnCommand);

        api.Event.PlayerDisconnect += OnDisconnect;
        refreshListener = api.Event.RegisterGameTickListener(_ => Refresh(), RefreshMs);
    }

    public void Dispose()
    {
        api.Event.PlayerDisconnect -= OnDisconnect;
        api.Event.UnregisterGameTickListener(refreshListener);
    }

    private void OnDisconnect(IServerPlayer player) => viewers.Remove(player.PlayerUID);

    private TextCommandResult OnCommand(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!; // guaranteed by RequiresPlayer()
        if (clients.HasMod(player))
        {
            Open(player);
            return TextCommandResult.Success();
        }

        // Without the mod there is no window, so show the members here.
        var state = BuildState(player);
        if (state.SelectedId == 0) return TextCommandResult.Success(player.Translate("party-chat-none"));

        var text = new StringBuilder(player.Translate("party-chat-members", state.Groups.First(group => group.Id == state.SelectedId).Name));
        foreach (var member in state.Members) text.Append($"\n{member.Name} ({player.Translate(PartyTexts.MemberHint(member))})");
        return TextCommandResult.Success(text.Append('\n').Append(player.Translate("party-chat-hint")).ToString());
    }

    private void Open(IServerPlayer player)
    {
        viewers[player.PlayerUID] = [];
        SendState(player);
    }

    /// <summary>Changes also come from /group, from other players and from joining and leaving, so the open windows are compared once per second.</summary>
    private void Refresh()
    {
        foreach (var player in api.World.AllOnlinePlayers.OfType<IServerPlayer>()) invites!.RemoveAccepted(player);

        foreach (string uid in viewers.Keys.ToList())
        {
            if (api.World.PlayerByUid(uid) is IServerPlayer player) SendState(player);
        }
    }

    private void SendState(IServerPlayer player)
    {
        if (!viewers.TryGetValue(player.PlayerUID, out var last)) return;
        var state = BuildState(player);
        byte[] data = SerializerUtil.Serialize(state);
        if (data.AsSpan().SequenceEqual(last)) return;
        viewers[player.PlayerUID] = data;
        channel!.SendPacket(state, player);
    }

    private PartyState BuildState(IServerPlayer player)
    {
        var groups = PlayerGroups.Of(api, player).OrderBy(group => group.Name, StringComparer.OrdinalIgnoreCase).ToList();
        int selected = player.GetModData(SelectedKey, 0);
        if (!groups.Exists(group => group.Uid == selected)) selected = groups.FirstOrDefault()?.Uid ?? 0;

        var state = new PartyState
        {
            SelectedId = selected,
            Groups = groups.Select(group => new PartyGroup { Id = group.Uid, Name = group.Name, OwnRank = PlayerGroups.RankOf(player.ServerData, group.Uid) }).ToList(),
            Invites = api.Groups.PlayerGroupsById.Values
                .Where(group => invites!.Has(group.Uid, player.PlayerUID) && PlayerGroups.RankOf(player.ServerData, group.Uid) == EnumPlayerGroupMemberShip.None)
                .Select(group => new PartyGroup { Id = group.Uid, Name = group.Name })
                .ToList()
        };
        if (selected == 0) return state;

        var members = PlayerGroups.MembersOf(api, selected).ToList();
        state.Members = members
            .Where(data => !string.IsNullOrEmpty(data.LastKnownPlayername))
            .Select(data => new PartyMember { Name = data.LastKnownPlayername, Rank = PlayerGroups.RankOf(data, selected), Online = IsOnline(data.PlayerUID) })
            .OrderByDescending(member => member.Online)
            .ThenByDescending(member => member.Rank)
            .ThenBy(member => member.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var memberIds = members.Select(data => data.PlayerUID).ToHashSet();
        state.Invitable = api.World.AllOnlinePlayers
            .Where(other => !memberIds.Contains(other.PlayerUID) && IsOnline(other.PlayerUID))
            .Select(other => other.PlayerName)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return state;
    }

    private void OnRequest(IServerPlayer player, PartyRequest request)
    {
        switch (request.Action)
        {
            case PartyAction.Open:
                Open(player);
                return;

            case PartyAction.Close:
                viewers.Remove(player.PlayerUID);
                return;

            case PartyAction.Select:
                player.SetModData(SelectedKey, request.GroupId);
                SendState(player);
                return;

            default:
                var (success, text) = Run(player, request.Action, request.GroupId, (request.Name ?? "").Trim());
                channel!.SendPacket(new PartyReply { Success = success, Text = text }, player);
                Refresh();
                return;
        }
    }

    private (bool Success, string Text) Run(IServerPlayer player, PartyAction action, int groupId, string name)
    {
        // The commands of the game split their arguments at spaces, so "a b" would mean something else there.
        bool needsName = action is PartyAction.Create or PartyAction.Rename or PartyAction.Invite or PartyAction.Kick or PartyAction.Promote or PartyAction.Demote;
        if (needsName && (name == "" || !name.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-'))) return (false, player.Translate("party-badname"));

        string groupName = api.Groups.PlayerGroupsById.TryGetValue(groupId, out var group) ? group.Name : "";
        if (action != PartyAction.Create && group == null) return (false, player.Translate("party-gone"));

        EnumPlayerGroupMemberShip OwnRank() => PlayerGroups.RankOf(player.ServerData, groupId);
        EnumPlayerGroupMemberShip OtherRank() => api.PlayerData.GetPlayerDataByLastKnownName(name) is { } other ? PlayerGroups.RankOf(other, groupId) : EnumPlayerGroupMemberShip.None;

        switch (action)
        {
            case PartyAction.Create:
            {
                var (_, error) = Execute(player, 0, $"create {name}");
                var created = PlayerGroups.Of(api, player).FirstOrDefault(own => own.OwnerUID == player.PlayerUID && own.Name == name);
                if (error != "" || created == null) return Failed(player, error);
                player.SetModData(SelectedKey, created.Uid);
                return (true, player.Translate("party-done-create", name));
            }

            case PartyAction.Rename:
            {
                var (_, error) = Execute(player, groupId, $"rename {name}");
                return error == "" && group!.Name == name ? (true, player.Translate("party-done-rename", name)) : Failed(player, error);
            }

            case PartyAction.Disband:
            {
                // The window has already asked. An error here only means that the question is still open from an earlier try.
                Execute(player, groupId, "disband");
                var (_, error) = Execute(player, groupId, "confirmdisband");
                return !api.Groups.PlayerGroupsById.ContainsKey(groupId) ? (true, player.Translate("party-done-disband", groupName)) : Failed(player, error);
            }

            case PartyAction.Leave:
            {
                var (_, error) = Execute(player, groupId, "leave");
                return OwnRank() == EnumPlayerGroupMemberShip.None ? (true, player.Translate("party-done-leave", groupName)) : Failed(player, error);
            }

            case PartyAction.Invite:
            {
                var (success, error) = Execute(player, groupId, $"invite {name}");
                return success ? (true, player.Translate("party-done-invite", name)) : Failed(player, error);
            }

            case PartyAction.Kick:
            {
                var (_, error) = Execute(player, groupId, $"kick {name}");
                if (error != "" || OtherRank() != EnumPlayerGroupMemberShip.None) return Failed(player, error);
                if (api.PlayerData.GetPlayerDataByLastKnownName(name) is { } kicked) invites!.Remove(groupId, kicked.PlayerUID);
                return (true, player.Translate("party-done-kick", name));
            }

            case PartyAction.Promote:
            {
                var (_, error) = Execute(player, groupId, $"op {name}");
                return error == "" && OtherRank() == EnumPlayerGroupMemberShip.Op ? (true, player.Translate("party-done-promote", name)) : Failed(player, error);
            }

            case PartyAction.Demote:
            {
                var (_, error) = Execute(player, groupId, $"deop {name}");
                return error == "" && OtherRank() == EnumPlayerGroupMemberShip.Member ? (true, player.Translate("party-done-demote", name)) : Failed(player, error);
            }

            case PartyAction.AcceptInvite:
            {
                if (!invites!.Has(groupId, player.PlayerUID)) return (false, player.Translate("party-noinvite"));
                var (_, error) = Execute(player, 0, $"acceptinvite {groupId}");
                if (OwnRank() == EnumPlayerGroupMemberShip.None) return Failed(player, error);
                invites.Remove(groupId, player.PlayerUID);
                player.SetModData(SelectedKey, groupId);
                return (true, player.Translate("party-done-accept", groupName));
            }

            case PartyAction.DeclineInvite:
                invites!.Remove(groupId, player.PlayerUID);
                return (true, player.Translate("party-done-decline", groupName));

            default:
                return (false, player.Translate("party-failed"));
        }
    }

    /// <summary>Runs /group as this player inside the chat of the group, so the game knows which one is meant. Checks all privileges.</summary>
    private (bool Success, string Error) Execute(IServerPlayer player, int groupId, string arguments)
    {
        var result = TextCommandResult.Error("");
        api.ChatCommands.Execute("group", new TextCommandCallingArgs
        {
            Caller = Caller.FromPlayer(player, groupId),
            RawArgs = new CmdArgs(arguments)
        }, answer => result = answer);

        if (result.Status == EnumCommandStatus.Success) return (true, "");
        string message = result.StatusMessage ?? "";
        return (false, message == "" ? player.Translate("party-failed") : Lang.GetL(player.LanguageCode, message, result.MessageParams ?? []));
    }

    private static (bool Success, string Text) Failed(IServerPlayer player, string error) => (false, error == "" ? player.Translate("party-failed") : error);

    private bool IsOnline(string uid) => api.World.PlayerByUid(uid) is IServerPlayer { ConnectionState: EnumClientState.Playing };
}
