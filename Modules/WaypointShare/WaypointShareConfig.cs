namespace TrksEssentials.Modules.WaypointShare;

public class WaypointShareConfig
{
    public bool Enabled { get; set; } = true;

    /// <summary>Privilege needed to run /wp-share. "chat" is granted to every player by default.</summary>
    public string RequiredPrivilege { get; set; } = "chat";
}
