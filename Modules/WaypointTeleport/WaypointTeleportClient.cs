using System;
using System.Linq;
using HarmonyLib;
using TrksEssentials.MapTools;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace TrksEssentials.Modules.WaypointTeleport;

/// <summary>Client part: a button in the window of a waypoint, and Shift + right click on a waypoint on the map.</summary>
public sealed class WaypointTeleportClient : IDisposable
{
    private const string HarmonyId = "trksessentials.waypointteleport";

    // A Harmony patch has to be static. There is only one client at a time.
    private static WaypointTeleportClient? current;

    private readonly ICoreClientAPI api;
    private readonly ILogger logger;
    private readonly WaypointButtons buttons;
    private readonly Harmony harmony = new(HarmonyId);
    private IClientNetworkChannel? channel;
    private string? privilege;

    public WaypointTeleportClient(ICoreClientAPI api, ILogger logger, WaypointButtons buttons)
    {
        this.api = api;
        this.logger = logger;
        this.buttons = buttons;
    }

    private bool IsAllowed => channel is { Connected: true } && privilege != null && api.World.Player.Privileges?.Contains(privilege) == true;

    private bool IsShiftPressed => api.Input.KeyboardKeyStateRaw[(int)GlKeys.ShiftLeft] || api.Input.KeyboardKeyStateRaw[(int)GlKeys.ShiftRight];

    public void Start()
    {
        channel = api.Network.RegisterChannel(WaypointTeleportNetwork.ChannelName);
        foreach (var type in WaypointTeleportNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<TeleportRights>(rights => privilege = rights.Privilege);

        buttons.ForExisting.Add(window => CanGoTo(window.Waypoint) ? new WaypointButton(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:wptp-button"), () => Go(window)) : null);

        current = this;
        try
        {
            // With a right click the game opens this window. In creative mode Shift + right click already teleports, then it does not get here.
            harmony.Patch(AccessTools.Method(typeof(GuiDialogEditWayPoint), nameof(GuiDialogEditWayPoint.TryOpen)), prefix: new HarmonyMethod(typeof(WaypointTeleportClient), nameof(BeforeOpen)));
        }
        catch (Exception e)
        {
            // The button still works.
            logger.Warning("Shift + right click on a waypoint cannot be used, this game version may not be supported: {0}", e.Message);
        }
    }

    public void Dispose()
    {
        harmony.UnpatchAll(HarmonyId);
        if (current == this) current = null;
    }

    private bool CanGoTo(Waypoint waypoint) => IsAllowed && waypoint.Guid != null && waypoint.OwningPlayerUid == api.World.Player.PlayerUID;

    private static bool BeforeOpen(GuiDialogEditWayPoint __instance, ref bool __result)
    {
        if (current is not { IsShiftPressed: true } client || !client.CanGoTo(__instance.Waypoint)) return true;
        client.Go(__instance);
        __result = false;
        return false;
    }

    private void Go(GuiDialogEditWayPoint window)
    {
        channel!.SendPacket(new TeleportRequest { WaypointId = window.Waypoint.Guid });
        if (window.IsOpened()) window.TryClose();

        // The player wants to see the place, not the map.
        if (api.ModLoader.GetModSystem<WorldMapManager>()?.worldMapDlg is { DialogType: EnumDialogType.Dialog } map && map.IsOpened()) map.TryClose();
    }
}
