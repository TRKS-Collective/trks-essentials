using TrksCore.Api;

namespace TrksEssentials.Modules.Trash;

public class TrashConfig
{
    /// <summary>Switches the trash can on or off.</summary>
    [NeedsRestart]
    public bool Enabled { get; set; } = true;
}
