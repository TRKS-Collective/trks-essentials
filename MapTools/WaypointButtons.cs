using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace TrksEssentials.MapTools;

public sealed record WaypointButton(string Label, Action Run);

/// <summary>Puts a row of buttons below the two windows in which the game adds and edits waypoints. The windows themselves stay as they are.</summary>
public sealed class WaypointButtons : IDisposable
{
    private const string HarmonyId = "trksessentials.waypointbuttons", RowKey = "trksessentials-waypointbuttons";
    private const double ButtonWidth = 170, ButtonHeight = 25, Gap = 5;

    // A Harmony patch has to be static. There is only one client at a time.
    private static WaypointButtons? current;

    private readonly ICoreClientAPI api;
    private readonly ILogger logger;
    private readonly Harmony harmony = new(HarmonyId);

    public WaypointButtons(ICoreClientAPI api, ILogger logger)
    {
        this.api = api;
        this.logger = logger;
    }

    /// <summary>Everyone who has a button for a new waypoint. Null means that there is none right now.</summary>
    public List<System.Func<GuiDialogAddWayPoint, WaypointButton?>> ForNew { get; } = [];

    /// <summary>The same for a waypoint that already exists.</summary>
    public List<System.Func<GuiDialogEditWayPoint, WaypointButton?>> ForExisting { get; } = [];

    /// <summary>Runs right after the player saved a new waypoint, with its title.</summary>
    public event Action<GuiDialogAddWayPoint, string>? NewSaved;

    public void Start()
    {
        current = this;
        try
        {
            // The game calls ComposeDialog whenever it draws one of the windows new.
            harmony.Patch(AccessTools.Method(typeof(GuiDialogAddWayPoint), "ComposeDialog"), postfix: new HarmonyMethod(typeof(WaypointButtons), nameof(AfterComposeNew)));
            harmony.Patch(AccessTools.Method(typeof(GuiDialogEditWayPoint), "ComposeDialog"), postfix: new HarmonyMethod(typeof(WaypointButtons), nameof(AfterComposeExisting)));
            harmony.Patch(AccessTools.Method(typeof(GuiDialogAddWayPoint), "OnSave"), prefix: new HarmonyMethod(typeof(WaypointButtons), nameof(BeforeSaveNew)), postfix: new HarmonyMethod(typeof(WaypointButtons), nameof(AfterSaveNew)));
        }
        catch (Exception e)
        {
            logger.Warning("The buttons cannot be added to the waypoint windows, this game version may not be supported: {0}", e.Message);
        }
    }

    public void Dispose()
    {
        harmony.UnpatchAll(HarmonyId);
        if (current == this) current = null;
    }

    /// <summary>Asks for the buttons again, for example because a label has changed.</summary>
    public void Refresh(GuiDialogAddWayPoint window) => Show(window, ForNew.Select(button => button(window)));

    private void Refresh(GuiDialogEditWayPoint window) => Show(window, ForExisting.Select(button => button(window)));

    private static void AfterComposeNew(GuiDialogAddWayPoint __instance) => current?.Refresh(__instance);

    private static void AfterComposeExisting(GuiDialogEditWayPoint __instance) => current?.Refresh(__instance);

    private static void BeforeSaveNew(GuiDialogAddWayPoint __instance, out string __state) => __state = __instance.SingleComposer.GetTextInput("nameInput")?.GetText() ?? "";

    private static void AfterSaveNew(GuiDialogAddWayPoint __instance, bool __result, string __state)
    {
        if (__result) current?.NewSaved?.Invoke(__instance, __state);
    }

    private void Show(GuiDialog window, IEnumerable<WaypointButton?> offered)
    {
        if (window.Composers.ContainsKey(RowKey))
        {
            window.Composers[RowKey].Dispose();
            window.Composers.Remove(RowKey);
        }
        var buttons = offered.OfType<WaypointButton>().ToList();
        if (buttons.Count == 0) return;

        double padding = GuiStyle.ElementToDialogPadding / 2;
        double width = buttons.Count * (ButtonWidth + Gap) - Gap + 2 * padding, height = ButtonHeight + 2 * padding;

        // The player can move the window and the game remembers where, so its place has to be asked for.
        var place = window.SingleComposer.Bounds;
        double scale = RuntimeEnv.GUIScale;
        double x = (place.absX + place.OuterWidth / 2) / scale - width / 2;
        double y = (place.absY + place.OuterHeight) / scale + Gap;
        if (y + height > api.Render.FrameHeight / scale) y = place.absY / scale - height - Gap;

        var row = api.Gui.CreateCompo(RowKey, ElementBounds.Fixed(x, y, width, height)).AddShadedDialogBG(ElementBounds.Fill, withTitleBar: false);
        for (int i = 0; i < buttons.Count; i++)
        {
            var button = buttons[i];
            row.AddSmallButton(Shorten(button.Label), () =>
            {
                button.Run();
                return true;
            }, ElementBounds.Fixed(padding + i * (ButtonWidth + Gap), padding, ButtonWidth, ButtonHeight));
        }
        window.Composers[RowKey] = row.Compose(focusFirstElement: false);
    }

    /// <summary>A button grows with its text and would cover the next one.</summary>
    private static string Shorten(string label)
    {
        const string dots = "...";
        var font = CairoFont.SmallButtonText();
        double space = GuiElement.scaled(ButtonWidth - 20);
        if (font.GetTextExtents(label).Width <= space) return label;
        while (label.Length > 1 && font.GetTextExtents(label + dots).Width > space) label = label[..^1];
        return label.TrimEnd() + dots;
    }
}
