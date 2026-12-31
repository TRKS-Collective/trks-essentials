using ProtoBuf;

namespace TrksEssentials.Modules.Storage;

public static class StorageNetwork
{
    public const string ChannelName = "trksessentials-storage";
}

public enum StorageAction
{
    /// <summary>From the container into the bags.</summary>
    TakeAll,

    /// <summary>From the bags into the container.</summary>
    StoreAll,

    /// <summary>The same, but only items that the container already has.</summary>
    StoreSame
}

/// <summary>Client to server: move the items of this open container.</summary>
[ProtoContract]
public class StorageRequest
{
    [ProtoMember(1)] public string InventoryId { get; set; } = "";
    [ProtoMember(2)] public StorageAction Action { get; set; }
}
