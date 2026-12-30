using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TrksEssentials.Modules.Afk;
using TrksEssentials.Modules.Back;
using TrksEssentials.Modules.Homes;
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

    public SessionConfig Session { get; set; } = new();

    /// <summary>The settings of the guilds until 0.6.0. Stay in the file until TRKS Guilds has taken them over, see SettingsFile.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public JToken? Guild { get; set; }

    /// <summary>Shows the list of TRKS mods with their versions and links in chat when an admin joins.</summary>
    public bool JoinMessage { get; set; } = true;

    /// <summary>Looks for newer versions and other TRKS mods on GitHub and in the ModDB and shows them in the same message.</summary>
    public bool UpdateCheck { get; set; } = true;

    /// <summary>Shows the TRKS logo and the state of all TRKS mods in the console of a dedicated server. False in one TRKS mod switches it off for all.</summary>
    public bool ConsoleReport { get; set; } = true;

    /// <summary>The logo in it: "auto" takes simple characters if the console cannot show the real logo, "full" and "plain" force one of them, "off" leaves it out.</summary>
    public string ConsoleLogo { get; set; } = "auto";

    /// <summary>Who sees a popup in the game when there is a new version: "admins", "all" or "off". It is the same popup for all TRKS mods, so "off" in one of them counts for all.</summary>
    public string UpdatePopup { get; set; } = "admins";
}
