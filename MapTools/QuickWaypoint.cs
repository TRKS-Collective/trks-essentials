using System.Globalization;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace TrksEssentials.MapTools;

/// <summary>
/// One key marks the place where the player stands, without any window. The name is "Waypoint 1", "Waypoint 2" and so on, the map can
/// change it later. It uses the command of the game, so it works on every server.
/// </summary>
public sealed class QuickWaypoint
{
    private const string HotkeyCode = "trksessentials-quickwaypoint";
    private const string Icon = "circle", Color = "#FDBB3A";

    // While a key is held down the game reports it again and again. The list of waypoints also needs a moment to come back from the server.
    private const long MinIntervalMs = 800;

    private readonly ICoreClientAPI api;
    private long lastPressMs = -MinIntervalMs;

    public QuickWaypoint(ICoreClientAPI api)
    {
        this.api = api;
    }

    public void Start()
    {
        api.Input.RegisterHotKey(HotkeyCode, Text("map-quick-hotkey"), GlKeys.Keypad3, HotkeyType.GUIOrOtherControls);
        api.Input.SetHotKeyHandler(HotkeyCode, OnHotkey);
    }

    private static string Text(string key, params object[] args) => Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{key}", args);

    private bool OnHotkey(KeyCombination keys)
    {
        // Not over a window, there the number may be meant for something else.
        if (!api.Input.MouseGrabbed) return false;

        long now = api.ElapsedMilliseconds;
        bool isRepeat = now - lastPressMs < MinIntervalMs;
        lastPressMs = now;
        if (isRepeat) return true;

        var place = api.World.Player.Entity.Pos;
        string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
        api.SendChatMessage($"/waypoint addati {Icon} ={Number(place.X)} ={Number(place.Y)} ={Number(place.Z)} false {Color} {NextName()}");
        return true;
    }

    private string NextName()
    {
        var names = (OwnColors.LayerOf(api)?.ownWaypoints ?? []).Select(waypoint => waypoint.Title).ToHashSet();
        int number = 1;
        while (names.Contains(Text("map-quick-name", number))) number++;
        return Text("map-quick-name", number);
    }
}
