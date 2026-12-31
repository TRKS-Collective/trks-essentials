using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace TrksEssentials.MapTools;

/// <summary>A slider next to the big map for the size of the waypoint icons. The area that reacts to the mouse grows with them.</summary>
public sealed class IconSize : IDisposable
{
    // The game shows a box with this name together with the tab "waypoints" of the map, and only on the big map.
    private const string BoxKey = "worldmap-layer-waypoints";
    private const string HarmonyId = "trksessentials.iconsize";
    private const double Width = 180, Height = 56, Padding = 12, Gap = 10;
    private const float GameHitRadius = 8;
    private const int SaveAfterMs = 700;

    // A Harmony patch has to be static. There is only one client at a time.
    private static IconSize? current;
    private static float hitRadius = GameHitRadius;

    private readonly ICoreClientAPI api;
    private readonly ILogger logger;
    private readonly MapPreferences preferences;
    private readonly Harmony harmony = new(HarmonyId);
    private readonly float gameScale = WaypointMapComponent.IconScale;
    private long saving;

    public IconSize(ICoreClientAPI api, ILogger logger, MapPreferences preferences)
    {
        this.api = api;
        this.logger = logger;
        this.preferences = preferences;
    }

    public void Start()
    {
        current = this;
        Apply();
        try
        {
            harmony.Patch(AccessTools.Method(typeof(MapLayer), nameof(MapLayer.ComposeDialogExtras)), postfix: new HarmonyMethod(typeof(IconSize), nameof(AfterExtras)));
            var grow = new HarmonyMethod(typeof(IconSize), nameof(ReplaceHitRadius));
            harmony.Patch(AccessTools.Method(typeof(WaypointMapComponent), nameof(WaypointMapComponent.OnMouseMove)), transpiler: grow);
            harmony.Patch(AccessTools.Method(typeof(WaypointMapComponent), nameof(WaypointMapComponent.OnMouseUpOnElement)), transpiler: grow);
        }
        catch (Exception e)
        {
            logger.Warning("The size of the waypoint icons cannot be changed on the map, this game version may not be supported: {0}", e.Message);
        }
    }

    public void Dispose()
    {
        harmony.UnpatchAll(HarmonyId);
        if (saving != 0) Save();
        WaypointMapComponent.IconScale = gameScale;
        hitRadius = GameHitRadius;
        if (current == this) current = null;
    }

    private void Apply()
    {
        float factor = preferences.IconPercent / 100f;
        WaypointMapComponent.IconScale = gameScale * factor;

        // Small icons keep the area of the game, otherwise nobody could hit them.
        hitRadius = GameHitRadius * Math.Max(1, factor);
    }

    private static float HitRadius() => hitRadius;

    /// <summary>The game has the size of the area as a fixed number in its code.</summary>
    private static IEnumerable<CodeInstruction> ReplaceHitRadius(IEnumerable<CodeInstruction> code, MethodBase original)
    {
        var lines = code.ToList();
        var numbers = lines.Where(line => line.opcode == OpCodes.Ldc_R4 && line.operand is GameHitRadius).ToList();
        if (numbers.Count == 0) current?.logger.Warning("The area around waypoint icons keeps its size, {0} looks different in this game version.", original.Name);
        foreach (var number in numbers)
        {
            number.opcode = OpCodes.Call;
            number.operand = AccessTools.Method(typeof(IconSize), nameof(HitRadius));
        }
        return lines;
    }

    private static void AfterExtras(MapLayer __instance, GuiDialogWorldMap __0, GuiComposer __1)
    {
        if (__instance is WaypointMapLayer) current?.AddBox(__0, __1);
    }

    private void AddBox(GuiDialogWorldMap map, GuiComposer window)
    {
        double scale = RuntimeEnv.GUIScale;
        var place = window.Bounds;

        // To the right of the map, at the bottom, because the game's own box for ores is at the top. On small screens inside the map.
        double x = (place.renderX + place.OuterWidth) / scale + Gap;
        if (x + Width + 2 * Padding > api.Render.FrameWidth / scale) x = (place.renderX + place.OuterWidth) / scale - Width - 2 * Padding - Gap;
        double y = (place.renderY + place.OuterHeight) / scale - Height - 2 * Padding - Gap;

        if (map.Composers.ContainsKey(BoxKey)) map.Composers[BoxKey].Dispose();
        var box = api.Gui.CreateCompo(BoxKey, ElementBounds.Fixed(x, y, Width + 2 * Padding, Height + 2 * Padding))
            .AddShadedDialogBG(ElementBounds.Fill, withTitleBar: false)
            .AddStaticText(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:map-iconsize"), CairoFont.WhiteSmallText(), ElementBounds.Fixed(Padding, Padding, Width, 24))
            .AddSlider(OnSlider, ElementBounds.Fixed(Padding, Padding + 32, Width, 20), "size")
            .Compose(focusFirstElement: false);
        box.GetSlider("size").SetValues(preferences.IconPercent, MapPreferences.MinIconPercent, MapPreferences.MaxIconPercent, 10, "%");
        map.Composers[BoxKey] = box;
    }

    private bool OnSlider(int percent)
    {
        preferences.IconPercent = percent;
        Apply();

        // Not at every step while the player drags it.
        if (saving != 0) api.Event.UnregisterCallback(saving);
        saving = api.Event.RegisterCallback(_ => Save(), SaveAfterMs);
        return true;
    }

    private void Save()
    {
        saving = 0;
        preferences.Save(api);
    }
}
