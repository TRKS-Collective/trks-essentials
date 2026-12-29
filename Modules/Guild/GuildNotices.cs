using System;
using System.Linq;
using TrksEssentials.Shared;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksEssentials.Modules.Guild;

/// <summary>Short messages in the chat of a guild. Every player can switch them off.</summary>
public class GuildNotices
{
    private const string OffKey = "trksessentials:guildnoticesoff";

    private readonly ICoreServerAPI api;
    private readonly GuildStore store;

    public GuildNotices(ICoreServerAPI api, GuildStore store)
    {
        this.api = api;
        this.store = store;
    }

    public static bool IsOn(IServerPlayer player) => !player.GetModData(OffKey, false);

    public static void Set(IServerPlayer player, bool on) => player.SetModData(OffKey, !on);

    public void Tell(int guildId, string key, params object[] args) => Tell(guildId, reader => reader.Translate(key, args));

    /// <param name="text">Gets every reader, because each has a language.</param>
    public void Tell(int guildId, System.Func<IServerPlayer, string> text)
    {
        foreach (var player in OnlineMembers(guildId).Where(IsOn)) player.SendMessage(guildId, text(player), EnumChatType.Notification);
    }

    /// <summary>Something that waits for an answer. It goes to the general chat and cannot be switched off.</summary>
    public void TellThose(int guildId, System.Func<string, bool> who, string key, params object[] args)
    {
        foreach (var player in OnlineMembers(guildId).Where(player => who(player.PlayerUID))) player.Tell(key, args);
    }

    public void OnDeath(IServerPlayer dead, DamageSource? cause)
    {
        foreach (int id in store.GuildsOf(dead.PlayerUID).ToList()) Tell(id, "guild-notice-death", dead.PlayerName);
    }

    private IServerPlayer[] OnlineMembers(int guildId)
        => api.World.AllOnlinePlayers.OfType<IServerPlayer>()
            .Where(player => player.ConnectionState == EnumClientState.Playing && store.Find(guildId)?.Members.ContainsKey(player.PlayerUID) == true)
            .ToArray();
}
