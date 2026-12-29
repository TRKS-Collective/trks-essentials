using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace TrksEssentials.Modules.Afk;

/// <summary>Changes the game with Harmony so AFK players take no damage, keep their body values and are ignored by creatures.</summary>
public sealed class AfkProtection
{
    private const string HarmonyId = "trksessentials.afk";

    // Harmony patches are static, so they reach the module through this. Only set while the patches are active.
    private static AfkProtection? active;

    private readonly Harmony harmony = new(HarmonyId);
    private readonly ICoreServerAPI api;
    private readonly Predicate<string> isAfk;
    private readonly Action<string> onDamaged;
    private readonly ILogger logger;

    /// <param name="isAfk">Gets a player UID.</param>
    /// <param name="onDamaged">Runs with the player UID when a player takes damage other than hunger.</param>
    public AfkProtection(ICoreServerAPI api, Predicate<string> isAfk, Action<string> onDamaged, ILogger logger)
    {
        this.api = api;
        this.isAfk = isAfk;
        this.onDamaged = onDamaged;
        this.logger = logger;
    }

    /// <summary>Throws if the game has changed so much that a patch no longer fits.</summary>
    public void Apply()
    {
        active = this;

        // Animals, monsters, players, falling, fire, drowning, cold and hunger
        Patch(typeof(EntityPlayer), nameof(EntityPlayer.ShouldReceiveDamage), nameof(BeforeDamage), nameof(AfterDamage));
        Patch(typeof(EntityBehaviorHunger), "ReduceSaturation", prefix: nameof(BeforeHunger));
        // No free healing while AFK
        Patch(typeof(EntityBehaviorHealth), "ApplyRegenAndHunger", prefix: nameof(BeforeRegeneration));
        Patch(typeof(EntityBehaviorBodyTemperature), "updateBodyTemperature", nameof(BeforeTemperature), nameof(AfterTemperature));
        Patch(typeof(EntityBehaviorTemporalStabilityAffected), nameof(EntityBehavior.OnGameTick), nameof(BeforeStability), nameof(AfterStability));
        // The game has an old and a new system for creatures
        Patch(typeof(AiTaskBaseTargetable), "targetablePlayerMode", postfix: nameof(AfterTargetCheckOld));
        Patch(typeof(AiTaskBaseTargetableR), "TargetablePlayerMode", postfix: nameof(AfterTargetCheckNew));
        // AFK players do not have to sleep for other players to skip the night.
        Patch(typeof(ModSleeping), nameof(ModSleeping.AreAllPlayersSleeping), postfix: nameof(AfterSleepCheck));

        logger.VerboseDebug("The AFK protection is active.");
    }

    /// <summary>Stops the tick of an entity behavior from another mod while its player is AFK. Throws if it does not exist.</summary>
    /// <param name="typeName">Full name of the class with its namespace.</param>
    public void FreezeBehavior(string typeName)
    {
        var type = AccessTools.TypeByName(typeName) ?? throw new TypeLoadException($"{typeName} not found");
        Patch(type, nameof(EntityBehavior.OnGameTick), prefix: nameof(BeforeFrozenTick));
    }

    public void Remove()
    {
        harmony.UnpatchAll(HarmonyId);
        if (active == this) active = null;
    }

    private void Patch(Type type, string method, string? prefix = null, string? postfix = null)
    {
        const BindingFlags declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        var target = type.GetMethod(method, declared) ?? throw new MissingMethodException(type.FullName, method);
        harmony.Patch(target, Own(prefix), Own(postfix));
    }

    private static HarmonyMethod? Own(string? name) => name == null ? null : new HarmonyMethod(typeof(AfkProtection), name);

    // In single player the client runs in the same process, but only the server knows who is AFK.
    private static bool IsAfk(Entity? entity) => entity is EntityPlayer player && player.World.Side == EnumAppSide.Server && active?.isAfk(player.PlayerUID) == true;

    // A prefix that returns false skips the original method.

    private static bool BeforeDamage(EntityPlayer __instance, DamageSource? damageSource, ref bool __result)
    {
        if (!IsAfk(__instance) || damageSource?.Type == EnumDamageType.Heal) return true;
        __result = false;
        return false;
    }

    private static void AfterDamage(EntityPlayer __instance, DamageSource? damageSource, float damage, bool __result)
    {
        if (!__result || damage <= 0 || __instance.World.Side != EnumAppSide.Server) return;
        if (damageSource?.Type is EnumDamageType.Heal or EnumDamageType.Hunger) return;
        active?.onDamaged(__instance.PlayerUID);
    }

    private static bool BeforeHunger(EntityBehavior __instance, ref bool __result)
    {
        if (!IsAfk(__instance.entity)) return true;
        __result = false;
        return false;
    }

    private static bool BeforeRegeneration(EntityBehavior __instance) => !IsAfk(__instance.entity);

    private static bool BeforeFrozenTick(EntityBehavior __instance) => !IsAfk(__instance.entity);

    // The original methods also do other things, so they run and only the value is put back.

    private static void BeforeTemperature(EntityBehaviorBodyTemperature __instance, out float? __state)
        => __state = IsAfk(__instance.entity) ? __instance.CurBodyTemperature : null;

    private static void AfterTemperature(EntityBehaviorBodyTemperature __instance, float? __state)
    {
        if (__state != null) __instance.CurBodyTemperature = __state.Value;
    }

    private static void BeforeStability(EntityBehaviorTemporalStabilityAffected __instance, out double? __state)
        => __state = IsAfk(__instance.entity) ? __instance.OwnStability : null;

    private static void AfterStability(EntityBehaviorTemporalStabilityAffected __instance, double? __state)
    {
        if (__state != null) __instance.OwnStability = __state.Value;
    }

    private static void AfterTargetCheckOld(IPlayer? player, ref bool __result)
    {
        if (IsAfk(player?.Entity)) __result = false;
    }

    private static void AfterTargetCheckNew(EntityPlayer target, ref bool __result)
    {
        if (IsAfk(target)) __result = false;
    }

    private static void AfterSleepCheck(ref bool __result)
    {
        var protection = active;
        if (protection == null) return;

        bool hasAfkPlayer = false;
        int sleepingPlayers = 0;
        int awakePlayers = 0;

        foreach (var player in protection.api.World.AllOnlinePlayers.OfType<IServerPlayer>())
        {
            if (player.ConnectionState != EnumClientState.Playing || player.WorldData.CurrentGameMode == EnumGameMode.Spectator) continue;

            if (protection.isAfk(player.PlayerUID))
            {
                hasAfkPlayer = true;
                continue;
            }

            if (player.Entity?.MountedOn is BlockEntityBed) sleepingPlayers++;
            else awakePlayers++;
        }

        if (hasAfkPlayer) __result = sleepingPlayers > 0 && awakePlayers == 0;
    }
}
