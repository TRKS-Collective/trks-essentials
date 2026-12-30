using System;
using System.Collections.Generic;
using TrksEssentials.Shared;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace TrksEssentials.Modules.Back;

/// <summary>Remembers where each player died. /back returns there, or to the nearest safe place.</summary>
public sealed class BackModule : IEssentialsModule
{
    // Same key as in the standalone mod trksback, so its saved death points keep working.
    private const string StorageKey = "trks:deathpoint";

    private readonly ICoreServerAPI api;
    private readonly ModCommands commands;
    private readonly BackConfig config;
    private readonly Dictionary<string, long> lastUseMs = new();

    private readonly SafeTeleport teleport;

    public BackModule(ICoreServerAPI api, ModCommands commands, BackConfig config, SafeTeleport teleport)
    {
        this.api = api;
        this.commands = commands;
        this.config = config;
        this.teleport = teleport;
    }

    public string Name => "Back";
    public bool Enabled => config.Enabled;
    public string[] Commands => ["back"];
    public string StandaloneModId => "trksback";

    public void Start()
    {
        commands.Add("back")
            .WithDescription(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:back-description"))
            .RequiresPrivilege(config.RequiredPrivilege)
            .RequiresPlayer()
            .HandleWith(OnCommand);

        api.Event.PlayerDeath += OnPlayerDeath;
    }

    public void OnSettingsChanged()
    {
        foreach (string command in Commands) commands.Get(command)?.RequiresPrivilege(config.RequiredPrivilege);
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

        teleport.Start(player, new Vec3d(point.X, point.Y, point.Z), config.SafeSearchRadius, result => OnTeleported(player, result));
        return TextCommandResult.Success();
    }

    private void OnTeleported(IServerPlayer player, TeleportResult result)
    {
        if (result == TeleportResult.NoSafePlace)
        {
            player.Tell("back-unsafe", config.SafeSearchRadius);
            return;
        }

        lastUseMs[player.PlayerUID] = api.World.ElapsedMilliseconds;
        if (config.OneUsePerDeath) player.RemoveModdata(StorageKey);
        player.Tell(result == TeleportResult.Exact ? "back-success" : "back-success-near");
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
