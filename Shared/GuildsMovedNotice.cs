using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace TrksEssentials.Shared;

/// <summary>Until 0.6.0 the guilds were a part of this mod. Tells admins about TRKS Guilds while the world has guilds that wait for it.</summary>
public class GuildsMovedNotice
{
    private const string GuildsId = "trksguilds";
    private const string SavedGuilds = "trksessentials:guilds"; // TRKS Guilds still uses this name.

    private readonly ICoreServerAPI api;

    public GuildsMovedNotice(ICoreServerAPI api)
    {
        this.api = api;
    }

    public void Start(ILogger logger)
    {
        if (api.ModLoader.IsModEnabled(GuildsId)) return;
        api.Event.SaveGameLoaded += () =>
        {
            if (api.WorldManager.SaveGame.GetData(SavedGuilds) is not { Length: > 0 }) return;
            logger.Warning("The guilds are now their own mod, TRKS Guilds. The guilds of this world are kept and come back as soon as it is installed.");
            api.Event.PlayerNowPlaying += player =>
            {
                if (player.HasPrivilege(Privilege.controlserver)) player.Tell("guilds-moved");
            };
        };
    }
}
