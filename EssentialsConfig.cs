using TrksEssentials.Modules.Afk;
using TrksEssentials.Modules.Back;
using TrksEssentials.Modules.Homes;
using TrksEssentials.Modules.Guild;
using TrksEssentials.Modules.Session;
using TrksEssentials.Modules.Sort;
using TrksEssentials.Modules.WaypointShare;

namespace TrksEssentials;

/// <summary>The settings file, with one section per module.</summary>
public class EssentialsConfig
{
    public AfkConfig Afk { get; set; } = new();

    public BackConfig Back { get; set; } = new();

    public HomesConfig Homes { get; set; } = new();

    public SortConfig Sort { get; set; } = new();

    public WaypointShareConfig WaypointShare { get; set; } = new();

    public GuildConfig Guild { get; set; } = new();

    public SessionConfig Session { get; set; } = new();

    /// <summary>The section for the party window until 0.4.3. Only read once, so a party that was switched off stays off as a guild.</summary>
    public PartySection? Party { get; set; }

    public bool ShouldSerializeParty() => false;

    /// <summary>Shows the list of TRKS mods with their versions and links in chat when an admin joins.</summary>
    public bool JoinMessage { get; set; } = true;

    /// <summary>Looks for newer versions and other TRKS mods on GitHub and in the ModDB and shows them in the same message.</summary>
    public bool UpdateCheck { get; set; } = true;
}

public class PartySection
{
    public bool Enabled { get; set; } = true;
}
