using System;
using System.Collections.Generic;
using System.Linq;
using TrksEssentials.Modules;
using TrksEssentials.Modules.Afk;
using TrksEssentials.Modules.Back;
using TrksEssentials.Modules.Homes;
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

    private const string HelpTopic = "essentials";
    private const string Repository = "https://github.com/TRKS-Collective/trks-essentials";
    private const string ModDbPage = "https://mods.vintagestory.at/trkscollectiveessentials";

    private readonly List<IEssentialsModule> running = new();
    private readonly List<string> switchedOff = new();
    private readonly List<(string TextKey, object[] Args)> problems = new();
    private UpdateCheck? updateCheck;
    private ClientPresence? clients;
    private ShareClient? shareClient;
    private CompletionClient? completionClient;

    // After TRKS Stacks (10), so its switch for update notifications controls the check that all TRKS mods share.
    public override double ExecuteOrder() => 11;

    public override void StartServerSide(ICoreServerAPI api)
    {
        var settings = new SettingsFile(api, Mod.Logger);
        var config = settings.Current;
        new ConsoleReport(api, Mod, config.ConsoleReport, config.ConsoleLogo, ConsoleNotes);
        UpdatePopup.Start(api, config.UpdatePopup);
        foreach (var module in CreateModules(api, config)) TryStart(api, module);
        string[] reload = ReloadCommand.Register(api, Mod.Logger, HelpTopic, language => settings.Reload(language, () => running.ForEach(module => module.OnSettingsChanged()))) ? [ReloadCommand.Command] : [];
        string[] debug = DebugCommand.Register(api, Mod.Logger) ? [DebugCommand.Command] : [];
        DebugCommand.Add(api, "safe-place", "debug-safe-place", (player, language) => FindSafePlace(api, player, language));
        string[] commands = [.. running.SelectMany(module => module.Commands), .. reload, .. debug];
        clients!.Commands = () => [.. commands, .. running.SelectMany(module => module.Aliases), HelpTopic, .. SharedCommands.All(api).Keys];
        if (api.ModLoader.IsModEnabled("trksstacks")) SharedCommands.Add(api, "stacks", (_, _) => []);
        new CompletionServer(api, running);
        new CommandHelp(api, Mod.Info!, HelpTopic, commands).Start(Mod.Logger);
        Mod.Logger.Notification("Active modules: {0}", running.Count == 0 ? "none" : string.Join(", ", running.Select(module => module.Name)));

        if (!config.JoinMessage) return;
        new GuildsMovedNotice(api).Start(Mod.Logger);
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
        completionClient = new CompletionClient(api, dotCommands);
        completionClient.Start();
        UpdatePopup.Start(api);
    }

    public override void Dispose()
    {
        foreach (var module in running) module.Dispose();
        running.Clear();
        updateCheck?.Dispose();
        shareClient?.Dispose();
        completionClient?.Dispose();
    }

    private IEnumerable<KeyValuePair<string, string>> ConsoleNotes(string language)
    {
        string Text(string key, params object[] args) => PlayerText.In(language, key, args);

        if (running.Count > 0) yield return new(ConsoleReport.Info, Text("console-modules", string.Join(", ", running.Select(module => module.Name))));
        if (switchedOff.Count > 0) yield return new(ConsoleReport.Info, Text("console-modules-off", string.Join(", ", switchedOff)));
        foreach (var (key, args) in problems) yield return new(ConsoleReport.Warning, Text(key, args));
        foreach (var (isGood, key, args) in running.SelectMany(module => module.OtherMods)) yield return new(isGood ? ConsoleReport.Works : ConsoleReport.Warning, Text(key, args));
    }

    /// <summary>Where /back and /home would put a player who had died or saved a home right here. Nobody is moved.</summary>
    private static (bool Success, string Text) FindSafePlace(ICoreServerAPI api, IServerPlayer? player, string language)
    {
        string Text(string key, params object[] args) => PlayerText.In(language, "debug-" + key, args);

        if (player == null) return (false, Text("needs-player"));
        const int radius = 24;
        var here = player.Entity.Pos.XYZ;
        var place = new SafePlaceFinder(api.World.BlockAccessor, player.Entity.CollisionBox).Find(here, radius);
        if (place == null) return (true, DebugCommand.Mark + Text("safe-place-none", radius));
        double distance = place.DistanceTo(here);
        if (distance < 1) return (true, DebugCommand.Mark + Text("safe-place-here"));
        var spawn = api.World.DefaultSpawnPosition;
        return (true, DebugCommand.Mark + Text("safe-place-near", (int)Math.Ceiling(distance), (int)(place.X - spawn.X), (int)place.Y, (int)(place.Z - spawn.Z)));
    }

    private IEssentialsModule[] CreateModules(ICoreServerAPI api, EssentialsConfig config)
    {
        var afk = new AfkModule(api, config.Afk, Mod.Logger);
        var teleport = new SafeTeleport(api);
        clients = new ClientPresence(api);

        return
        [
            afk,
            new BackModule(api, config.Back, teleport),
            new HomesModule(api, config.Homes, teleport),
            new SortModule(api, config.Sort),
            new WaypointShareModule(api, config.WaypointShare, clients),
            new SessionModule(api, config.Session, clients)
        ];
    }

    private void TryStart(ICoreServerAPI api, IEssentialsModule module)
    {
        if (!module.Enabled)
        {
            switchedOff.Add(module.Name);
            return;
        }

        if (module.StandaloneModId != null && api.ModLoader.IsModEnabled(module.StandaloneModId))
        {
            Mod.Logger.Warning("Module {0} stays off, because the standalone mod \"{1}\" is installed. Remove that mod to use the module.", module.Name, module.StandaloneModId);
            problems.Add(("console-standalone", [module.Name, module.StandaloneModId]));
            return;
        }

        var taken = module.Commands.FirstOrDefault(command => api.ChatCommands.Get(command) != null);
        if (taken != null)
        {
            Mod.Logger.Warning("Module {0} stays off, because another mod already uses /{1}.", module.Name, taken);
            problems.Add(("console-command-taken", [module.Name, taken]));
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
            problems.Add(("console-module-failed", [module.Name]));
            module.Dispose();
        }
    }
}
