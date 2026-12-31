using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TrksCore.Api;

namespace TrksEssentials.Modules.Ping;

public class PingConfig
{
    /// <summary>Switches the ping in the world on or off.</summary>
    [NeedsRestart]
    public bool Enabled { get; set; } = true;

    /// <summary>How many blocks away players can ping something, and how close to it others have to be to see it.</summary>
    [SettingRange(5, 500)]
    public int MaxDistance { get; set; } = 150;

    /// <summary>The name of MaxDistance until 0.7.0. Only there to read old files, see TakeOverRange.</summary>
    [JsonProperty("Range", NullValueHandling = NullValueHandling.Ignore)]
    public JToken? OldRange { get; set; }

    /// <summary>Seconds until a ping disappears.</summary>
    [SettingRange(1, 60)]
    public int Seconds { get; set; } = 8;

    /// <summary>How many pings in a row are allowed before a player has to wait.</summary>
    [SettingRange(1)]
    public int MaxInARow { get; set; } = 3;

    /// <summary>Seconds of that wait. 0 switches it off.</summary>
    [SettingRange(0, 3600)]
    public int PauseSeconds { get; set; } = 10;

    /// <summary>
    /// The old default of 50 was written into every file, so nobody can tell if an admin wanted it. That is why the setting got a new
    /// name: 50 becomes the new default, every other number is kept.
    /// </summary>
    public void TakeOverRange()
    {
        const int oldDefault = 50;
        if (OldRange is { Type: JTokenType.Integer } old && (int)old != oldDefault) MaxDistance = (int)old;
        OldRange = null;
    }
}
