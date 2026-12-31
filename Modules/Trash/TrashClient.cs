using System;
using Vintagestory.API.Client;

namespace TrksEssentials.Modules.Trash;

/// <summary>Client part: the window of the trash can. The button is in InventoryBar.</summary>
public sealed class TrashClient : IDisposable
{
    private readonly ICoreClientAPI api;
    private IClientNetworkChannel? channel;
    private TrashDialog? window;

    public TrashClient(ICoreClientAPI api)
    {
        this.api = api;
    }

    /// <summary>False if the module is switched off on the server.</summary>
    public bool IsAvailable => channel is { Connected: true };

    public void Start()
    {
        channel = api.Network.RegisterChannel(TrashNetwork.ChannelName);
        foreach (var type in TrashNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<TrashState>(OnState);
    }

    public void Dispose() => window?.Dispose();

    /// <summary>The window opens when the server answers.</summary>
    public void Toggle()
    {
        if (window?.IsOpened() == true) window.TryClose();
        else if (IsAvailable) channel!.SendPacket(new TrashOpen());
    }

    private void OnState(TrashState state)
    {
        window?.CloseWithoutEmptying();
        window?.Dispose();
        window = null;
        if (!state.IsOpen) return;

        window = new TrashDialog(api, fullBagsToo => channel!.SendPacket(new TrashEmpty { FullBagsToo = fullBagsToo }));
        window.TryOpen();
    }
}
