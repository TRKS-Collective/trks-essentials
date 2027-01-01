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

/// <summary>The settings file, with one section per module.</summary>
public class EssentialsConfig
{
    public AfkConfig Afk { get; set; } = new();

    public BackConfig Back { get; set; } = new();

    public HomesConfig Homes { get; set; } = new();

    public SortConfig Sort { get; set; } = new();

    public WaypointShareConfig WaypointShare { get; set; } = new();

    public SessionConfig Session { get; set; } = new();

    public NameColorsConfig NameColors { get; set; } = new();

    public FlyConfig Fly { get; set; } = new();

    public PingConfig Ping { get; set; } = new();

    public StorageConfig Storage { get; set; } = new();

    public TrashConfig Trash { get; set; } = new();

    public AutofillConfig Autofill { get; set; } = new();

    public WaypointTeleportConfig WaypointTeleport { get; set; } = new();

    public NotesConfig Notes { get; set; } = new();

    public StacksConfig Stacks { get; set; } = new();

    /// <summary>The settings of the guilds until 0.6.0. Stay in the file until TRKS Guilds has taken them over, see DropGuilds in TrksEssentialsModSystem.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public JToken? Guild { get; set; }
}
