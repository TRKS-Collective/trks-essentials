using ProtoBuf;

namespace TrksEssentials.Modules.Session;

public static class SessionNetwork
{
    public const string ChannelName = "trksessentials-session";
}

/// <summary>Server to client: the player typed /quit, /exit or /reconnect.</summary>
[ProtoContract]
public class LeaveServer
{
    [ProtoMember(1)] public bool Reconnect { get; set; }
}
