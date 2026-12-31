using Vintagestory.API.Client;

namespace TrksEssentials.Modules.Autofill;

/// <summary>Client part: knows if autofill is on and can switch it. The button is in InventoryBar.</summary>
public class AutofillClient
{
    private readonly ICoreClientAPI api;
    private IClientNetworkChannel? channel;

    public AutofillClient(ICoreClientAPI api)
    {
        this.api = api;
    }

    /// <summary>False if the module is switched off on the server.</summary>
    public bool IsAvailable => channel is { Connected: true };

    public bool IsOn { get; private set; }

    public void Start()
    {
        channel = api.Network.RegisterChannel(AutofillNetwork.ChannelName);
        foreach (var type in AutofillNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<AutofillState>(state => IsOn = state.IsOn);
        api.Event.LevelFinalize += () => Send(change: false);
    }

    public void Switch() => Send(change: true);

    private void Send(bool change)
    {
        if (IsAvailable) channel!.SendPacket(new AutofillRequest { Switch = change });
    }
}
