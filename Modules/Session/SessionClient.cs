using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;

namespace TrksEssentials.Modules.Session;

/// <summary>Client part: leaves the world the same way as the button in the pause menu.</summary>
public class SessionClient
{
    private readonly ICoreClientAPI api;
    private readonly ILogger logger;
    private ReconnectCountdown? countdown;

    public SessionClient(ICoreClientAPI api, ILogger logger)
    {
        this.api = api;
        this.logger = logger;
    }

    public void Start()
    {
        api.Network.RegisterChannel(SessionNetwork.ChannelName)
            .RegisterMessageType<LeaveServer>()
            .SetMessageHandler<LeaveServer>(message => api.Event.EnqueueMainThreadTask(() => OnLeave(message.Reconnect), "trksessentials-leave"));

        // The game's own .reconnect works on every server, so it stays and only gets the same countdown.
        api.ChatCommands.Get("reconnect")?.HandleWith(_ =>
        {
            if (api.IsSinglePlayer) Leave(reconnect: true);
            else StartCountdown();
            return TextCommandResult.Success();
        });
    }

    private void OnLeave(bool reconnect)
    {
        // The world of a single player game would still be closing while the game tries to open it again.
        if (reconnect && api.IsSinglePlayer)
        {
            ShowText("reconnect-singleplayer");
            return;
        }

        if (reconnect) StartCountdown();
        else Leave(reconnect: false);
    }

    private void StartCountdown()
    {
        countdown ??= new ReconnectCountdown(api, () => Leave(reconnect: true));
        countdown.StartOrCancel();
    }

    private void Leave(bool reconnect)
    {
        try
        {
            // The mod API has nothing for this, so these are the internal methods of the game.
            var game = (ClientMain)api.World;
            if (reconnect)
            {
                game.exitReason = "/reconnect";
                game.DoReconnect();
                return;
            }
            game.SendLeave(0);
            game.exitReason = "/quit";
            game.DestroyGameSession(gotDisconnected: false, EnumExitMode.SoftExit);
        }
        catch (Exception e) when (e is MissingMemberException or TypeLoadException or InvalidCastException)
        {
            logger.Warning("This game version does not support /quit and /reconnect: {0}", e.Message);
            ShowText("session-unsupported");
        }
    }

    private void ShowText(string key) => api.ShowChatMessage(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{key}"));
}
