using TrksCore.Api;

namespace TrksEssentials.Modules.Ping;

public class PingConfig
{
    /// <summary>Switches the ping in the world on or off.</summary>
    [NeedsRestart]
    public bool Enabled { get; set; } = true;

    /// <summary>How many blocks away players can ping something, and how close to it others have to be to see it.</summary>
    [SettingRange(5, 500)]
    public int Range { get; set; } = 50;

    /// <summary>Seconds until a ping disappears.</summary>
    [SettingRange(1, 60)]
    public int Seconds { get; set; } = 8;

    /// <summary>How many pings in a row are allowed before a player has to wait.</summary>
    [SettingRange(1)]
    public int MaxInARow { get; set; } = 3;

    /// <summary>Seconds of that wait. 0 switches it off.</summary>
    [SettingRange(0, 3600)]
    public int PauseSeconds { get; set; } = 10;
}
