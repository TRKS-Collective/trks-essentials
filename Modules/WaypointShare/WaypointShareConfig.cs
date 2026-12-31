using TrksCore.Api;

namespace TrksEssentials.Modules.WaypointShare;

public class WaypointShareConfig
{
    /// <summary>Switches /wp-share, /wplist, /wpdel and the share button on the map on or off.</summary>
    [NeedsRestart]
    public bool Enabled { get; set; } = true;

    /// <summary>Privilege needed for these commands. "chat" is granted to every player by default.</summary>
    [SettingPrivilege]
    public string RequiredPrivilege { get; set; } = "chat";
}
