using TrksCore.Api;

namespace TrksEssentials.Modules.WaypointTeleport;

public class WaypointTeleportConfig
{
    /// <summary>Switches the teleport to waypoints on or off.</summary>
    [NeedsRestart]
    public bool Enabled { get; set; } = true;

    /// <summary>Who may use it. Usually only admins have tp, every player has chat.</summary>
    [SettingPrivilege]
    public string RequiredPrivilege { get; set; } = "tp";

    /// <summary>Seconds between two uses. 0 for no wait.</summary>
    [SettingRange(0)]
    public int CooldownSeconds { get; set; }
}
