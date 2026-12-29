using System;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace TrksEssentials.Modules.WaypointShare;

/// <summary>Client part: the window to share waypoints and the button for it on the map.</summary>
public class ShareClient : IDisposable
{
    private const string HarmonyId = "trksessentials.waypointshare";
    private const string ButtonComposer = "trksessentials-share";
    private const double Gap = 5;

    // A Harmony patch has to be static. There is only one client at a time.
    private static ShareClient? current;

    private readonly ICoreClientAPI api;
    private readonly ILogger logger;
    private readonly Harmony harmony = new(HarmonyId);
    private IClientNetworkChannel? channel;
    private ShareDialog? dialog;

    public ShareClient(ICoreClientAPI api, ILogger logger)
    {
        this.api = api;
        this.logger = logger;
    }

    public static string Text(string key, params object[] args) => Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{key}", args);

    public void Start()
    {
        channel = api.Network.RegisterChannel(ShareNetwork.ChannelName);
        foreach (var type in ShareNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<ShareWindow>(OnWindow);
        channel.SetMessageHandler<ShareReply>(reply => dialog?.ShowReply(reply));

        current = this;
        try
        {
            harmony.Patch(AccessTools.Method(typeof(GuiDialogEditWayPoint), "ComposeDialog"), postfix: new HarmonyMethod(typeof(ShareClient), nameof(AfterCompose)));
        }
        catch (Exception e)
        {
            // /wp-share still works.
            logger.Warning("The share button cannot be added to the map, this game version may not be supported: {0}", e.Message);
        }
    }

    public void Dispose()
    {
        harmony.UnpatchAll(HarmonyId);
        dialog?.Dispose();
        if (current == this) current = null;
    }

    private void OnWindow(ShareWindow window)
    {
        dialog ??= new ShareDialog(api, request => channel!.SendPacket(request));
        dialog.Show(window);
    }

    private static void AfterCompose(GuiDialogEditWayPoint __instance) => current?.AddButton(__instance);

    /// <summary>Puts a small box with the button right below the window in which the game edits a waypoint.</summary>
    private void AddButton(GuiDialogEditWayPoint editor)
    {
        var waypoint = editor.Waypoint;
        if (channel is not { Connected: true } || waypoint.Guid == null || waypoint.OwningPlayerUid != api.World.Player.PlayerUID) return;

        if (editor.Composers.ContainsKey(ButtonComposer)) editor.Composers[ButtonComposer].Dispose();

        var button = ElementBounds.Fixed(0, 0, 200, 25);
        var background = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding / 2);
        background.BothSizing = ElementSizing.FitToChildren;
        background.WithChildren(button);

        // The player can move the editor and the game remembers where, so its place has to be asked for.
        var place = editor.SingleComposer.Bounds;
        double scale = RuntimeEnv.GUIScale;
        double width = button.fixedWidth + GuiStyle.ElementToDialogPadding;
        double height = button.fixedHeight + GuiStyle.ElementToDialogPadding;
        double x = (place.absX + place.OuterWidth / 2) / scale - width / 2;
        double y = (place.absY + place.OuterHeight) / scale + Gap;
        if (y + height > api.Render.FrameHeight / scale) y = place.absY / scale - height - Gap;
        var box = ElementBounds.Fixed(x, y, width, height);

        editor.Composers[ButtonComposer] = api.Gui.CreateCompo(ButtonComposer, box)
            .AddShadedDialogBG(background, withTitleBar: false)
            .BeginChildElements(background)
            .AddSmallButton(Text("share-button"), () =>
            {
                editor.TryClose();
                channel.SendPacket(new ShareWindowRequest { WaypointId = waypoint.Guid });
                return true;
            }, button)
            .EndChildElements()
            .Compose();
    }
}
