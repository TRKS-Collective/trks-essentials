using System;
using System.Collections.Generic;
using TrksEssentials.Shared;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksEssentials.Modules.Back;

/// <summary>Remembers where each player died. /back returns there.</summary>
public sealed class BackModule : IEssentialsModule
{
    // Same key as in the standalone mod trksback, so its saved death points keep working.
    private const string StorageKey = "trks:deathpoint";

    private readonly ICoreServerAPI api;
    private readonly BackConfig config;
    private readonly Dictionary<string, long> lastUseMs = new();

    public BackModule(ICoreServerAPI api, BackConfig config)
    {
        this.api = api;
        this.config = config;
    }

    /// <summary>Runs right before a player is moved to the death point.</summary>
    public event Action<IServerPlayer>? Teleporting;

    public string Name => "Back";
    public bool Enabled => config.Enabled;
    public string Command => "back";
    public string StandaloneModId => "trksback";

    public void Start()
    {
        api.ChatCommands.Create(Command)
            .WithDescription(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:back-description"))
            .RequiresPrivilege(config.RequiredPrivilege)
            .RequiresPlayer()
            .HandleWith(OnCommand);

        api.Event.PlayerDeath += OnPlayerDeath;
    }

    public void Dispose() => api.Event.PlayerDeath -= OnPlayerDeath;

    private void OnPlayerDeath(IServerPlayer player, DamageSource damageSource)
    {
        var pos = player.Entity.Pos;
        player.SetModData(StorageKey, new DeathPoint { X = pos.X, Y = pos.Y, Z = pos.Z, Dimension = pos.Dimension });
    }

    private TextCommandResult OnCommand(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!; // guaranteed by RequiresPlayer()

        if (!player.Entity.Alive) return Fail(player, "back-dead");

        var point = player.GetModData<DeathPoint?>(StorageKey, null);
        if (point == null) return Fail(player, "back-none");

        // Story dimensions need state that a plain teleport does not set up.
        if (point.Dimension != 0 || player.Entity.Pos.Dimension != 0) return Fail(player, "back-dimension");

        int wait = RemainingCooldownSeconds(player);
        if (wait > 0) return Fail(player, "back-cooldown", wait);

        Teleporting?.Invoke(player);

        // Loads the target chunk first and moves the player afterwards.
        player.Entity.TeleportToDouble(point.X, point.Y, point.Z);

        lastUseMs[player.PlayerUID] = api.World.ElapsedMilliseconds;
        if (config.OneUsePerDeath) player.RemoveModdata(StorageKey);

        return TextCommandResult.Success(player.Translate("back-success"));
    }

    private int RemainingCooldownSeconds(IServerPlayer player)
    {
        if (config.CooldownSeconds <= 0 || !lastUseMs.TryGetValue(player.PlayerUID, out long last)) return 0;
        long remainingMs = last + config.CooldownSeconds * 1000L - api.World.ElapsedMilliseconds;
        return remainingMs <= 0 ? 0 : (int)Math.Ceiling(remainingMs / 1000.0);
    }

    private static TextCommandResult Fail(IServerPlayer player, string key, params object[] args)
        => TextCommandResult.Error(player.Translate(key, args), key);
}
