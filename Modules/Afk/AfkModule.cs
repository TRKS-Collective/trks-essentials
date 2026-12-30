using System;
using System.Collections.Generic;
using System.Linq;
using TrksEssentials.Shared;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace TrksEssentials.Modules.Afk;

/// <summary>
/// /afk: after standing still for a moment the player takes no damage, does not get hungry and is ignored by creatures.
/// Any action ends it. Based on the AFK mod in TRKS-Collective/trks-afk.
/// </summary>
public sealed class AfkModule : IEssentialsModule
{
    private const int TickMs = 200;

    // Other mods with their own body values. While a player is AFK, the behavior does not tick, so its values stay as they are.
    // The mods stay optional, that is why they are only known by name. To support another mod, add a line.
    private static readonly (string ModId, string BehaviorType)[] FrozenBehaviors =
    [
        ("hydrateordiedrate", "HydrateOrDiedrate.EntityBehaviorThirst")
    ];

    private readonly ICoreServerAPI api;
    private readonly ModCommands commands;
    private readonly AfkConfig config;
    private readonly ILogger logger;
    private readonly AfkProtection protection;

    // All by player UID, times in milliseconds since the start of the server.
    private readonly HashSet<string> afk = new();
    private readonly Dictionary<string, long> pendingUntilMs = new();
    private readonly Dictionary<string, long> lastDamageMs = new();
    private readonly Dictionary<string, long> lastEndMs = new();
    private readonly List<(bool IsGood, string TextKey, object[] Args)> otherMods = new();
    private long tickListener;

    public AfkModule(ICoreServerAPI api, ModCommands commands, AfkConfig config, ILogger logger)
    {
        this.api = api;
        this.commands = commands;
        this.config = config;
        this.logger = logger;
        protection = new AfkProtection(api, afk.Contains, OnDamaged, logger);
    }

    public string Name => "AFK";
    public bool Enabled => config.Enabled;
    public string[] Commands => ["afk"];
    public string StandaloneModId => "afkmod";
    public IEnumerable<(bool IsGood, string TextKey, object[] Args)> OtherMods => otherMods;

    public void Start()
    {
        // First, because without the protection there must be no command that promises it.
        protection.Apply();
        FreezeOtherMods();

        commands.Add("afk")
            .WithDescription(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:afk-description"))
            .RequiresPrivilege(Privilege.chat)
            .RequiresPlayer()
            .HandleWith(OnCommand);

        tickListener = api.Event.RegisterGameTickListener(OnTick, TickMs);
        api.Event.PlayerDisconnect += OnDisconnect;

        // Otherwise a protected player could travel to a dangerous place and stay protected there.
        api.Event.RegisterEventBusListener(OnTeleporting, filterByEventName: SafeTeleport.TeleportingEvent);
        api.Event.PlayerDeath += OnDeath;
        api.Event.DidBreakBlock += OnBreakBlock;
        api.Event.DidPlaceBlock += OnPlaceBlock;
        api.Event.DidUseBlock += OnUseBlock;
        api.Event.OnPlayerInteractEntity += OnInteractEntity;
    }

    public void Dispose()
    {
        protection.Remove();
        api.Event.UnregisterGameTickListener(tickListener);
        api.Event.PlayerDisconnect -= OnDisconnect;
        api.Event.UnregisterEventBusListener(OnTeleporting);
        api.Event.PlayerDeath -= OnDeath;
        api.Event.DidBreakBlock -= OnBreakBlock;
        api.Event.DidPlaceBlock -= OnPlaceBlock;
        api.Event.DidUseBlock -= OnUseBlock;
        api.Event.OnPlayerInteractEntity -= OnInteractEntity;
    }

    /// <summary>Ends AFK or the wait for it, if there is one.</summary>
    public void Interrupt(IServerPlayer player)
    {
        if (pendingUntilMs.Remove(player.PlayerUID)) player.Tell("afk-cancelled");
        End(player);
    }

    private void FreezeOtherMods()
    {
        foreach (var (modId, behaviorType) in FrozenBehaviors)
        {
            if (api.ModLoader.GetMod(modId) is not { } mod) continue;
            try
            {
                protection.FreezeBehavior(behaviorType);
                logger.Notification("AFK also freezes the values of the mod \"{0}\".", modId);
                otherMods.Add((true, "console-afk-freezes", [mod.Info!.Name!]));
            }
            catch (Exception e)
            {
                // The protection against damage still works, so the module can stay on.
                logger.Warning("AFK cannot freeze the values of the mod \"{0}\", its version may not be supported: {1}", modId, e.Message);
                otherMods.Add((false, "console-afk-unsupported", [mod.Info!.Name!]));
            }
        }
    }

    private TextCommandResult OnCommand(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!; // guaranteed by RequiresPlayer()
        string uid = player.PlayerUID;

        if (End(player)) return TextCommandResult.Success();
        if (pendingUntilMs.Remove(uid)) return TextCommandResult.Success(player.Translate("afk-cancelled"));

        var entity = player.Entity;
        if (!entity.Alive) return Fail(player, "afk-dead");
        if (!entity.OnGround || entity.Swimming || entity.MountedOn != null || entity.IsOnFire) return Fail(player, "afk-unsafe");

        long wait = RemainingSeconds(lastDamageMs, uid, config.CombatBlockSeconds);
        if (wait > 0) return Fail(player, "afk-combat", wait);
        wait = RemainingSeconds(lastEndMs, uid, config.CooldownSeconds);
        if (wait > 0) return Fail(player, "afk-cooldown", wait);

        pendingUntilMs[uid] = api.World.ElapsedMilliseconds + config.StandStillSeconds * 1000L;
        return TextCommandResult.Success(player.Translate("afk-pending", config.StandStillSeconds));
    }

    private void OnTick(float dt)
    {
        if (afk.Count == 0 && pendingUntilMs.Count == 0) return;

        foreach (var player in api.World.AllOnlinePlayers.OfType<IServerPlayer>())
        {
            if (player.Entity == null) continue;

            string uid = player.PlayerUID;
            if (HasInput(player))
            {
                Interrupt(player);
            }
            else if (pendingUntilMs.TryGetValue(uid, out long until) && api.World.ElapsedMilliseconds >= until)
            {
                pendingUntilMs.Remove(uid);
                afk.Add(uid);
                Announce(player, "afk-start");
            }
        }
    }

    private static bool HasInput(IServerPlayer player)
    {
        var controls = player.Entity.ServerControls;
        return controls.Forward || controls.Backward || controls.Left || controls.Right || controls.Jump
            || controls.LeftMouseDown || controls.RightMouseDown;
    }

    private bool End(IServerPlayer player)
    {
        if (!EndSilently(player)) return false;
        Announce(player, "afk-end");
        return true;
    }

    private bool EndSilently(IServerPlayer player)
    {
        if (!afk.Remove(player.PlayerUID)) return false;
        lastEndMs[player.PlayerUID] = api.World.ElapsedMilliseconds;
        return true;
    }

    private void OnDamaged(string uid)
    {
        lastDamageMs[uid] = api.World.ElapsedMilliseconds;
        if (pendingUntilMs.Remove(uid) && api.World.PlayerByUid(uid) is IServerPlayer player) player.Tell("afk-cancelled");
    }

    private void OnDisconnect(IServerPlayer player)
    {
        pendingUntilMs.Remove(player.PlayerUID);
        EndSilently(player);
    }

    private void OnDeath(IServerPlayer player, DamageSource damageSource)
    {
        pendingUntilMs.Remove(player.PlayerUID);
        EndSilently(player);
    }

    private void OnTeleporting(string eventName, ref EnumHandling handling, IAttribute data)
    {
        if (api.World.PlayerByUid((data as StringAttribute)?.value ?? "") is IServerPlayer player) Interrupt(player);
    }

    private void OnBreakBlock(IServerPlayer player, int oldBlockId, BlockSelection selection) => Interrupt(player);

    private void OnPlaceBlock(IServerPlayer player, int oldBlockId, BlockSelection selection, ItemStack withStack) => Interrupt(player);

    private void OnUseBlock(IServerPlayer player, BlockSelection selection) => Interrupt(player);

    private void OnInteractEntity(Entity entity, IPlayer player, ItemSlot slot, Vec3d hitPosition, int mode, ref EnumHandling handling)
    {
        if (player is IServerPlayer serverPlayer) Interrupt(serverPlayer);
    }

    private long RemainingSeconds(Dictionary<string, long> startTimes, string uid, int seconds)
    {
        if (!startTimes.TryGetValue(uid, out long start)) return 0;
        long remainingMs = start + seconds * 1000L - api.World.ElapsedMilliseconds;
        return remainingMs > 0 ? (remainingMs + 999) / 1000 : 0;
    }

    private void Announce(IServerPlayer player, string key)
    {
        foreach (var receiver in api.World.AllOnlinePlayers.OfType<IServerPlayer>()) receiver.Tell(key, player.PlayerName);
    }

    private static TextCommandResult Fail(IServerPlayer player, string key, params object[] args)
        => TextCommandResult.Error(player.Translate(key, args), key);
}
