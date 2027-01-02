using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace TrksEssentials.MapTools;

/// <summary>What a player has set for the own map. It is stored on the own computer and counts on every server.</summary>
public class MapPreferences
{
    // Not the settings file of the mod: that one belongs to the server.
    private const string FileName = "trksessentials-map.json";

    public const int MinIconPercent = 50, MaxIconPercent = 250, MaxColors = 24;

    /// <summary>Size of the waypoint icons on the map. 100 is the size the game has.</summary>
    public int IconPercent { get; set; } = 100;

    /// <summary>Own waypoint colours, such as "#FF9D1C".</summary>
    public List<string> Colors { get; set; } = [];

    public static MapPreferences Load(ICoreClientAPI api, ILogger logger)
    {
        MapPreferences? loaded = null;
        try
        {
            loaded = api.LoadModConfig<MapPreferences>(FileName);
        }
        catch (Exception e)
        {
            logger.Warning("{0} cannot be read, the map uses the normal settings: {1}", FileName, e.Message);
        }

        loaded ??= new MapPreferences();
        loaded.IconPercent = Math.Clamp(loaded.IconPercent, MinIconPercent, MaxIconPercent);
        loaded.Colors = (loaded.Colors ?? []).Where(color => HsvColor.TryParse(color, out _)).Select(color => color.ToUpperInvariant()).Distinct().Take(MaxColors).ToList();
        return loaded;
    }

    public void Save(ICoreClientAPI api) => api.StoreModConfig(this, FileName);
}
