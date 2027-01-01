using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TrksCore;
using TrksCore.Api;
using TrksCore.Internal;
using TrksEssentials.InventoryBar;
using TrksEssentials.MapTools;
using TrksEssentials.Modules;
using TrksEssentials.Modules.Afk;
using TrksEssentials.Modules.Autofill;
using TrksEssentials.Modules.Back;
using TrksEssentials.Modules.Fly;
using TrksEssentials.Modules.Homes;
using TrksEssentials.Modules.NameColors;
using TrksEssentials.Modules.Notes;
using TrksEssentials.Modules.Ping;
using TrksEssentials.Modules.Session;
using TrksEssentials.Modules.Sort;
using TrksEssentials.Modules.Stacks;
using TrksEssentials.Modules.Storage;
using TrksEssentials.Modules.Trash;
using TrksEssentials.Modules.WaypointShare;
using TrksEssentials.Modules.WaypointTeleport;
using TrksEssentials.ChatCompletion;
using TrksEssentials.Zoom;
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

    // Read in AssetsFinalize, before StartServerSide, because the stack sizes need them that early. Null on the client.
    private SettingsFile<EssentialsConfig>? settings;
    private OldStacksMod? oldStacks;
    private StacksModule? stacks;

    // The client parts that have something to give back when the player leaves the world.
    private readonly List<IDisposable> clientParts = new();

    // After the old mod TRKS Stacks (10), so its command is already known, and before TRKS Guilds (12).
    public override double ExecuteOrder() => 11;

    /// <summary>Runs before StartServerSide, when all items and blocks are known.</summary>
    public override void AssetsFinalize(ICoreAPI api)
    {
        if (api is not ICoreServerAPI server) return;
        oldStacks = new OldStacksMod(server, Mod.Logger);
        settings = new SettingsFile<EssentialsConfig>(server, Mod.Logger, SettingsFileName, prepare: BringUpToDate);
        stacks = new StacksModule(server, Mod, settings, oldStacks);
        stacks.SetSizes();
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        TrksMod.Register(api, Mod, Repository, ModDbPage, ConsoleNotes);
        if (settings == null || oldStacks == null || stacks == null) return;
        var commands = new ModCommands(api, Mod, PlayerText.Texts, "trks-essentials", "essentials");
        stacks.CommandsOfMod = commands;
        foreach (var module in CreateModules(api, commands, settings.Current).Append(stacks)) TryStart(api, module);
        settings.Reloaded = (language, changed) =>
        {
            if (changed.Count > 0) running.ForEach(module => module.OnSettingsChanged());
            return ReloadStacks(language, changed);
        };
        commands.UseSettings(settings);
        DebugCommand.Add(api, PlayerText.Texts, "safe-place", "debug-safe-place", (player, language) => FindSafePlace(api, player, language));

        // Versions of TRKS Stacks before 0.3.0 do not tell their command.
        if (api.ModLoader.IsModEnabled("trksstacks") && !SharedCommands.All(api).ContainsKey("stacks")) SharedCommands.Add(api, "stacks", (_, _) => []);
        new CompletionServer(api, commands, running);
        new GuildsMovedNotice(api).Start(Mod.Logger);
        oldStacks.StartNotice();
        Mod.Logger.Notification("Active modules: {0}", running.Count == 0 ? "none" : string.Join(", ", running.Select(module => module.Name)));
    }

    /// <summary>
    /// Only runs for players who installed the mod. Everybody else can join and use the commands. It also runs on servers without the
    /// mod, so a part that needs the server has to check first if its network channel is connected.
    /// </summary>
    public override void StartClientSide(ICoreClientAPI api)
    {
        new SessionClient(api, Mod.Logger).Start();
        Keep(new PingClient(api)).Start();
        Keep(new ZoomClient(api, Mod.Logger)).Start();
        Keep(new StacksClient(api, Mod.Logger)).Start();
        StartMapTools(api, Keep(new WaypointButtons(api, Mod.Logger)));

        var sort = new SortClient(api);
        sort.Start();
        var storage = new StorageClient(api);
        storage.Start();
        var trash = Keep(new TrashClient(api));
        trash.Start();
        var autofill = new AutofillClient(api);
        autofill.Start();
        var notes = Keep(new NotesClient(api, Mod.Logger));
        notes.Start();
        Keep(new InventoryButtons(api, sort, storage, trash, autofill, notes)).Start();

        Keep(new CompletionClient(api, TrksCoreModSystem.DotCommandsOf(api))).Start();
    }

    /// <summary>Everything around the map. The order of the buttons below the waypoint windows is the order in which they are added here.</summary>
    private void StartMapTools(ICoreClientAPI api, WaypointButtons buttons)
    {
        var preferences = MapPreferences.Load(api, Mod.Logger);
        buttons.Start();
        new OwnColors(api, preferences, buttons).Start();
        new QuickWaypoint(api).Start();

        Keep(new IconSize(api, Mod.Logger, preferences)).Start();
        Keep(new ShareClient(api, buttons)).Start();
        Keep(new WaypointTeleportClient(api, Mod.Logger, buttons)).Start();
    }

    private T Keep<T>(T part) where T : IDisposable
    {
        clientParts.Add(part);
        return part;
    }

    public override void Dispose()
    {
        foreach (var module in running) module.Dispose();
        running.Clear();
        foreach (var part in clientParts) part.Dispose();
        clientParts.Clear();
    }

    private IEnumerable<KeyValuePair<string, string>> ConsoleNotes(string language)
    {
        string Text(string key, params object[] args) => PlayerText.In(language, key, args);

        if (running.Count > 0) yield return new(ConsoleReport.Info, Text("console-modules", string.Join(", ", running.Select(module => module.Name))));
        if (switchedOff.Count > 0) yield return new(ConsoleReport.Info, Text("console-modules-off", string.Join(", ", switchedOff)));
        if (oldStacks is { HasTakenOver: true }) yield return new(ConsoleReport.Info, StacksText.In(language, "console-taken", settings!.Current.Stacks.Multiplier, settings.Current.Stacks.StackSizes?.Count ?? 0));
        if (oldStacks is { IsFileBroken: true }) yield return new(ConsoleReport.Warning, StacksText.In(language, "error-oldfile"));
        foreach (var (key, args) in problems) yield return new(ConsoleReport.Warning, Text(key, args));
        foreach (var (isGood, key, args) in running.SelectMany(module => module.OtherMods)) yield return new(isGood ? ConsoleReport.Works : ConsoleReport.Incompatible, Text(key, args));
    }

    /// <summary>Runs after each reading of the settings file, which can come from an older version.</summary>
    private void BringUpToDate(EssentialsConfig config)
    {
        DropGuilds(config);
        config.Ping.TakeOverRange();
        oldStacks!.TakeOver(config.Stacks);
    }

    /// <summary>Runs after each reload. The line for the admin is only there if the stack sizes changed, or every other setting would repeat it.</summary>
    private string? ReloadStacks(string language, IReadOnlyList<string> changed)
    {
        // A reload can also be the moment when a repaired file of TRKS Stacks is taken over. Only the settings themselves are copied by
        // Core, so without this the next start would take it over once more.
        var current = settings!.Current.Stacks;
        if (oldStacks!.HasTakenOver && !current.TookOverOldMod)
        {
            current.TookOverOldMod = true;
            settings.Save();
        }
        string? problems = running.Contains(stacks!) ? stacks!.OnReloaded(language) : null;
        return changed.Any(path => path.StartsWith("Stacks.")) ? problems : null;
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
            new AutofillModule(api, commands, config.Autofill),
            new WaypointTeleportModule(api, config.WaypointTeleport, teleport),
            new NotesModule(api, commands, config.Notes)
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
