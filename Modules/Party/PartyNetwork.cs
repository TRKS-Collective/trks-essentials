using System;
using System.Collections.Generic;
using ProtoBuf;
using Vintagestory.API.Common;

namespace TrksEssentials.Modules.Party;

public static class PartyNetwork
{
    public const string ChannelName = "trksessentials-party";

    // Order matters, it has to be the same on both sides.
    public static readonly Type[] MessageTypes = [typeof(PartyRequest), typeof(PartyState), typeof(PartyReply)];
}

public enum PartyAction
{
    /// <summary>The window opened. The server keeps sending the state until it closes.</summary>
    Open = 1,
    Close = 2,
    /// <summary>Show another group. The server remembers it as the party of the player.</summary>
    Select = 3,
    Create = 4,
    Rename = 5,
    Disband = 6,
    Leave = 7,
    Invite = 8,
    Kick = 9,
    Promote = 10,
    Demote = 11,
    AcceptInvite = 12,
    DeclineInvite = 13
}

/// <summary>Client to server: the player did something in the window. The server checks everything again.</summary>
[ProtoContract]
public class PartyRequest
{
    [ProtoMember(1)] public PartyAction Action { get; set; }
    [ProtoMember(2)] public int GroupId { get; set; }

    /// <summary>A player, or the new name of a group.</summary>
    [ProtoMember(3)] public string Name { get; set; } = "";
}

[ProtoContract]
public class PartyGroup
{
    [ProtoMember(1)] public int Id { get; set; }
    [ProtoMember(2)] public string Name { get; set; } = "";
    [ProtoMember(3)] public EnumPlayerGroupMemberShip OwnRank { get; set; }
}

[ProtoContract]
public class PartyMember
{
    [ProtoMember(1)] public string Name { get; set; } = "";
    [ProtoMember(2)] public EnumPlayerGroupMemberShip Rank { get; set; }
    [ProtoMember(3)] public bool Online { get; set; }
}

/// <summary>Server to client: everything the window shows.</summary>
[ProtoContract]
public class PartyState
{
    /// <summary>All groups of the player.</summary>
    [ProtoMember(1)] public List<PartyGroup> Groups { get; set; } = new();

    /// <summary>The group that is shown, or 0 if the player has none.</summary>
    [ProtoMember(2)] public int SelectedId { get; set; }
    [ProtoMember(3)] public List<PartyMember> Members { get; set; } = new();

    /// <summary>Players that can be invited. The game only allows that while they are online.</summary>
    [ProtoMember(4)] public List<string> Invitable { get; set; } = new();

    /// <summary>Groups the player is invited to. Only id and name are set.</summary>
    [ProtoMember(5)] public List<PartyGroup> Invites { get; set; } = new();
}

/// <summary>Server to client: the result of an action, already in the language of the player.</summary>
[ProtoContract]
public class PartyReply
{
    [ProtoMember(1)] public bool Success { get; set; }
    [ProtoMember(2)] public string Text { get; set; } = "";
}
