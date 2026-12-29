using System;
using System.Collections.Generic;
using ProtoBuf;

namespace TrksEssentials.Shared.ChatCompletion;

public static class CompletionNetwork
{
    public const string ChannelName = "trksessentials-completion";

    // Order matters, it has to be the same on both sides.
    public static readonly Type[] MessageTypes = [typeof(CompletionRequest), typeof(CompletionReply)];
}

/// <summary>Client to server: this is in the chat input now. Only sent for texts that start with a slash.</summary>
[ProtoContract]
public class CompletionRequest
{
    [ProtoMember(1)] public string Text { get; set; } = "";
}

/// <summary>Server to client: what the last word could become.</summary>
[ProtoContract]
public class CompletionReply
{
    /// <summary>The text this answers. The player may have typed more since then.</summary>
    [ProtoMember(1)] public string Text { get; set; } = "";

    /// <summary>Where the last word begins.</summary>
    [ProtoMember(2)] public int Start { get; set; }
    [ProtoMember(3)] public List<string> Values { get; set; } = new();
    [ProtoMember(4)] public List<string> Hints { get; set; } = new();
}
