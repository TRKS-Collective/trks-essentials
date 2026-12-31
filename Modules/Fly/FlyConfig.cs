using TrksCore.Api;

namespace TrksEssentials.Modules.Fly;

public class FlyConfig
{
    /// <summary>Switches /fly for admins on or off.</summary>
    [NeedsRestart]
    public bool Enabled { get; set; } = true;
}
