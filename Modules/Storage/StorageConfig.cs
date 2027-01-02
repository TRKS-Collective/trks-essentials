using TrksCore.Api;

namespace TrksEssentials.Modules.Storage;

public class StorageConfig
{
    /// <summary>Switches /takeall, /storeall and their buttons on or off.</summary>
    [NeedsRestart]
    public bool Enabled { get; set; } = true;
}
