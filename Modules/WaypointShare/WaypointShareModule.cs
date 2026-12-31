using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TrksCore.Api;
using TrksEssentials.ChatCompletion;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace TrksEssentials.Modules.WaypointShare;

/// <summary>
/// /wp-share copies waypoints to the map of other players, /wplist and /wpdel show and delete the own ones.
/// Players who installed the mod can also share from the map.
/// </summary>
public sealed class WaypointShareModule : IEssentialsModule
{
    private const int ConfirmSeconds = 30;
    private const int MaxChoices = 15;

    private readonly ICoreServerAPI api;
    private readonly ModCommands commands;
    private readonly WaypointShareConfig config;
    private readonly Dictionary<string, long> deleteAllUntilMs = new();
    private ReceivedWaypoints? received;
    private IServerNetworkChannel? channel;

    public WaypointShareModule(ICoreServerAPI api, ModCommands commands, WaypointShareConfig config)
    {
        this.api = api;
        this.commands = commands;
        this.config = config;
    }

    public string Name => "Waypoint sharing";
    public bool Enabled => config.Enabled;
    public string[] Commands => ["wp-share", "wplist", "wpdel"];

    public void Start()
    {
        received = new ReceivedWaypoints(api, () => Layer()?.Waypoints.Select(waypoint => waypoint.Guid));

        channel = api.Network.RegisterChannel(ShareNetwork.ChannelName);
        foreach (var type in ShareNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<ShareWindowRequest>(OnWindowRequest);
        channel.SetMessageHandler<ShareRequest>(OnShareRequest);

        api.Event.PlayerNowPlaying += SendWaypoints;

        var parsers = api.ChatCommands.Parsers;
        Register("wp-share", "share-description", OnShare).WithArgs(parsers.OptionalWord("all|id"), parsers.OptionalAll("player|group|all"));
        Register("wplist", "wplist-description", OnList).WithArgs(parsers.OptionalWordRange("all|shared", "all", "shared"));
        Register("wpdel", "wpdel-description", OnDelete).WithArgs(parsers.Word("id|all"));
    }

    public void OnSettingsChanged()
    {
        foreach (string command in Commands) commands.Get(command)?.RequiresPrivilege(config.RequiredPrivilege);
    }

    public void Dispose() => api.Event.PlayerNowPlaying -= SendWaypoints;

    public IEnumerable<Suggestion> Suggest(IServerPlayer player, string command, string[] arguments)
    {
        if (command == "wplist") return arguments.Length == 0 ? [new("all"), new("shared")] : [];

        if (arguments.Length == 0)
        {
            var own = Layer() is { } layer ? OwnedBy(layer, player) : [];
            return own.Select((waypoint, id) => new Suggestion(id.ToString(), waypoint.Title ?? "", SearchHint: true)).Prepend(new Suggestion("all"));
        }

        if (command != "wp-share" || arguments.Length > 1) return [];
        return Receivers(player).Select(receiver => new Suggestion(receiver.Name, player.Translate(HintKey(receiver)))).Append(new Suggestion("all", player.Translate("share-row-everyone")));
    }

    private IChatCommand Register(string command, string description, OnCommandDelegate handler)
        => commands.Add(command)
            .WithDescription(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{description}"))
            .RequiresPrivilege(config.RequiredPrivilege)
            .RequiresPlayer()
            .HandleWith(handler);

    /// <summary>The game only sends them once the map is open. The key for quick waypoints needs them earlier to find the next free name.</summary>
    private void SendWaypoints(IServerPlayer player)
    {
        if (ClientMods.Has(api, player, TrksEssentialsModSystem.LangDomain)) Layer()?.ResendWaypoints(player);
    }

    /// <summary>Null if maps are switched off in this world.</summary>
    private WaypointMapLayer? Layer()
        => api.World.Config.GetBool("allowMap", true)
            ? api.ModLoader.GetModSystem<WorldMapManager>()?.MapLayers.OfType<WaypointMapLayer>().FirstOrDefault()
            : null;

    /// <summary>The same order as in /waypoint list, so the numbers match.</summary>
    private static List<Waypoint> OwnedBy(WaypointMapLayer layer, IPlayer player)
        => layer.Waypoints.Where(waypoint => waypoint.OwningPlayerUid == player.PlayerUID).ToList();

    private TextCommandResult OnList(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!; // guaranteed by RequiresPlayer()
        if (Layer() is not { } layer) return Fail(player, "share-nomap");

        bool onlyReceived = args[0] as string == "shared";
        var text = new StringBuilder();
        int count = 0;
        foreach (var (id, waypoint) in OwnedBy(layer, player).Index())
        {
            string? sender = received!.SenderOf(waypoint.Guid);
            if (onlyReceived && sender == null) continue;

            var spawn = api.World.DefaultSpawnPosition;
            string line = player.Translate("wplist-line", id, Escape(waypoint.Title),
                (int)(waypoint.Position.X - spawn.X), (int)waypoint.Position.Y, (int)(waypoint.Position.Z - spawn.Z));
            if (sender != null) line += " " + player.Translate("wplist-from", sender);
            text.Append('\n').Append(line);
            count++;
        }

        if (count == 0) return Fail(player, onlyReceived ? "wplist-noneshared" : "share-none");
        return TextCommandResult.Success(player.Translate(onlyReceived ? "wplist-shared" : "wplist-all", count) + text);
    }

    private TextCommandResult OnDelete(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!;
        if (Layer() is not { } layer) return Fail(player, "share-nomap");

        var own = OwnedBy(layer, player);
        if (own.Count == 0) return Fail(player, "share-none");

        string which = (string)args[0];
        if (IsAll(which))
        {
            deleteAllUntilMs[player.PlayerUID] = api.World.ElapsedMilliseconds + ConfirmSeconds * 1000;
            return Success(player, "wpdel-confirm", own.Count, ConfirmSeconds);
        }

        if (which.Equals("confirm", StringComparison.OrdinalIgnoreCase))
        {
            if (!deleteAllUntilMs.Remove(player.PlayerUID, out long until) || api.World.ElapsedMilliseconds > until) return Fail(player, "wpdel-nothing");
            layer.Waypoints.RemoveAll(waypoint => waypoint.OwningPlayerUid == player.PlayerUID);
            layer.ResendWaypoints(player);
            return Success(player, "wpdel-all", own.Count);
        }

        if (!TryGetById(own, which, out var deleted)) return Fail(player, "share-badid", own.Count - 1);
        layer.Waypoints.Remove(deleted);
        layer.ResendWaypoints(player);
        return Success(player, "wpdel-one", Escape(deleted.Title));
    }

    private TextCommandResult OnShare(TextCommandCallingArgs args)
    {
        var sender = (IServerPlayer)args.Caller.Player!;
        if (Layer() is not { } layer) return Fail(sender, "share-nomap");

        var own = OwnedBy(layer, sender);
        if (own.Count == 0) return Fail(sender, "share-none");

        string which = (args[0] as string ?? "all").ToLowerInvariant();
        List<Waypoint> shared;
        if (IsAll(which)) shared = own;
        else if (TryGetById(own, which, out var waypoint)) shared = [waypoint];
        else return Fail(sender, "share-badid", own.Count - 1);

        string target = (args[1] as string ?? "").Trim();
        if (target == "")
        {
            // The window lets the player search for the name.
            if (!ClientMods.Has(api, sender, TrksEssentialsModSystem.LangDomain)) return Fail(sender, "share-usage");
            SendWindow(sender, own, IsAll(which) ? "" : shared[0].Guid);
            return TextCommandResult.Success();
        }

        var matches = IsAll(target) ? [new Receiver(ShareTarget.Everyone, "", false)] : Search(sender, target);
        if (matches.Count == 0) return Fail(sender, "share-unknown", Escape(target));
        if (matches.Count > 1) return TextCommandResult.Success(ChoiceText(sender, which, target, matches));

        var (success, text) = Share(layer, sender, shared, matches[0].Target, matches[0].Name);
        return success ? TextCommandResult.Success(text) : TextCommandResult.Error(text);
    }

    private sealed record Receiver(ShareTarget Target, string Name, bool Online);

    /// <summary>Players and own groups with this name. If there are none, all whose name contains the text.</summary>
    private List<Receiver> Search(IServerPlayer sender, string text)
    {
        if (FindPlayer(text) is { } player) return [new(ShareTarget.Player, player.LastKnownPlayername, false)];
        if (FindGroup(sender, text) is { } group) return [new(ShareTarget.Group, group.Name, false)];
        return Receivers(sender).Where(receiver => receiver.Name.Contains(text, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>Everybody the player can share with: own groups first, then players, the ones that are online first.</summary>
    private IEnumerable<Receiver> Receivers(IServerPlayer sender)
    {
        var groups = PlayerGroups.Of(api, sender)
            .Select(group => new Receiver(ShareTarget.Group, group.Name, false))
            .OrderBy(group => group.Name, StringComparer.OrdinalIgnoreCase);
        var players = api.PlayerData.PlayerDataByUid.Values
            .Where(data => data.PlayerUID != sender.PlayerUID && !string.IsNullOrEmpty(data.LastKnownPlayername))
            .Select(data => new Receiver(ShareTarget.Player, data.LastKnownPlayername, IsOnline(data.PlayerUID)))
            .OrderByDescending(player => player.Online)
            .ThenBy(player => player.Name, StringComparer.OrdinalIgnoreCase);
        return groups.Concat(players);
    }

    /// <summary>The names as links. A click writes the finished command into the chat, Enter sends it.</summary>
    private string ChoiceText(IServerPlayer sender, string which, string search, List<Receiver> matches)
    {
        var text = new StringBuilder(sender.Translate("share-choice", Escape(search), matches.Count));
        foreach (var match in matches.Take(MaxChoices))
        {
            string name = Escape(match.Name);
            string label = match.Name.Contains('"') ? name : $"<a href=\"chattype:///{commands.Typed("wp-share")} {which} {name}\">{name}</a>";
            text.Append($"\n{label} ({sender.Translate(HintKey(match))})");
        }
        if (matches.Count > MaxChoices) text.Append('\n').Append(sender.Translate("share-more", matches.Count - MaxChoices));
        return text.ToString();
    }

    private static string HintKey(Receiver receiver)
        => receiver.Target == ShareTarget.Group ? "share-row-group" : receiver.Online ? "share-row-online" : "share-row-offline";

    private void OnWindowRequest(IServerPlayer player, ShareWindowRequest request)
    {
        if (!player.HasPrivilege(config.RequiredPrivilege) || Layer() is not { } layer) return;
        var own = OwnedBy(layer, player);
        if (own.Count > 0 || request.ForNew) SendWindow(player, own, request.WaypointId ?? "", request.ForNew);
    }

    private void SendWindow(IServerPlayer player, List<Waypoint> own, string selectedId, bool forNew = false)
    {
        var receivers = Receivers(player).ToList();
        var players = receivers.Where(receiver => receiver.Target == ShareTarget.Player).ToList();

        channel!.SendPacket(new ShareWindow
        {
            WaypointIds = own.Select(waypoint => waypoint.Guid).ToList(),
            WaypointTitles = own.Select(waypoint => waypoint.Title ?? "").ToList(),
            SelectedId = selectedId,
            ForNew = forNew,
            Players = players.Select(other => other.Name).ToList(),
            OnlineCount = players.Count(other => other.Online),
            Groups = receivers.Where(receiver => receiver.Target == ShareTarget.Group).Select(group => group.Name).ToList()
        }, player);
    }

    private void OnShareRequest(IServerPlayer player, ShareRequest request)
    {
        if (!player.HasPrivilege(config.RequiredPrivilege) || Layer() is not { } layer) return;

        var shared = OwnedBy(layer, player);
        if (!string.IsNullOrEmpty(request.NewTitle))
        {
            // The game creates it with a chat command that was sent before, so it is the newest one. The title makes sure of that.
            shared = shared.TakeLast(1).Where(waypoint => waypoint.Title?.Trim() == request.NewTitle.Trim()).ToList();
            string answer = shared.Count == 0 ? player.Translate("share-new-failed") : ShareWithAll(layer, player, shared, request.Receivers ?? []).Text;
            player.SendMessage(GlobalConstants.GeneralChatGroup, answer, EnumChatType.Notification);
            return;
        }
        if (!string.IsNullOrEmpty(request.WaypointId)) shared.RemoveAll(waypoint => waypoint.Guid != request.WaypointId);

        var (success, text) = shared.Count == 0 ? (false, player.Translate("share-gone")) : ShareWithAll(layer, player, shared, request.Receivers ?? []);
        channel!.SendPacket(new ShareReply { Success = success, Text = text }, player);
    }

    private (bool Success, string Text) ShareWithAll(WaypointMapLayer layer, IServerPlayer sender, List<Waypoint> shared, List<ShareReceiver> receivers)
    {
        if (receivers.Count == 0) return (false, sender.Translate("share-noreceiver"));
        if (receivers.Count == 1) return Share(layer, sender, shared, receivers[0].Target, receivers[0].Name ?? "");

        // One sentence for each receiver would not fit into the window, so only count who got something new.
        int done = receivers.Count(receiver => Share(layer, sender, shared, receiver.Target, receiver.Name ?? "").Success);
        return done == 0
            ? (false, sender.Translate("share-many-none"))
            : (true, sender.Translate("share-many", shared.Count, done, receivers.Count - done));
    }

    private (bool Success, string Text) Share(WaypointMapLayer layer, IServerPlayer sender, List<Waypoint> shared, ShareTarget target, string name)
    {
        switch (target)
        {
            case ShareTarget.Player:
            {
                if (FindPlayer(name) is not { } player) return (false, sender.Translate("share-unknown", Escape(name)));
                if (player.PlayerUID == sender.PlayerUID) return (false, sender.Translate("share-self"));
                int added = Copy(layer, sender, shared, player.PlayerUID);
                return added == 0
                    ? (false, sender.Translate("share-known", player.LastKnownPlayername))
                    : (true, sender.Translate("share-player", added, player.LastKnownPlayername));
            }

            case ShareTarget.Group:
            {
                if (FindGroup(sender, name) is not { } group) return (false, sender.Translate("share-unknown", Escape(name)));
                var members = PlayerGroups.MembersOf(api, group.Uid)
                    .Where(data => data.PlayerUID != sender.PlayerUID)
                    .Select(data => data.PlayerUID)
                    .ToList();
                if (members.Count == 0) return (false, sender.Translate("share-emptygroup", Escape(group.Name)));

                int receivers = members.Count(uid => Copy(layer, sender, shared, uid) > 0);
                return receivers == 0
                    ? (false, sender.Translate("share-known", Escape(group.Name)))
                    : (true, sender.Translate("share-group", shared.Count, Escape(group.Name), receivers));
            }

            case ShareTarget.Everyone:
            {
                // Only who is online: nobody wants to come back to a map full of waypoints from strangers.
                var others = api.World.AllOnlinePlayers.Where(player => player.PlayerUID != sender.PlayerUID && IsOnline(player.PlayerUID)).ToList();
                if (others.Count == 0) return (false, sender.Translate("share-alone"));

                int receivers = others.Count(player => Copy(layer, sender, shared, player.PlayerUID) > 0);
                return receivers == 0
                    ? (false, sender.Translate("share-allknown"))
                    : (true, sender.Translate("share-everyone", shared.Count, receivers));
            }

            default:
                return (false, sender.Translate("share-unknown", ""));
        }
    }

    /// <summary>Returns how many waypoints were new for the receiver. Works for offline players too.</summary>
    private int Copy(WaypointMapLayer layer, IServerPlayer sender, List<Waypoint> shared, string receiverUid)
    {
        var known = layer.Waypoints.Where(waypoint => waypoint.OwningPlayerUid == receiverUid).ToList();
        var copies = shared
            .Where(waypoint => !known.Exists(other => IsSame(waypoint, other)))
            .Select(waypoint => new Waypoint
            {
                Position = waypoint.Position.Clone(),
                Title = waypoint.Title,
                Text = waypoint.Text,
                Color = waypoint.Color,
                Icon = waypoint.Icon,
                ShowInWorld = waypoint.ShowInWorld,
                OwningPlayerUid = receiverUid,
                Guid = Guid.NewGuid().ToString()
            })
            .ToList();
        if (copies.Count == 0) return 0;

        layer.Waypoints.AddRange(copies);
        foreach (var copy in copies) received!.Add(copy.Guid, sender.PlayerName);

        if (api.World.PlayerByUid(receiverUid) is IServerPlayer { ConnectionState: EnumClientState.Playing } receiver)
        {
            layer.ResendWaypoints(receiver);
            if (copies.Count == 1) receiver.Tell("share-received-one", sender.PlayerName, Escape(copies[0].Title));
            else receiver.Tell("share-received", sender.PlayerName, copies.Count);
        }
        return copies.Count;
    }

    private bool IsOnline(string uid) => api.World.PlayerByUid(uid) is IServerPlayer { ConnectionState: EnumClientState.Playing };

    private IServerPlayerData? FindPlayer(string name) => api.PlayerData.GetPlayerDataByLastKnownName(name);

    /// <summary>Groups of other people count as unknown, so nobody can send something to strangers or find out their groups.</summary>
    private PlayerGroup? FindGroup(IServerPlayer member, string name)
        => PlayerGroups.Of(api, member).FirstOrDefault(group => group.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    private static bool IsAll(string text) => text.Equals("all", StringComparison.OrdinalIgnoreCase);

    private static bool TryGetById(List<Waypoint> own, string text, out Waypoint waypoint)
    {
        bool found = int.TryParse(text, out int id) && id >= 0 && id < own.Count;
        waypoint = found ? own[id] : null!;
        return found;
    }

    private static bool IsSame(Waypoint a, Waypoint b) => a.Title == b.Title && a.Position.DistanceTo(b.Position) < 1;

    // Chat messages can contain markup, and players choose these texts themselves.
    private static string Escape(string? text) => (text ?? "").Replace("<", "&lt;").Replace(">", "&gt;");

    private static TextCommandResult Success(IServerPlayer player, string key, params object[] args)
        => TextCommandResult.Success(player.Translate(key, args));

    private static TextCommandResult Fail(IServerPlayer player, string key, params object[] args)
        => TextCommandResult.Error(player.Translate(key, args), key);
}
