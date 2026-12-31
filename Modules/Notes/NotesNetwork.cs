using System;
using System.Collections.Generic;
using ProtoBuf;
using TrksEssentials.Modules.WaypointShare;

namespace TrksEssentials.Modules.Notes;

public static class NotesNetwork
{
    public const string ChannelName = "trksessentials-notes";

    // Order matters, it has to be the same on both sides.
    public static readonly Type[] MessageTypes = [typeof(NotesOpen), typeof(NoteReceiversRequest), typeof(NoteReceivers), typeof(NoteSend), typeof(NoteReply), typeof(NoteReceived)];
}

/// <summary>Server to client: the player typed /notes.</summary>
[ProtoContract]
public class NotesOpen
{
}

/// <summary>Client to server: who can I send a note to?</summary>
[ProtoContract]
public class NoteReceiversRequest
{
}

/// <summary>Server to client: players who are online and have the mod too, and the own groups.</summary>
[ProtoContract]
public class NoteReceivers
{
    [ProtoMember(1)] public List<string> Players { get; set; } = new();
    [ProtoMember(2)] public List<string> Groups { get; set; } = new();
}

/// <summary>Client to server: send this note. The server checks everything again.</summary>
[ProtoContract]
public class NoteSend
{
    [ProtoMember(1)] public string Title { get; set; } = "";
    [ProtoMember(2)] public string Text { get; set; } = "";
    [ProtoMember(3)] public List<ShareReceiver> Receivers { get; set; } = new();
}

/// <summary>Server to client: the result, already in the language of the player.</summary>
[ProtoContract]
public class NoteReply
{
    [ProtoMember(1)] public bool Success { get; set; }
    [ProtoMember(2)] public string Text { get; set; } = "";
}

/// <summary>Server to client: a note from somebody else.</summary>
[ProtoContract]
public class NoteReceived
{
    [ProtoMember(1)] public string From { get; set; } = "";
    [ProtoMember(2)] public string Title { get; set; } = "";
    [ProtoMember(3)] public string Text { get; set; } = "";

    /// <summary>From the test mode, so it is shown but not saved.</summary>
    [ProtoMember(4)] public bool IsSample { get; set; }
}
