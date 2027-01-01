using TrksCore.Api;
using TrksCore.Internal;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TrksEssentials.Modules.Afk;
using TrksEssentials.Modules.Autofill;
using TrksEssentials.Modules.Back;
using TrksEssentials.Modules.Fly;
using TrksEssentials.Modules.Homes;
using TrksEssentials.Modules.NameColors;
using TrksEssentials.Modules.Notes;
using TrksEssentials.Modules.Ping;
using TrksEssentials.Modules.Session;
using TrksEssentials.Modules.Sort;
using TrksEssentials.Modules.Stacks;
using TrksEssentials.Modules.Storage;
using TrksEssentials.Modules.Trash;
using TrksEssentials.Modules.WaypointShare;
using TrksEssentials.Modules.WaypointTeleport;

namespace TrksEssentials;

/// <summary>The settings file, with one section per module. The groups are the pages in the TRKS window.</summary>
public class EssentialsConfig
{
    [SettingGroup("travel")]
    public HomesConfig Homes { get; set; } = new();

    [SettingGroup("travel")]
    public BackConfig Back { get; set; } = new();

    [SettingGroup("travel")]
    public WaypointTeleportConfig WaypointTeleport { get; set; } = new();

    [SettingGroup("map")]
    public WaypointShareConfig WaypointShare { get; set; } = new();

    [SettingGroup("map")]
    public PingConfig Ping { get; set; } = new();

    [SettingGroup("items")]
    public SortConfig Sort { get; set; } = new();

    [SettingGroup("items")]
    public StorageConfig Storage { get; set; } = new();

    [SettingGroup("items")]
    public TrashConfig Trash { get; set; } = new();

    [SettingGroup("items")]
    public AutofillConfig Autofill { get; set; } = new();

    [SettingGroup("items")]
    public StacksConfig Stacks { get; set; } = new();

    [SettingGroup("chat")]
    public NameColorsConfig NameColors { get; set; } = new();

    [SettingGroup("chat")]
    public NotesConfig Notes { get; set; } = new();

    [SettingGroup("more")]
    public AfkConfig Afk { get; set; } = new();

    [SettingGroup("more")]
    public FlyConfig Fly { get; set; } = new();

    [SettingGroup("more")]
    public SessionConfig Session { get; set; } = new();

    /// <summary>The settings of the guilds until 0.6.0. Stay in the file until TRKS Guilds has taken them over, see DropGuilds in TrksEssentialsModSystem.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public JToken? Guild { get; set; }
}
