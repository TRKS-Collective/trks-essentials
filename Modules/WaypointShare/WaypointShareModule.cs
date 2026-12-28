using System;
using System.Collections.Generic;
using System.Linq;
using TrksEssentials.Shared;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace TrksEssentials.Modules.WaypointShare;

/// <summary>/wp-share copies waypoints to the map of another player or of all members of a group.</summary>
public sealed class WaypointShareModule : IEssentialsModule
{
    private readonly ICoreServerAPI api;
    private readonly WaypointShareConfig config;

    public WaypointShareModule(ICoreServerAPI api, WaypointShareConfig config)
    {
        this.api = api;
        this.config = config;
    }

    public string Name => "Waypoint sharing";
    public bool Enabled => config.Enabled;
    public string[] Commands => ["wp-share"];

    public void Start()
    {
        var parsers = api.ChatCommands.Parsers;
        api.ChatCommands.Create("wp-share")
            .WithDescription(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:share-description"))
            .RequiresPrivilege(config.RequiredPrivilege)
            .RequiresPlayer()
            .WithArgs(parsers.Word("all|id"), parsers.All("player|group"))
            .HandleWith(OnCommand);
    }

    public void Dispose()
    {
    }

    private TextCommandResult OnCommand(TextCommandCallingArgs args)
    {
        var sender = (IServerPlayer)args.Caller.Player!; // guaranteed by RequiresPlayer()

        var layer = api.ModLoader.GetModSystem<WorldMapManager>()?.MapLayers.OfType<WaypointMapLayer>().FirstOrDefault();
        if (layer == null || !api.World.Config.GetBool("allowMap", true)) return Fail(sender, "share-nomap");

        // The same order as in /waypoint list, so the numbers match.
        var own = layer.Waypoints.Where(waypoint => waypoint.OwningPlayerUid == sender.PlayerUID).ToList();
        if (own.Count == 0) return Fail(sender, "share-none");

        string which = (string)args[0];
        List<Waypoint> shared;
        if (which.Equals("all", StringComparison.OrdinalIgnoreCase)) shared = own;
        else if (int.TryParse(which, out int id) && id >= 0 && id < own.Count) shared = [own[id]];
        else return Fail(sender, "share-badid", own.Count - 1);

        string target = ((string)args[1]).Trim();
        var player = api.PlayerData.GetPlayerDataByLastKnownName(target);
        if (player != null)
        {
            if (player.PlayerUID == sender.PlayerUID) return Fail(sender, "share-self");
            int added = Copy(layer, sender, shared, player.PlayerUID);
            return added == 0
                ? Fail(sender, "share-known", player.LastKnownPlayername)
                : Success(sender, "share-player", added, player.LastKnownPlayername);
        }

        // Groups of other people are treated as unknown, so nobody can send something to strangers or find out their groups.
        var group = api.Groups.GetPlayerGroupByName(target);
        if (group == null || !sender.ServerData.PlayerGroupMemberships.ContainsKey(group.Uid)) return Fail(sender, "share-unknown", Escape(target));

        var members = api.PlayerData.PlayerDataByUid.Values
            .Where(data => data.PlayerUID != sender.PlayerUID && data.PlayerGroupMemberships.ContainsKey(group.Uid))
            .Select(data => data.PlayerUID)
            .ToList();
        if (members.Count == 0) return Fail(sender, "share-emptygroup", Escape(group.Name));

        int receivers = members.Count(uid => Copy(layer, sender, shared, uid) > 0);
        return receivers == 0
            ? Fail(sender, "share-known", Escape(group.Name))
            : Success(sender, "share-group", shared.Count, Escape(group.Name), receivers);
    }

    /// <summary>Returns how many waypoints were new for the receiver. Works for offline players too.</summary>
    private int Copy(WaypointMapLayer layer, IServerPlayer sender, List<Waypoint> shared, string receiverUid)
    {
        var known = layer.Waypoints.Where(waypoint => waypoint.OwningPlayerUid == receiverUid).ToList();
        var copies = shared
            .Where(waypoint => !known.Exists(other => IsSame(waypoint, other)))
            .Select(waypoint => new Waypoint
            {
                Position = waypoint.Position.Clone(),
                Title = waypoint.Title,
                Text = waypoint.Text,
                Color = waypoint.Color,
                Icon = waypoint.Icon,
                ShowInWorld = waypoint.ShowInWorld,
                OwningPlayerUid = receiverUid,
                Guid = Guid.NewGuid().ToString()
            })
            .ToList();
        if (copies.Count == 0) return 0;

        layer.Waypoints.AddRange(copies);
        if (api.World.PlayerByUid(receiverUid) is IServerPlayer { ConnectionState: EnumClientState.Playing } receiver)
        {
            layer.ResendWaypoints(receiver);
            if (copies.Count == 1) receiver.Tell("share-received-one", sender.PlayerName, Escape(copies[0].Title));
            else receiver.Tell("share-received", sender.PlayerName, copies.Count);
        }
        return copies.Count;
    }

    private static bool IsSame(Waypoint a, Waypoint b) => a.Title == b.Title && a.Position.DistanceTo(b.Position) < 1;

    // Chat messages can contain markup, and players choose these texts themselves.
    private static string Escape(string? text) => (text ?? "").Replace("<", "&lt;").Replace(">", "&gt;");

    private static TextCommandResult Success(IServerPlayer player, string key, params object[] args)
        => TextCommandResult.Success(player.Translate(key, args));

    private static TextCommandResult Fail(IServerPlayer player, string key, params object[] args)
        => TextCommandResult.Error(player.Translate(key, args), key);
}
