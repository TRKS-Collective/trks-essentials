using TrksEssentials.Modules.Afk;
using TrksEssentials.Modules.Back;

namespace TrksEssentials;

/// <summary>The settings file, with one section per module.</summary>
public class EssentialsConfig
{
    public AfkConfig Afk { get; set; } = new();

    public BackConfig Back { get; set; } = new();

    /// <summary>Shows the list of TRKS mods with their versions and links in chat when an admin joins.</summary>
    public bool JoinMessage { get; set; } = true;

    /// <summary>Looks for newer versions and other TRKS mods on GitHub and in the ModDB and shows them in the same message.</summary>
    public bool UpdateCheck { get; set; } = true;
}
