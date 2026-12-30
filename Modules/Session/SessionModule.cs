using TrksEssentials.Shared;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksEssentials.Modules.Session;

/// <summary>/quit and /exit leave the server, /reconnect leaves it and joins again.</summary>
public sealed class SessionModule : IEssentialsModule
{
    private readonly ICoreServerAPI api;
    private readonly ModCommands commands;
    private readonly SessionConfig config;
    private readonly ClientPresence clients;
    private IServerNetworkChannel? channel;

    public SessionModule(ICoreServerAPI api, ModCommands commands, SessionConfig config, ClientPresence clients)
    {
        this.api = api;
        this.commands = commands;
        this.config = config;
        this.clients = clients;
    }

    public string Name => "Session";
    public bool Enabled => config.Enabled;
    public string[] Commands => ["quit", "reconnect"];

    public void Start()
    {
        channel = api.Network.RegisterChannel(SessionNetwork.ChannelName).RegisterMessageType<LeaveServer>();
        Register("quit", "quit-description", OnQuit);
        commands.AddShortcut("exit", "quit");
        Register("reconnect", "reconnect-description", OnReconnect);
    }

    public void Dispose()
    {
    }

    private void Register(string command, string description, OnCommandDelegate handler)
        => commands.Add(command)
            .WithDescription(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{description}"))
            .RequiresPrivilege(Privilege.chat)
            .RequiresPlayer()
            .HandleWith(handler);

    private TextCommandResult OnQuit(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!; // guaranteed by RequiresPlayer()

        // With the mod the player lands in the main menu, without it on the screen for lost connections.
        if (clients.HasMod(player)) channel!.SendPacket(new LeaveServer(), player);
        else api.Event.EnqueueMainThreadTask(() => player.Disconnect("used /quit", player.Translate("quit-goodbye")), "trksessentials-quit");
        return TextCommandResult.Success();
    }

    private TextCommandResult OnReconnect(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!;

        // Only the client knows the address of the server. The game has its own client command for players without the mod.
        if (!clients.HasMod(player)) return TextCommandResult.Success(player.Translate("reconnect-noclient"));

        channel!.SendPacket(new LeaveServer { Reconnect = true }, player);
        return TextCommandResult.Success();
    }
}
