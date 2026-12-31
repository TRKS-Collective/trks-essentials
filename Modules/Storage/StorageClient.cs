using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace TrksEssentials.Modules.Storage;

/// <summary>Client part: asks the server to move the items. The buttons are in InventoryBar.</summary>
public class StorageClient
{
    private readonly ICoreClientAPI api;
    private IClientNetworkChannel? channel;

    public StorageClient(ICoreClientAPI api)
    {
        this.api = api;
    }

    /// <summary>False if the module is switched off on the server.</summary>
    public bool IsAvailable => channel is { Connected: true };

    public void Start() => channel = api.Network.RegisterChannel(StorageNetwork.ChannelName).RegisterMessageType<StorageRequest>();

    public void Send(InventoryBase container, StorageAction action)
    {
        if (IsAvailable) channel!.SendPacket(new StorageRequest { InventoryId = container.InventoryID, Action = action });
    }
}
