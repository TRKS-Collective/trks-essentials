using System;
using System.Collections.Generic;
using ProtoBuf;

namespace TrksEssentials.Modules.WaypointShare;

public static class ShareNetwork
{
    public const string ChannelName = "trksessentials-waypoints";

    // Order matters, it has to be the same on both sides.
    public static readonly Type[] MessageTypes = [typeof(ShareWindowRequest), typeof(ShareWindow), typeof(ShareRequest), typeof(ShareReply), typeof(OwnWaypointsRequest)];
}

public enum ShareTarget
{
    Player = 1,
    Group = 2,
    Everyone = 3
}

/// <summary>
/// Client to server: the game has loaded, please send my waypoints. The game only sends them once the map is open, but the key for
/// quick waypoints needs them earlier to find the next free name.
/// </summary>
[ProtoContract]
public class OwnWaypointsRequest;

/// <summary>Client to server: the player clicked "Share" on the map.</summary>
[ProtoContract]
public class ShareWindowRequest
{
    [ProtoMember(1)] public string WaypointId { get; set; } = "";

    /// <summary>For a waypoint that is just being created.</summary>
    [ProtoMember(2)] public bool ForNew { get; set; }
}

/// <summary>Server to client: open the window with these choices.</summary>
[ProtoContract]
public class ShareWindow
{
    [ProtoMember(1)] public List<string> WaypointIds { get; set; } = new();
    [ProtoMember(2)] public List<string> WaypointTitles { get; set; } = new();

    /// <summary>The waypoint to start with, or empty for all of them.</summary>
    [ProtoMember(3)] public string SelectedId { get; set; } = "";

    /// <summary>All other players the server knows, the ones that are online first.</summary>
    [ProtoMember(4)] public List<string> Players { get; set; } = new();
    [ProtoMember(5)] public int OnlineCount { get; set; }
    [ProtoMember(6)] public List<string> Groups { get; set; } = new();

    /// <summary>The waypoint does not exist yet, so the window only asks for the receivers.</summary>
    [ProtoMember(7)] public bool ForNew { get; set; }
}

/// <summary>Client to server: share. The server checks everything again.</summary>
[ProtoContract]
public class ShareRequest
{
    /// <summary>Empty for all waypoints.</summary>
    [ProtoMember(1)] public string WaypointId { get; set; } = "";
    [ProtoMember(4)] public List<ShareReceiver> Receivers { get; set; } = new();

    /// <summary>Title of the waypoint that was created right before this message. Empty otherwise.</summary>
    [ProtoMember(5)] public string NewTitle { get; set; } = "";
}

[ProtoContract]
public class ShareReceiver
{
    [ProtoMember(1)] public ShareTarget Target { get; set; }

    /// <summary>Player or group. Empty for everyone.</summary>
    [ProtoMember(2)] public string Name { get; set; } = "";
}

/// <summary>Server to client: the result, already in the language of the player.</summary>
[ProtoContract]
public class ShareReply
{
    [ProtoMember(1)] public bool Success { get; set; }
    [ProtoMember(2)] public string Text { get; set; } = "";
}
