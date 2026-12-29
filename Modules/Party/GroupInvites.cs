using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.Server;

namespace TrksEssentials.Modules.Party;

/// <summary>
/// The open invitations of /group. The mod API does not offer them, so this reads the list of the game itself.
/// If a game update changes it, the window shows no invitations and players accept them in the chat as before.
/// </summary>
public class GroupInvites
{
    private readonly Dictionary<string, string> invites; // "groupId-playerUid" to playerUid

    public GroupInvites(ICoreServerAPI api, ILogger logger)
    {
        var systems = AccessTools.Field(typeof(ServerMain), "Systems")?.GetValue(api.World) as ServerSystem[];
        var groupSystem = systems?.OfType<ServerySystemPlayerGroups>().FirstOrDefault();
        if (groupSystem == null) logger.Warning("The party window cannot show invitations, this game version may not be supported. They still work in the chat.");
        invites = groupSystem?.InviteRequests ?? new();
    }

    public bool Has(int groupId, string playerUid) => invites.ContainsKey(Key(groupId, playerUid));

    /// <summary>The game keeps an invitation after it was accepted, so a kicked player could come back with it.</summary>
    public void Remove(int groupId, string playerUid) => invites.Remove(Key(groupId, playerUid));

    /// <summary>Does that for invitations accepted in the chat.</summary>
    public void RemoveAccepted(IServerPlayer player)
    {
        foreach (int groupId in player.ServerData.PlayerGroupMemberships.Keys) Remove(groupId, player.PlayerUID);
    }

    private static string Key(int groupId, string playerUid) => $"{groupId}-{playerUid}";
}
