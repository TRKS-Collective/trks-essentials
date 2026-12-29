using System;
using System.Collections.Generic;
using ProtoBuf;

namespace TrksEssentials.Modules.WaypointShare;

public static class ShareNetwork
{
    public const string ChannelName = "trksessentials-waypoints";

    // Order matters, it has to be the same on both sides.
    public static readonly Type[] MessageTypes = [typeof(ShareWindowRequest), typeof(ShareWindow), typeof(ShareRequest), typeof(ShareReply)];
}

public enum ShareTarget
{
    Player = 1,
    Group = 2,
    Everyone = 3
}

/// <summary>Client to server: the player clicked "Share" on the map.</summary>
[ProtoContract]
public class ShareWindowRequest
{
    [ProtoMember(1)] public string WaypointId { get; set; } = "";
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
}

/// <summary>Client to server: share. The server checks everything again.</summary>
[ProtoContract]
public class ShareRequest
{
    /// <summary>Empty for all waypoints.</summary>
    [ProtoMember(1)] public string WaypointId { get; set; } = "";
    [ProtoMember(4)] public List<ShareReceiver> Receivers { get; set; } = new();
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
