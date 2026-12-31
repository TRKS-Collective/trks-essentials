using System;
using ProtoBuf;

namespace TrksEssentials.Modules.WaypointTeleport;

public static class WaypointTeleportNetwork
{
    public const string ChannelName = "trksessentials-waypointteleport";

    // Order matters, it has to be the same on both sides.
    public static readonly Type[] MessageTypes = [typeof(TeleportRights), typeof(TeleportRequest), typeof(TeleportRightsRequest)];
}

/// <summary>Server to client: who may teleport, so the map only offers it to them.</summary>
[ProtoContract]
public class TeleportRights
{
    [ProtoMember(1)] public string Privilege { get; set; } = "";
}

/// <summary>Client to server: the game has loaded, who may teleport? The answer is TeleportRights.</summary>
[ProtoContract]
public class TeleportRightsRequest;

/// <summary>Client to server: bring me to this waypoint. The server checks if that is allowed.</summary>
[ProtoContract]
public class TeleportRequest
{
    [ProtoMember(1)] public string WaypointId { get; set; } = "";
}
