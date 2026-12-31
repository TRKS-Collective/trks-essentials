using System;
using System.Collections.Generic;
using TrksEssentials.MapTools;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace TrksEssentials.Modules.WaypointShare;

/// <summary>Client part: the window to share waypoints and the buttons for it on the map.</summary>
public class ShareClient : IDisposable
{
    private readonly ICoreClientAPI api;
    private readonly WaypointButtons buttons;
    private IClientNetworkChannel? channel;
    private ShareDialog? dialog;

    // The window of a waypoint that is just being created, and who gets it when it is saved.
    private GuiDialogAddWayPoint? newWindow;
    private List<ShareReceiver> newReceivers = [];
    private string newLabel = "";

    public ShareClient(ICoreClientAPI api, WaypointButtons buttons)
    {
        this.api = api;
        this.buttons = buttons;
    }

    public static string Text(string key, params object[] args) => Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{key}", args);

    public void Start()
    {
        channel = api.Network.RegisterChannel(ShareNetwork.ChannelName);
        foreach (var type in ShareNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<ShareWindow>(OnWindow);
        channel.SetMessageHandler<ShareReply>(reply => dialog?.ShowReply(reply));
        api.Event.LevelFinalize += () =>
        {
            if (channel.Connected) channel.SendPacket(new OwnWaypointsRequest());
        };

        buttons.ForExisting.Add(ButtonFor);
        buttons.ForNew.Add(ButtonFor);
        buttons.NewSaved += OnNewSaved;
    }

    public void Dispose() => dialog?.Dispose();

    private void OnWindow(ShareWindow window)
    {
        dialog ??= new ShareDialog(api);
        if (window.ForNew) dialog.Ask(window, new ReceiverQuestion(Text("share-title"), Text("share-new-take"), Text("share-new-nobody"), IsInFront: true, WithEveryone: true, OnChosen));
        else dialog.Show(window, request => channel!.SendPacket(request));
    }

    /// <summary>A waypoint that exists: the button opens the window to share it.</summary>
    private WaypointButton? ButtonFor(GuiDialogEditWayPoint window)
    {
        var waypoint = window.Waypoint;
        if (channel is not { Connected: true } || waypoint.Guid == null || waypoint.OwningPlayerUid != api.World.Player.PlayerUID) return null;
        return new(Text("share-button"), () =>
        {
            window.TryClose();
            channel.SendPacket(new ShareWindowRequest { WaypointId = waypoint.Guid });
        });
    }

    /// <summary>A new waypoint: the button asks for the receivers, and saving the waypoint shares it with them.</summary>
    private WaypointButton? ButtonFor(GuiDialogAddWayPoint window)
    {
        if (channel is not { Connected: true }) return null;
        if (window != newWindow)
        {
            newWindow = window;
            newReceivers = [];
            newLabel = "";
        }
        return new(newLabel == "" ? Text("share-button") : Text("share-new-button", newLabel), () => channel.SendPacket(new ShareWindowRequest { ForNew = true }));
    }

    private void OnChosen(List<ShareReceiver> receivers, string label)
    {
        if (newWindow?.IsOpened() != true) return;
        newReceivers = receivers;
        newLabel = label;
        buttons.Refresh(newWindow);
    }

    private void OnNewSaved(GuiDialogAddWayPoint window, string title)
    {
        if (window != newWindow || newReceivers.Count == 0) return;
        channel!.SendPacket(new ShareRequest { NewTitle = title, Receivers = newReceivers });
        newReceivers = [];
        newLabel = "";
    }
}
