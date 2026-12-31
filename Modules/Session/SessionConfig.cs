using TrksCore.Api;

namespace TrksEssentials.Modules.Session;

public class SessionConfig
{
    /// <summary>Switches /quit, /exit and /reconnect on or off.</summary>
    [NeedsRestart]
    public bool Enabled { get; set; } = true;
}
