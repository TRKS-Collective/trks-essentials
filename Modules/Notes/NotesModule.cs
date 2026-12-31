using System;
using System.Collections.Generic;
using System.Linq;
using TrksCore.Api;
using TrksCore.Internal;
using TrksEssentials.Modules.WaypointShare;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksEssentials.Modules.Notes;

/// <summary>
/// Passes notes from one player to others. The server does not keep any notes, so only players who are online and have the mod too can
/// get one. Writing notes needs nothing from the server.
/// </summary>
public sealed class NotesModule : IEssentialsModule
{
    private const string Command = "notes";

    private readonly ICoreServerAPI api;
    private readonly ModCommands commands;
    private readonly NotesConfig config;
    private readonly PingLimit limit = new();
    private IServerNetworkChannel? channel;

    public NotesModule(ICoreServerAPI api, ModCommands commands, NotesConfig config)
    {
        this.api = api;
        this.commands = commands;
        this.config = config;
    }

    public string Name => "Notes";
    public bool Enabled => config.Enabled;
    public string[] Commands => [Command];

    public void Start()
    {
        channel = api.Network.RegisterChannel(NotesNetwork.ChannelName);
        foreach (var type in NotesNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<NoteReceiversRequest>((player, _) => SendReceivers(player));
        channel.SetMessageHandler<NoteSend>(OnSend);

        commands.Add(Command)
            .WithDescription(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{Command}-description"))
            .RequiresPrivilege(Privilege.chat)
            .RequiresPlayer()
            .HandleWith(OnCommand);
        DebugCommand.Add(api, PlayerText.Texts, "note", "debug-note", ShowSample);
    }

    public void Dispose()
    {
    }

    private TextCommandResult OnCommand(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!; // guaranteed by RequiresPlayer()
        if (!HasMod(player)) return TextCommandResult.Error(player.Translate("notes-noclient"), "notes-noclient");
        channel!.SendPacket(new NotesOpen(), player);
        return TextCommandResult.Success();
    }

    private bool HasMod(IServerPlayer player) => ClientMods.Has(api, player, TrksEssentialsModSystem.LangDomain);

    /// <summary>Everybody who could get a note right now.</summary>
    private IEnumerable<IServerPlayer> Reachable(IServerPlayer sender)
        => api.World.AllOnlinePlayers.OfType<IServerPlayer>().Where(player => player.PlayerUID != sender.PlayerUID && player.ConnectionState == EnumClientState.Playing && HasMod(player));

    private void SendReceivers(IServerPlayer player)
    {
        if (!player.HasPrivilege(config.RequiredPrivilege))
        {
            Reply(player, false, "notes-noprivilege");
            return;
        }
        channel!.SendPacket(new NoteReceivers
        {
            Players = Reachable(player).Select(other => other.PlayerName).Order(StringComparer.OrdinalIgnoreCase).ToList(),
            Groups = PlayerGroups.Of(api, player).Select(group => group.Name).Order(StringComparer.OrdinalIgnoreCase).ToList()
        }, player);
    }

    private void OnSend(IServerPlayer player, NoteSend note)
    {
        string title = (note.Title ?? "").Trim(), text = note.Text ?? "";
        if (!player.HasPrivilege(config.RequiredPrivilege))
        {
            Reply(player, false, "notes-noprivilege");
            return;
        }

        // The window does not let anybody write more or send nothing. This only stops changed clients.
        if (title.Length > Note.MaxTitle || text.Length > Note.MaxText || title.Length + text.Trim().Length == 0) return;

        var receivers = Resolve(player, note.Receivers ?? []);
        if (receivers.Count == 0)
        {
            Reply(player, false, "notes-nobody");
            return;
        }

        int wait = limit.Use(player.PlayerUID, api.World.ElapsedMilliseconds, config.MaxInARow, config.PauseSeconds);
        if (wait > 0)
        {
            Reply(player, false, "notes-wait", wait);
            return;
        }

        channel!.SendPacket(new NoteReceived { From = player.PlayerName, Title = title, Text = text }, receivers.ToArray());
        if (receivers.Count == 1) Reply(player, true, "notes-sent-one", receivers[0].PlayerName);
        else Reply(player, true, "notes-sent", receivers.Count);
    }

    /// <summary>The players behind the chosen names. Nobody can send to groups of other people.</summary>
    private List<IServerPlayer> Resolve(IServerPlayer sender, List<ShareReceiver> chosen)
    {
        var names = chosen.Where(receiver => receiver.Target == ShareTarget.Player).Select(receiver => receiver.Name).ToHashSet();
        var groupNames = chosen.Where(receiver => receiver.Target == ShareTarget.Group).Select(receiver => receiver.Name).ToHashSet();
        var groups = PlayerGroups.Of(api, sender).Where(group => groupNames.Contains(group.Name)).Select(group => group.Uid).ToList();
        return Reachable(sender)
            .Where(player => names.Contains(player.PlayerName) || groups.Exists(group => PlayerGroups.RankOf(player.ServerData, group) != EnumPlayerGroupMemberShip.None))
            .ToList();
    }

    private void Reply(IServerPlayer player, bool success, string key, params object[] args)
        => channel!.SendPacket(new NoteReply { Success = success, Text = player.Translate(key, args) }, player);

    /// <summary>A note of an invented player for whoever asks. It is not saved.</summary>
    private (bool Success, string Text) ShowSample(IServerPlayer? player, string language)
    {
        string Text(string key) => PlayerText.In(language, "debug-" + key);

        if (player == null) return (false, Text("needs-player"));
        if (!HasMod(player)) return (false, PlayerText.In(language, "notes-noclient"));
        channel!.SendPacket(new NoteReceived { From = "Alva", Title = DebugCommand.Mark + Text("note-title"), Text = Text("note-text"), IsSample = true }, player);
        return (true, Text("note-done"));
    }
}
