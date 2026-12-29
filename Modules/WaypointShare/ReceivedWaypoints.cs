using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Server;
using Vintagestory.API.Util;

namespace TrksEssentials.Modules.WaypointShare;

/// <summary>Remembers which waypoints were received from whom. The waypoints of the game have no field for that.</summary>
public sealed class ReceivedWaypoints
{
    private const string StorageKey = "trksessentials:receivedwaypoints";

    private readonly ICoreServerAPI api;
    private readonly Func<IEnumerable<string>?> existingIds;
    private Dictionary<string, string> senderById = new();

    /// <param name="existingIds">Ids of all waypoints on the map. Entries of deleted waypoints are not saved again. Null if the map is not available.</param>
    public ReceivedWaypoints(ICoreServerAPI api, Func<IEnumerable<string>?> existingIds)
    {
        this.api = api;
        this.existingIds = existingIds;

        // Stays subscribed: on shutdown the game disposes the mods first and saves the world after that.
        api.Event.SaveGameLoaded += Load;
        api.Event.GameWorldSave += Save;
    }

    public void Add(string waypointId, string senderName) => senderById[waypointId] = senderName;

    /// <summary>Name of the player who shared this waypoint, or null if the owner created it.</summary>
    public string? SenderOf(string? waypointId) => waypointId == null ? null : senderById.GetValueOrDefault(waypointId);

    private void Load() => senderById = api.WorldManager.SaveGame.GetData<Dictionary<string, string>?>(StorageKey, null) ?? new();

    private void Save()
    {
        if (existingIds()?.ToHashSet() is { } existing)
        {
            foreach (string id in senderById.Keys.Where(id => !existing.Contains(id)).ToList()) senderById.Remove(id);
        }
        api.WorldManager.SaveGame.StoreData(StorageKey, SerializerUtil.Serialize(senderById));
    }
}
