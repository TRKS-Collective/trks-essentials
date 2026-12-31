using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace TrksEssentials.MapTools;

/// <summary>Adds the own colours of the player to the ones the game offers for waypoints, and the button to make a new one.</summary>
public sealed class OwnColors
{
    // The windows keep what is chosen to themselves.
    private static readonly AccessTools.FieldRef<GuiDialogAddWayPoint, int[]> NewColors = AccessTools.FieldRefAccess<GuiDialogAddWayPoint, int[]>("colors");
    private static readonly AccessTools.FieldRef<GuiDialogAddWayPoint, string[]> NewIcons = AccessTools.FieldRefAccess<GuiDialogAddWayPoint, string[]>("icons");
    private static readonly AccessTools.FieldRef<GuiDialogAddWayPoint, string?> NewColor = AccessTools.FieldRefAccess<GuiDialogAddWayPoint, string?>("selectedColor");
    private static readonly AccessTools.FieldRef<GuiDialogAddWayPoint, string?> NewIcon = AccessTools.FieldRefAccess<GuiDialogAddWayPoint, string?>("selectedIcon");
    private static readonly AccessTools.FieldRef<GuiDialogAddWayPoint, bool> IgnoreName = AccessTools.FieldRefAccess<GuiDialogAddWayPoint, bool>("ignoreNextAutosuggestDisable");
    private static readonly AccessTools.FieldRef<GuiDialogAddWayPoint, int> SuggestedLength = AccessTools.FieldRefAccess<GuiDialogAddWayPoint, int>("lastSuggestedNameLength");
    private static readonly AccessTools.FieldRef<GuiDialogEditWayPoint, int[]> EditColors = AccessTools.FieldRefAccess<GuiDialogEditWayPoint, int[]>("colors");
    private static readonly System.Reflection.MethodInfo ComposeNew = AccessTools.Method(typeof(GuiDialogAddWayPoint), "ComposeDialog");
    private static readonly System.Reflection.MethodInfo ComposeEdit = AccessTools.Method(typeof(GuiDialogEditWayPoint), "ComposeDialog");
    private static readonly System.Reflection.MethodInfo ShowSavedNames = AccessTools.Method(typeof(GuiDialogAddWayPoint), "SetToolTipText");

    private readonly ICoreClientAPI api;
    private readonly MapPreferences preferences;
    private readonly WaypointButtons buttons;
    private readonly List<int> added = [];

    public OwnColors(ICoreClientAPI api, MapPreferences preferences, WaypointButtons buttons)
    {
        this.api = api;
        this.preferences = preferences;
        this.buttons = buttons;
    }

    public void Start()
    {
        buttons.ForNew.Add(window => new WaypointButton(Text("color-button"), () => Ask(NewColor(window), color => Use(window, color))));
        buttons.ForExisting.Add(window => new WaypointButton(Text("color-button"), () => Ask(ColorUtil.Int2Hex(window.Waypoint.Color), color => Use(window, color))));

        // The map makes its layers at the same event, so this has to wait until they are there.
        api.Event.LevelFinalize += () => api.Event.EnqueueMainThreadTask(AddToMap, "trksessentials-colors");
    }

    /// <summary>The layer with the waypoints, or null if this world has no map.</summary>
    public static WaypointMapLayer? LayerOf(ICoreClientAPI api) => api.ModLoader.GetModSystem<WorldMapManager>()?.MapLayers.OfType<WaypointMapLayer>().FirstOrDefault();

    private static string Text(string key) => Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{key}");

    private void Ask(string? start, Action<string> use)
        => new ColorDialog(api, preferences.Colors, start ?? "", use, Remove).TryOpen();

    /// <summary>The waypoint windows offer the colours that are in this list.</summary>
    private void AddToMap()
    {
        if (LayerOf(api)?.WaypointColors is not { } offered) return;
        foreach (int color in added) offered.Remove(color);
        added.Clear();
        added.AddRange(preferences.Colors.Select(ColorUtil.Hex2Int).Where(color => !offered.Contains(color)));
        offered.AddRange(added);
    }

    /// <summary>Saves the colour, unless the game or the player already has it.</summary>
    private void Save(string color)
    {
        if (preferences.Colors.Contains(color) || LayerOf(api)?.WaypointColors.Contains(ColorUtil.Hex2Int(color)) == true) return;
        if (preferences.Colors.Count >= MapPreferences.MaxColors) preferences.Colors.RemoveAt(0);
        preferences.Colors.Add(color);
        preferences.Save(api);
        AddToMap();
    }

    /// <summary>Waypoints that have this colour keep it.</summary>
    private void Remove(string color)
    {
        if (!preferences.Colors.Remove(color)) return;
        preferences.Save(api);
        AddToMap();
    }

    /// <summary>Draws the window for a new waypoint again, with the colour chosen and everything else as it was.</summary>
    private void Use(GuiDialogAddWayPoint window, string color)
    {
        Save(color);
        if (!window.IsOpened() || LayerOf(api) is not { } layer) return;

        string name = window.SingleComposer.GetTextInput("nameInput").GetText();
        bool isPinned = window.SingleComposer.GetSwitch("pinnedSwitch").On;
        string? icon = NewIcon(window);
        int suggestedLength = SuggestedLength(window);

        int[] colors = layer.WaypointColors.ToArray();
        NewColors(window) = colors;
        ComposeNew.Invoke(window, null);

        NewColor(window) = color;
        NewIcon(window) = icon;
        window.SingleComposer.ColorListPickerSetValue("colorPicker", Math.Max(0, Array.IndexOf(colors, ColorUtil.Hex2Int(color))));
        window.SingleComposer.IconListPickerSetValue("iconPicker", Math.Max(0, Array.IndexOf(NewIcons(window), icon)));
        window.SingleComposer.GetSwitch("pinnedSwitch").SetValue(isPinned);

        // The window clears a suggested name as soon as somebody types. This is not typing.
        SuggestedLength(window) = 0;
        IgnoreName(window) = true;
        window.SingleComposer.GetTextInput("nameInput").SetValue(name);
        IgnoreName(window) = false;
        SuggestedLength(window) = suggestedLength;
        ShowSavedNames.Invoke(window, null);
    }

    private void Use(GuiDialogEditWayPoint window, string color)
    {
        Save(color);
        if (!window.IsOpened() || LayerOf(api) is not { } layer) return;

        string name = window.SingleComposer.GetTextInput("nameInput").GetText();
        bool isPinned = window.SingleComposer.GetSwitch("pinnedSwitch").On;

        // This is also where the game itself puts a colour that somebody clicks.
        window.Waypoint.Color = ColorUtil.Hex2Int(color);
        EditColors(window) = layer.WaypointColors.ToArray();
        ComposeEdit.Invoke(window, null);
        window.SingleComposer.GetTextInput("nameInput").SetValue(name);
        window.SingleComposer.GetSwitch("pinnedSwitch").SetValue(isPinned);
    }
}
