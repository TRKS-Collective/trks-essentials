using System;
using ProtoBuf;

namespace TrksEssentials.Modules.Ping;

public static class PingNetwork
{
    public const string ChannelName = "trksessentials-ping";

    // Order matters, it has to be the same on both sides.
    public static readonly Type[] MessageTypes = [typeof(PingRequest), typeof(PingShown)];
}

/// <summary>Client to server: the player points at this place. The server checks if that is allowed.</summary>
[ProtoContract]
public class PingRequest
{
    [ProtoMember(1)] public double X { get; set; }
    [ProtoMember(2)] public double Y { get; set; }
    [ProtoMember(3)] public double Z { get; set; }
}

/// <summary>Server to client: show this ping.</summary>
[ProtoContract]
public class PingShown
{
    [ProtoMember(1)] public string Name { get; set; } = "";

    /// <summary>Such as "#ffc83d".</summary>
    [ProtoMember(2)] public string Color { get; set; } = "";
    [ProtoMember(3)] public double X { get; set; }
    [ProtoMember(4)] public double Y { get; set; }
    [ProtoMember(5)] public double Z { get; set; }
    [ProtoMember(6)] public int Seconds { get; set; }

    /// <summary>How far away it can be seen, in blocks.</summary>
    [ProtoMember(7)] public int Range { get; set; }
}
