using System;
using ProtoBuf;

namespace TrksEssentials.Modules.Trash;

public static class TrashNetwork
{
    public const string ChannelName = "trksessentials-trash";

    // Order matters, it has to be the same on both sides.
    public static readonly Type[] MessageTypes = [typeof(TrashOpen), typeof(TrashEmpty), typeof(TrashState)];
}

/// <summary>Client to server: the player wants to open the trash can.</summary>
[ProtoContract]
public class TrashOpen
{
}

/// <summary>Client to server: the player closed the trash can, so its items can go. If it closes in any other way, the player gets them back.</summary>
[ProtoContract]
public class TrashEmpty
{
    /// <summary>The player agreed to lose the contents of bags too. Otherwise bags with something in them come back.</summary>
    [ProtoMember(1)] public bool FullBagsToo { get; set; }
}

/// <summary>Server to client: open or close the window.</summary>
[ProtoContract]
public class TrashState
{
    [ProtoMember(1)] public bool IsOpen { get; set; }
}
