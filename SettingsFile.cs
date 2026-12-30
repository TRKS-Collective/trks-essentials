using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using TrksEssentials.Shared;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Answer = (bool Success, string Text);

namespace TrksEssentials;

/// <summary>Reads trksessentials.json, at the start and again for "/op-trks reload essentials".</summary>
public class SettingsFile
{
    private const string FileName = "trksessentials.json";
    private const string GuildsFile = "trksguilds.json";

    // Modules and the update check are only started together with the server.
    private static readonly string[] NeedRestart = ["Enabled", nameof(EssentialsConfig.JoinMessage), nameof(EssentialsConfig.UpdateCheck),
        nameof(EssentialsConfig.ConsoleReport), nameof(EssentialsConfig.ConsoleLogo), nameof(EssentialsConfig.UpdatePopup)];

    private readonly ICoreServerAPI api;
    private readonly ILogger logger;

    public SettingsFile(ICoreServerAPI api, ILogger logger)
    {
        this.api = api;
        this.logger = logger;
        Current = Load();
    }

    /// <summary>The modules keep the sections of it, so a reload changes these objects instead of replacing them.</summary>
    public EssentialsConfig Current { get; }

    /// <summary>Takes over what changed in the file. If it cannot be read, everything stays as it is.</summary>
    /// <param name="onChanged">Called before the answer if a setting now has another value.</param>
    public Answer Reload(string language, Action onChanged)
    {
        EssentialsConfig fresh;
        try
        {
            fresh = Read();
        }
        catch (Exception e)
        {
            logger.Warning("Could not read {0} again, the settings stay as they are: {1}", FileName, e.Message);

            // The game formats every answer once more, so braces in it would be an error.
            string reason = e.Message.Replace("<", "&lt;").Replace('{', '(').Replace('}', ')');
            return (false, PlayerText.In(language, "reload-broken", FileName, reason));
        }

        var changed = new List<string>();
        var waiting = new List<string>();
        TakeOver(fresh, Current, "", changed, waiting);
        if (changed.Count > 0) onChanged();
        logger.Notification("Settings read again. Changed: {0}. Need a restart: {1}.", ListOf(changed), ListOf(waiting));

        var lines = new List<string>();
        if (changed.Count > 0) lines.Add(PlayerText.In(language, "reload-changed", ListOf(changed)));
        if (waiting.Count > 0) lines.Add(PlayerText.In(language, "reload-restart", ListOf(waiting)));
        return (true, lines.Count > 0 ? string.Join('\n', lines) : PlayerText.In(language, "reload-same"));
    }

    private static void TakeOver(object fresh, object current, string path, List<string> changed, List<string> waiting)
    {
        foreach (var property in current.GetType().GetProperties().Where(property => property.CanWrite && property.PropertyType != typeof(JToken)))
        {
            object? newValue = property.GetValue(fresh), oldValue = property.GetValue(current);
            if (property.PropertyType.IsClass && property.PropertyType != typeof(string))
            {
                TakeOver(newValue!, oldValue!, $"{path}{property.Name}.", changed, waiting);
                continue;
            }
            if (Equals(newValue, oldValue)) continue;

            bool needsRestart = NeedRestart.Contains(property.Name);
            (needsRestart ? waiting : changed).Add($"{path}{property.Name} = {(newValue is bool ? newValue.ToString()!.ToLowerInvariant() : Convert.ToString(newValue, CultureInfo.InvariantCulture))}");
            if (!needsRestart) property.SetValue(current, newValue);
        }
    }

    private static string ListOf(List<string> settings) => settings.Count == 0 ? "-" : string.Join(", ", settings);

    private EssentialsConfig Load()
    {
        try
        {
            var config = Read();
            api.StoreModConfig(config, FileName);
            return config;
        }
        catch (Exception e)
        {
            // Do not write here, so a file with a typo is not overwritten.
            logger.Error("Could not read {0}, using default settings.", FileName);
            logger.Error(e);
            return new EssentialsConfig();
        }
    }

    private EssentialsConfig Read()
    {
        var config = api.LoadModConfig<EssentialsConfig>(FileName) ?? new EssentialsConfig();
        config.Afk ??= new();
        config.Back ??= new();
        config.Homes ??= new();
        config.Sort ??= new();
        config.WaypointShare ??= new();
        config.Session ??= new();
        if (File.Exists(Path.Combine(GamePaths.ModConfig, GuildsFile))) config.Guild = null;
        return config;
    }
}
