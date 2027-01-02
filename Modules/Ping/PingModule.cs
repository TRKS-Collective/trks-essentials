using System;
using System.Linq;
using TrksCore.Api;
using TrksCore.Internal;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace TrksEssentials.Modules.Ping;

/// <summary>
/// Players point at something in the world, and everybody close to it sees a mark there for some seconds. It needs the mod in the
/// own game, for pinging and for seeing. The ping on the map is a part of TRKS Guilds.
/// </summary>
public sealed class PingModule : IEssentialsModule
{
    // The player keeps moving until the message arrives.
    private const double Tolerance = 5;
    private const int SampleDistance = 10;

    /// <summary>Other mods can react to pings, TRKS Companions sends companions there. Do not rename it.</summary>
    private const string PingEvent = "trks-ping";

    private readonly ICoreServerAPI api;
    private readonly PingConfig config;
    private readonly System.Func<IServerPlayer, string> colorOf;
    private readonly PingLimit limit = new();
    private IServerNetworkChannel? channel;

    public PingModule(ICoreServerAPI api, PingConfig config, System.Func<IServerPlayer, string> colorOf)
    {
        this.api = api;
        this.config = config;
        this.colorOf = colorOf;
    }

    public string Name => "Ping";
    public bool Enabled => config.Enabled;
    public string[] Commands => [];

    public void Start()
    {
        channel = api.Network.RegisterChannel(PingNetwork.ChannelName);
        foreach (var type in PingNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<PingRequest>(OnRequest);
        DebugCommand.Add(api, PlayerText.Texts, "ping", "debug-ping", ShowSample);
    }

    public void Dispose()
    {
    }

    private void OnRequest(IServerPlayer player, PingRequest request)
    {
        if (player.Entity is not { Alive: true } entity) return;

        // Written this way it also refuses values that are not numbers.
        var place = new Vec3d(request.X, request.Y, request.Z);
        if (!(EyesOf(entity).DistanceTo(place) <= config.MaxDistance + Tolerance))
        {
            Refuse(player, "ping-toofar", config.MaxDistance);
            return;
        }

        int wait = limit.Use(player.PlayerUID, api.World.ElapsedMilliseconds, config.MaxInARow, config.PauseSeconds);
        if (wait > 0)
        {
            Refuse(player, "ping-wait", wait);
            return;
        }

        // Whoever pinged always sees it, also at the end of the range.
        var receivers = api.World.AllOnlinePlayers.OfType<IServerPlayer>()
            .Where(other => other == player || other is { ConnectionState: EnumClientState.Playing, Entity: not null }
                && other.Entity.Pos.Dimension == entity.Pos.Dimension && EyesOf(other.Entity).DistanceTo(place) <= config.MaxDistance)
            .Where(other => ClientMods.Has(api, other, TrksEssentialsModSystem.LangDomain));
        Show(place, player.PlayerName, colorOf(player), receivers.ToArray());
        Tell(player, place);
    }

    private void Tell(IServerPlayer player, Vec3d place)
    {
        var ping = new TreeAttribute();
        ping.SetString("uid", player.PlayerUID);
        ping.SetDouble("x", place.X);
        ping.SetDouble("y", place.Y);
        ping.SetDouble("z", place.Z);
        api.Event.PushEvent(PingEvent, ping);
    }

    private void Show(Vec3d place, string name, string color, params IServerPlayer[] receivers)
        => channel!.SendPacket(new PingShown { Name = name, Color = color, X = place.X, Y = place.Y, Z = place.Z, Seconds = config.Seconds, Range = config.MaxDistance }, receivers);

    /// <summary>With the height that also counts the dimension, as the client sends it.</summary>
    private static Vec3d EyesOf(EntityPlayer entity) => new Vec3d(entity.Pos.X, entity.Pos.InternalY, entity.Pos.Z).Add(entity.LocalEyePos);

    // In the lower part of the screen, where the game says why something does not work.
    private static void Refuse(IServerPlayer player, string key, params object[] args) => player.SendIngameError(key, player.Translate(key, args));

    /// <summary>A ping of an invented player in front of whoever asks. Nobody else sees it.</summary>
    private (bool Success, string Text) ShowSample(IServerPlayer? player, string language)
    {
        string Text(string key, params object[] args) => PlayerText.In(language, "debug-" + key, args);

        if (player == null) return (false, Text("needs-player"));
        if (!ClientMods.Has(api, player, TrksEssentialsModSystem.LangDomain)) return (false, Text("ping-nomod"));
        var ahead = player.Entity.Pos.GetViewVector();
        var place = EyesOf(player.Entity).Add(ahead.X * SampleDistance, ahead.Y * SampleDistance, ahead.Z * SampleDistance);
        Show(place, DebugCommand.Mark + "Alva", PingMark.DefaultColor, player);
        return (true, Text("ping-done", config.Seconds));
    }
}
