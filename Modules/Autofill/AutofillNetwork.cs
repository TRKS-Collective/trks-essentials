using System;
using ProtoBuf;

namespace TrksEssentials.Modules.Autofill;

public static class AutofillNetwork
{
    public const string ChannelName = "trksessentials-autofill";

    // Order matters, it has to be the same on both sides.
    public static readonly Type[] MessageTypes = [typeof(AutofillRequest), typeof(AutofillState)];
}

/// <summary>Client to server: asks if autofill is on, and can switch it first. The answer is an AutofillState.</summary>
[ProtoContract]
public class AutofillRequest
{
    [ProtoMember(1)] public bool Switch { get; set; }
}

/// <summary>Server to client: whether autofill is on for this player.</summary>
[ProtoContract]
public class AutofillState
{
    [ProtoMember(1)] public bool IsOn { get; set; }
}
