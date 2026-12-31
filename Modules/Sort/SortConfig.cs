using TrksCore.Api;

namespace TrksEssentials.Modules.Sort;

public class SortConfig
{
    /// <summary>Switches /sort and the middle mouse button on or off.</summary>
    [NeedsRestart]
    public bool Enabled { get; set; } = true;
}
