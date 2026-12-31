using System;
using System.Collections.Generic;
using System.Linq;
using TrksCore.Api;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace TrksEssentials.Modules.WaypointTeleport;

/// <summary>
/// Brings a player to one of the own waypoints, from the map of players who installed the mod. Only for admins, unless the settings
/// allow it to others. Like /home it looks for a safe place.
/// </summary>
public sealed class WaypointTeleportModule : IEssentialsModule
{
    private const int SafeSearchRadius = 24;

    private readonly ICoreServerAPI api;
    private readonly WaypointTeleportConfig config;
    private readonly SafeTeleport teleport;
    private readonly Dictionary<string, long> lastUseMs = new();
    private IServerNetworkChannel? channel;

    public WaypointTeleportModule(ICoreServerAPI api, WaypointTeleportConfig config, SafeTeleport teleport)
    {
        this.api = api;
        this.config = config;
        this.teleport = teleport;
    }

    public string Name => "Waypoint teleport";
    public bool Enabled => config.Enabled;
    public string[] Commands => [];

    public void Start()
    {
        channel = api.Network.RegisterChannel(WaypointTeleportNetwork.ChannelName);
        foreach (var type in WaypointTeleportNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<TeleportRequest>(OnRequest);

        // The client has to ask. When the game says that a player is playing, the server does not know yet if that player has the mod.
        channel.SetMessageHandler<TeleportRightsRequest>((player, _) => SendRights(player));
    }

    public void OnSettingsChanged()
    {
        foreach (var player in api.World.AllOnlinePlayers.OfType<IServerPlayer>().Where(player => ClientMods.Has(api, player, TrksEssentialsModSystem.LangDomain))) SendRights(player);
    }

    public void Dispose()
    {
    }

    private void SendRights(IServerPlayer player) => channel!.SendPacket(new TeleportRights { Privilege = config.RequiredPrivilege }, player);

    private void OnRequest(IServerPlayer player, TeleportRequest request)
    {
        if (player.Entity is not { Alive: true } entity) return;
        if (!player.HasPrivilege(config.RequiredPrivilege))
        {
            player.Tell("wptp-notallowed", config.RequiredPrivilege);
            return;
        }

        var layer = api.ModLoader.GetModSystem<WorldMapManager>()?.MapLayers.OfType<WaypointMapLayer>().FirstOrDefault();
        var waypoint = layer?.Waypoints.Find(waypoint => waypoint.Guid == request.WaypointId && waypoint.OwningPlayerUid == player.PlayerUID);
        if (waypoint == null)
        {
            player.Tell("share-gone");
            return;
        }

        // Story dimensions need state that a plain teleport does not set up.
        if (entity.Pos.Dimension != 0)
        {
            player.Tell("wptp-dimension");
            return;
        }

        int wait = RemainingCooldownSeconds(player);
        if (wait > 0)
        {
            player.Tell("wptp-cooldown", wait);
            return;
        }

        string title = Escape(waypoint.Title);
        var target = waypoint.Position.Clone();
        if (target.Y > 0) Go(player, target, title);
        else FindGround(target, () => Go(player, target, title));
    }

    /// <summary>Waypoints on parts of the map that nobody has seen yet have no height. The ground is known once the place is loaded.</summary>
    private void FindGround(Vec3d target, Action done)
    {
        const int chunkSize = 32;
        int x = (int)Math.Clamp(target.X, 0, api.WorldManager.MapSizeX - 1), z = (int)Math.Clamp(target.Z, 0, api.WorldManager.MapSizeZ - 1);
        api.WorldManager.LoadChunkColumnPriority(x / chunkSize, z / chunkSize, new ChunkLoadOptions
        {
            OnLoaded = () =>
            {
                target.Y = api.World.BlockAccessor.GetRainMapHeightAt(x, z) + 1;
                done();
            }
        });
    }

    private void Go(IServerPlayer player, Vec3d target, string title)
    {
        if (player.ConnectionState != EnumClientState.Playing) return;
        teleport.Start(player, target, SafeSearchRadius, result =>
        {
            if (result == TeleportResult.NoSafePlace)
            {
                player.Tell("wptp-unsafe", title);
                return;
            }
            lastUseMs[player.PlayerUID] = api.World.ElapsedMilliseconds;
            player.Tell(result == TeleportResult.Exact ? "wptp-go" : "wptp-go-near", title);
        });
    }

    private int RemainingCooldownSeconds(IServerPlayer player)
    {
        if (config.CooldownSeconds <= 0 || !lastUseMs.TryGetValue(player.PlayerUID, out long last)) return 0;
        long remainingMs = last + config.CooldownSeconds * 1000L - api.World.ElapsedMilliseconds;
        return remainingMs <= 0 ? 0 : (int)Math.Ceiling(remainingMs / 1000.0);
    }

    // Chat messages can contain markup, and players choose this text themselves.
    private static string Escape(string? text) => (text ?? "").Replace("<", "&lt;").Replace(">", "&gt;");
}
