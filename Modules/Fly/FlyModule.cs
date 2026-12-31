using System;
using System.Collections.Generic;
using System.Linq;
using TrksCore.Api;
using TrksCore.Internal;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace TrksEssentials.Modules.Fly;

/// <summary>
/// /op-trks fly, for admins: flying in survival. Works without the mod in the own game, because the game of the player already knows how
/// to fly and only needs the permission of the server.
/// </summary>
public sealed class FlyModule : IEssentialsModule
{
    private const string Command = "fly", On = "on", Off = "off", StorageKey = "trks:fly";
    private const int TickMs = 100, LandedMs = 500;

    private readonly ICoreServerAPI api;
    private readonly ModCommands commands;
    private readonly FlyConfig config;

    // By player UID. Falling holds those who stopped in the air and still have to land, with the time since when they stand.
    private readonly HashSet<string> flying = [];
    private readonly Dictionary<string, long?> falling = [];
    private long tickListener;

    public FlyModule(ICoreServerAPI api, ModCommands commands, FlyConfig config)
    {
        this.api = api;
        this.commands = commands;
        this.config = config;
    }

    public string Name => "Fly";
    public bool Enabled => config.Enabled;
    public string[] Commands => []; // Only an admin command.

    public void Start()
    {
        IEnumerable<KeyValuePair<string, string>> Words(IServerPlayer player, string[] arguments)
            => arguments.Length == 0 ? [new(On, ""), new(Off, "")] : [];

        if (commands.AddAdmin(Command, Words) is not { } command) return;
        command.WithDescription(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:help-op-fly"))
            .RequiresPrivilege(Privilege.controlserver)
            .RequiresPlayer()
            .WithArgs(api.ChatCommands.Parsers.OptionalWordRange("state", On, Off))
            .HandleWith(OnCommand);
        commands.AddShortcut(Command, $"{AdminCommands.Command} {Command}", () => command.WithRootAlias(Command), Words);

        tickListener = api.Event.RegisterGameTickListener(OnTick, TickMs);
        api.Event.PlayerNowPlaying += OnJoin;
        api.Event.PlayerDisconnect += OnDisconnect;
    }

    public void Dispose()
    {
        api.Event.UnregisterGameTickListener(tickListener);
        api.Event.PlayerNowPlaying -= OnJoin;
        api.Event.PlayerDisconnect -= OnDisconnect;
    }

    private TextCommandResult OnCommand(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!; // guaranteed by RequiresPlayer()
        var data = player.WorldData;
        if (data.CurrentGameMode == EnumGameMode.Spectator) return TextCommandResult.Error(player.Translate("fly-spectator"), "fly-spectator");

        bool isOn = flying.Contains(player.PlayerUID) || data.FreeMove;
        bool wantsOn = args[0] is string word ? word == On : !isOn;
        if (wantsOn)
        {
            if (data.CurrentGameMode == EnumGameMode.Creative) Allow(player, true); // The game handles the rest there.
            else Begin(player);
        }
        else
        {
            End(player);
        }
        return TextCommandResult.Success(player.Translate(!wantsOn ? "fly-off" : player.Entity.MountedOn == null ? "fly-on" : "fly-on-mounted"));
    }

    private void OnTick(float dt)
    {
        if (flying.Count == 0 && falling.Count == 0) return;

        foreach (var player in api.World.AllOnlinePlayers.OfType<IServerPlayer>())
        {
            if (player.ConnectionState != EnumClientState.Playing || player.Entity == null) continue;
            if (flying.Contains(player.PlayerUID)) KeepFlying(player);
            else if (falling.TryGetValue(player.PlayerUID, out long? since)) KeepFalling(player, since);
        }
    }

    private void KeepFlying(IServerPlayer player)
    {
        if (!player.HasPrivilege(Privilege.controlserver))
        {
            End(player);
            player.Tell("fly-ended");
            return;
        }
        // The game takes the flying away with many settings of the player, such as the view distance, and when mounting.
        if (player.WorldData.CurrentGameMode is EnumGameMode.Creative or EnumGameMode.Spectator) return;
        if (!player.WorldData.FreeMove && player.Entity.MountedOn == null) Allow(player, true);
    }

    private void KeepFalling(IServerPlayer player, long? since)
    {
        var entity = player.Entity;
        bool hasLanded = entity.OnGround || entity.FeetInLiquid || entity.MountedOn != null || !entity.Alive;
        long now = api.World.ElapsedMilliseconds;
        if (!hasLanded) falling[player.PlayerUID] = null;
        else if (since == null) falling[player.PlayerUID] = now;
        else if (now - since >= LandedMs) Forget(player);
    }

    private void Begin(IServerPlayer player)
    {
        falling.Remove(player.PlayerUID);
        flying.Add(player.PlayerUID);
        player.SetModData(StorageKey, On);
        StopFallDamage(player, true);
        if (player.Entity.MountedOn == null) Allow(player, true);
    }

    /// <summary>Stops the flying. The landing does no damage.</summary>
    private void End(IServerPlayer player)
    {
        flying.Remove(player.PlayerUID);
        if (player.WorldData.CurrentGameMode != EnumGameMode.Spectator) Allow(player, false);
        falling[player.PlayerUID] = null;
        player.SetModData(StorageKey, Off);
        StopFallDamage(player, true);
    }

    private void Forget(IServerPlayer player)
    {
        falling.Remove(player.PlayerUID);
        player.RemoveModdata(StorageKey);
        StopFallDamage(player, false);
    }

    private void OnJoin(IServerPlayer player)
    {
        string? state = player.GetModData<string?>(StorageKey, null);
        if (state == On && player.HasPrivilege(Privilege.controlserver)) Begin(player);
        else if (state != null) End(player);
    }

    private void OnDisconnect(IServerPlayer player)
    {
        // Saved with the player. Without this mod nobody would take it away again.
        if (flying.Remove(player.PlayerUID) && player.WorldData.CurrentGameMode is not (EnumGameMode.Creative or EnumGameMode.Spectator)) player.WorldData.FreeMove = false;
        falling.Remove(player.PlayerUID);
    }

    private static void Allow(IServerPlayer player, bool allowed)
    {
        if (player.WorldData.FreeMove == allowed) return;
        player.WorldData.FreeMove = allowed;
        player.BroadcastPlayerData();
    }

    private static void StopFallDamage(IServerPlayer player, bool stop)
    {
        if (player.Entity?.GetBehavior<EntityBehaviorHealth>() is not { } health) return;
        health.onDamaged -= WithoutFall;
        if (stop) health.onDamaged += WithoutFall;
    }

    private static float WithoutFall(float damage, DamageSource source) => source.Source == EnumDamageSource.Fall ? 0 : damage;
}
