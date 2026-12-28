using System;
using System.Collections.Generic;
using System.Linq;
using TrksEssentials.Modules;
using TrksEssentials.Modules.Afk;
using TrksEssentials.Modules.Back;
using TrksEssentials.Shared;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace TrksEssentials;

/// <summary>Reads the settings and starts every module that is switched on. New modules are added in CreateModules.</summary>
public class TrksEssentialsModSystem : ModSystem
{
    public const string LangDomain = "trksessentials";

    private const string ConfigFile = "trksessentials.json";
    private const string Repository = "https://github.com/TRKS-Collective/trks-essentials";
    private const string ModDbPage = ""; // Not published there yet.

    private readonly List<IEssentialsModule> running = new();
    private UpdateCheck? updateCheck;

    public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Server;

    // After TRKS Stacks (10), so its switch for update notifications controls the check that all TRKS mods share.
    public override double ExecuteOrder() => 11;

    public override void StartServerSide(ICoreServerAPI api)
    {
        var config = LoadConfig(api);
        foreach (var module in CreateModules(api, config)) TryStart(api, module);
        Mod.Logger.Notification("Active modules: {0}", running.Count == 0 ? "none" : string.Join(", ", running.Select(module => module.Name)));

        if (!config.JoinMessage) return;
        var message = new ActiveModsMessage(api, Mod.Info!, Repository, ModDbPage);
        updateCheck = new UpdateCheck(api, Mod.Logger, message.SetPublishedMods);
        if (config.UpdateCheck) updateCheck.Start();
    }

    public override void Dispose()
    {
        foreach (var module in running) module.Dispose();
        running.Clear();
        updateCheck?.Dispose();
    }

    private IEssentialsModule[] CreateModules(ICoreServerAPI api, EssentialsConfig config)
    {
        var afk = new AfkModule(api, config.Afk, Mod.Logger);
        var back = new BackModule(api, config.Back);

        // Otherwise a protected player could travel to a dangerous death point and stay protected there.
        back.Teleporting += afk.Interrupt;

        return [afk, back];
    }

    private void TryStart(ICoreServerAPI api, IEssentialsModule module)
    {
        if (!module.Enabled) return;

        if (api.ModLoader.IsModEnabled(module.StandaloneModId))
        {
            Mod.Logger.Warning("Module {0} stays off, because the standalone mod \"{1}\" is installed. Remove that mod to use the module.", module.Name, module.StandaloneModId);
            return;
        }

        if (api.ChatCommands.Get(module.Command) != null)
        {
            Mod.Logger.Warning("Module {0} stays off, because another mod already uses /{1}.", module.Name, module.Command);
            return;
        }

        try
        {
            module.Start();
            running.Add(module);
        }
        catch (Exception e)
        {
            // One broken module must not take the others down.
            Mod.Logger.Error("Module {0} could not be started and stays off.", module.Name);
            Mod.Logger.Error(e);
            module.Dispose();
        }
    }

    private EssentialsConfig LoadConfig(ICoreServerAPI api)
    {
        try
        {
            var config = api.LoadModConfig<EssentialsConfig>(ConfigFile) ?? new EssentialsConfig();
            config.Afk ??= new();
            config.Back ??= new();
            api.StoreModConfig(config, ConfigFile);
            return config;
        }
        catch (Exception e)
        {
            // Do not write here, so a file with a typo is not overwritten.
            Mod.Logger.Error("Could not read {0}, using default settings.", ConfigFile);
            Mod.Logger.Error(e);
            return new EssentialsConfig();
        }
    }
}
