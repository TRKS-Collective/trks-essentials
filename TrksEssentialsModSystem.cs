using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TrksCore;
using TrksCore.Api;
using TrksCore.Internal;
using TrksEssentials.InventoryBar;
using TrksEssentials.Modules;
using TrksEssentials.Modules.Afk;
using TrksEssentials.Modules.Autofill;
using TrksEssentials.Modules.Back;
using TrksEssentials.Modules.Fly;
using TrksEssentials.Modules.Homes;
using TrksEssentials.Modules.NameColors;
using TrksEssentials.Modules.Ping;
using TrksEssentials.Modules.Session;
using TrksEssentials.Modules.Sort;
using TrksEssentials.Modules.Storage;
using TrksEssentials.Modules.Trash;
using TrksEssentials.Modules.WaypointShare;
using TrksEssentials.ChatCompletion;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksEssentials;

/// <summary>Reads the settings and starts every module that is switched on. New modules are added in CreateModules.</summary>
public class TrksEssentialsModSystem : ModSystem
{
    public const string LangDomain = "trksessentials";

    private const string SettingsFileName = "trksessentials.json", GuildsFileName = "trksguilds.json";
    private const string Repository = "https://github.com/TRKS-Collective/trks-essentials";
    private const string ModDbPage = "https://mods.vintagestory.at/trkscollectiveessentials";

    private readonly List<IEssentialsModule> running = new();
    private readonly List<string> switchedOff = new();
    private readonly List<(string TextKey, object[] Args)> problems = new();
    private ShareClient? shareClient;
    private PingClient? pingClient;
    private TrashClient? trashClient;
    private InventoryButtons? inventoryButtons;
    private CompletionClient? completionClient;

    // After TRKS Stacks (10), so its command is already known, and before TRKS Guilds (12).
    public override double ExecuteOrder() => 11;

    public override void StartServerSide(ICoreServerAPI api)
    {
        TrksMod.Register(api, Mod, Repository, ModDbPage, ConsoleNotes);
        var settings = new SettingsFile<EssentialsConfig>(api, Mod.Logger, SettingsFileName, prepare: DropGuilds);
        var commands = new ModCommands(api, Mod, PlayerText.Texts, "trks-essentials", "essentials");
        foreach (var module in CreateModules(api, commands, settings.Current)) TryStart(api, module);
        settings.Reloaded = (_, changed) =>
        {
            if (changed.Count > 0) running.ForEach(module => module.OnSettingsChanged());
            return null;
        };
        commands.UseSettings(settings);
        DebugCommand.Add(api, PlayerText.Texts, "safe-place", "debug-safe-place", (player, language) => FindSafePlace(api, player, language));

        // Versions of TRKS Stacks before 0.3.0 do not tell their command.
        if (api.ModLoader.IsModEnabled("trksstacks") && !SharedCommands.All(api).ContainsKey("stacks")) SharedCommands.Add(api, "stacks", (_, _) => []);
        new CompletionServer(api, commands, running);
        new GuildsMovedNotice(api).Start(Mod.Logger);
        Mod.Logger.Notification("Active modules: {0}", running.Count == 0 ? "none" : string.Join(", ", running.Select(module => module.Name)));
    }

    /// <summary>Only runs for players who installed the mod. Everybody else can join and use the commands.</summary>
    public override void StartClientSide(ICoreClientAPI api)
    {
        var sort = new SortClient(api);
        sort.Start();
        new SessionClient(api, Mod.Logger).Start();
        shareClient = new ShareClient(api, Mod.Logger);
        shareClient.Start();
        pingClient = new PingClient(api);
        pingClient.Start();
        var storage = new StorageClient(api);
        storage.Start();
        trashClient = new TrashClient(api);
        trashClient.Start();
        var autofill = new AutofillClient(api);
        autofill.Start();
        inventoryButtons = new InventoryButtons(api, sort, storage, trashClient, autofill);
        inventoryButtons.Start();
        completionClient = new CompletionClient(api, TrksCoreModSystem.DotCommandsOf(api));
        completionClient.Start();
    }

    public override void Dispose()
    {
        foreach (var module in running) module.Dispose();
        running.Clear();
        shareClient?.Dispose();
        pingClient?.Dispose();
        inventoryButtons?.Dispose();
        trashClient?.Dispose();
        completionClient?.Dispose();
    }

    private IEnumerable<KeyValuePair<string, string>> ConsoleNotes(string language)
    {
        string Text(string key, params object[] args) => PlayerText.In(language, key, args);

        if (running.Count > 0) yield return new(ConsoleReport.Info, Text("console-modules", string.Join(", ", running.Select(module => module.Name))));
        if (switchedOff.Count > 0) yield return new(ConsoleReport.Info, Text("console-modules-off", string.Join(", ", switchedOff)));
        foreach (var (key, args) in problems) yield return new(ConsoleReport.Warning, Text(key, args));
        foreach (var (isGood, key, args) in running.SelectMany(module => module.OtherMods)) yield return new(isGood ? ConsoleReport.Works : ConsoleReport.Incompatible, Text(key, args));
    }

    /// <summary>The settings of the guilds from before 0.6.1 stay in the file until TRKS Guilds has taken them over.</summary>
    private static void DropGuilds(EssentialsConfig config)
    {
        if (File.Exists(Path.Combine(GamePaths.ModConfig, GuildsFileName))) config.Guild = null;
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

    private IEssentialsModule[] CreateModules(ICoreServerAPI api, ModCommands commands, EssentialsConfig config)
    {
        var afk = new AfkModule(api, commands, config.Afk);
        var teleport = new SafeTeleport(api);

        return
        [
            afk,
            new BackModule(api, commands, config.Back, teleport),
            new HomesModule(api, commands, config.Homes, teleport),
            new SortModule(api, commands, config.Sort),
            new WaypointShareModule(api, commands, config.WaypointShare),
            new SessionModule(api, commands, config.Session),
            new NameColorsModule(api, commands, config.NameColors),
            new FlyModule(api, commands, config.Fly),
            new PingModule(api, config.Ping, player => config.NameColors.Enabled ? NameColorsModule.ColorOf(player) : PingMark.DefaultColor),
            new StorageModule(api, commands, config.Storage),
            new TrashModule(api, commands, config.Trash),
            new AutofillModule(api, commands, config.Autofill)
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
