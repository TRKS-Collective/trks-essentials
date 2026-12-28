using ProtoBuf;

namespace TrksEssentials.Modules.Sort;

public static class SortNetwork
{
    public const string ChannelName = "trksessentials-sort";
}

/// <summary>Client to server: sort this inventory. The server checks if the player may do that.</summary>
[ProtoContract]
public class SortRequest
{
    [ProtoMember(1)] public string InventoryId { get; set; } = "";
}
