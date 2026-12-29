using System;
using System.Collections.Generic;
using System.Linq;
using TrksEssentials.Modules;
using TrksEssentials.Modules.Afk;
using TrksEssentials.Modules.Back;
using TrksEssentials.Modules.Homes;
using TrksEssentials.Modules.Guild;
using TrksEssentials.Modules.Session;
using TrksEssentials.Modules.Sort;
using TrksEssentials.Modules.WaypointShare;
using TrksEssentials.Shared;
using TrksEssentials.Shared.ChatCompletion;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace TrksEssentials;

/// <summary>Reads the settings and starts every module that is switched on. New modules are added in CreateModules.</summary>
public class TrksEssentialsModSystem : ModSystem
{
    public const string LangDomain = "trksessentials";

    private const string ConfigFile = "trksessentials.json";
    private const string Repository = "https://github.com/TRKS-Collective/trks-essentials";
    private const string ModDbPage = "https://mods.vintagestory.at/trkscollectiveessentials";

    private readonly List<IEssentialsModule> running = new();
    private UpdateCheck? updateCheck;
    private ClientPresence? clients;
    private ShareClient? shareClient;
    private GuildClient? guildClient;
    private CompletionClient? completionClient;

    // After TRKS Stacks (10), so its switch for update notifications controls the check that all TRKS mods share.
    public override double ExecuteOrder() => 11;

    public override void StartServerSide(ICoreServerAPI api)
    {
        var config = LoadConfig(api);
        foreach (var module in CreateModules(api, config)) TryStart(api, module);
        clients!.Commands = [.. running.SelectMany(module => module.Commands.Concat(module.Aliases)), CommandHelp.Command];
        if (api.ModLoader.IsModEnabled("trksstacks")) clients.Commands.Add("stacks");
        new CompletionServer(api, running);
        new CommandHelp(api, running, Mod.Info!.Version!).Start(Mod.Logger);
        Mod.Logger.Notification("Active modules: {0}", running.Count == 0 ? "none" : string.Join(", ", running.Select(module => module.Name)));

        if (!config.JoinMessage) return;
        var message = new ActiveModsMessage(api, Mod.Info!, Repository, ModDbPage);
        updateCheck = new UpdateCheck(api, Mod.Logger, message.SetPublishedMods);
        if (config.UpdateCheck) updateCheck.Start();
    }

    /// <summary>Only runs for players who installed the mod. Everybody else can join and use the commands.</summary>
    public override void StartClientSide(ICoreClientAPI api)
    {
        var dotCommands = new DotCommands(api);
        ClientPresence.Announce(api, dotCommands.SetNames);
        new SortClient(api).Start();
        new SessionClient(api, Mod.Logger).Start();
        shareClient = new ShareClient(api, Mod.Logger);
        shareClient.Start();
        guildClient = new GuildClient(api, Mod.Logger);
        guildClient.Start();
        completionClient = new CompletionClient(api, dotCommands);
        completionClient.Start();
    }

    public override void Dispose()
    {
        foreach (var module in running) module.Dispose();
        running.Clear();
        updateCheck?.Dispose();
        shareClient?.Dispose();
        guildClient?.Dispose();
        completionClient?.Dispose();
    }

    private IEssentialsModule[] CreateModules(ICoreServerAPI api, EssentialsConfig config)
    {
        var afk = new AfkModule(api, config.Afk, Mod.Logger);
        var teleport = new SafeTeleport(api);
        clients = new ClientPresence(api);

        // Otherwise a protected player could travel to a dangerous place and stay protected there.
        teleport.Teleporting += afk.Interrupt;

        return
        [
            afk,
            new BackModule(api, config.Back, teleport),
            new HomesModule(api, config.Homes, teleport),
            new SortModule(api, config.Sort),
            new WaypointShareModule(api, config.WaypointShare, clients),
            new GuildModule(api, config.Guild, clients, teleport, Mod.Logger),
            new SessionModule(api, config.Session, clients)
        ];
    }

    private void TryStart(ICoreServerAPI api, IEssentialsModule module)
    {
        if (!module.Enabled) return;

        if (module.StandaloneModId != null && api.ModLoader.IsModEnabled(module.StandaloneModId))
        {
            Mod.Logger.Warning("Module {0} stays off, because the standalone mod \"{1}\" is installed. Remove that mod to use the module.", module.Name, module.StandaloneModId);
            return;
        }

        var taken = module.Commands.FirstOrDefault(command => api.ChatCommands.Get(command) != null);
        if (taken != null)
        {
            Mod.Logger.Warning("Module {0} stays off, because another mod already uses /{1}.", module.Name, taken);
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
            config.Homes ??= new();
            config.Sort ??= new();
            config.WaypointShare ??= new();
            config.Guild ??= new();
            if (config.Party != null) config.Guild.Enabled = config.Party.Enabled;
            config.Party = null;
            config.Session ??= new();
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
