using System;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;

namespace TrksEssentials.Zoom;

/// <summary>Brings things closer as long as a key is held. The mouse gets slower with it, and the wheel changes how strong it is. Works on every server.</summary>
public sealed class ZoomClient : IRenderer
{
    private const string HotkeyCode = "trksessentials-zoom", HarmonyId = "trksessentials.zoom";
    private const float Weakest = 2, Strongest = 10, WheelStep = 1.25f;

    // Seconds until the zoom is fully there.
    private const float FadeSeconds = 0.18f;

    // A Harmony patch has to be static. There is only one client at a time.
    private static ZoomClient? current;

    private readonly ICoreClientAPI api;
    private readonly ILogger logger;
    private readonly Harmony harmony = new(HarmonyId);
    private float strength = 4, shownStrength = 4;

    // 0 is the normal view, 1 the full zoom.
    private float progress;
    private float normalFov;

    public ZoomClient(ICoreClientAPI api, ILogger logger)
    {
        this.api = api;
        this.logger = logger;
    }

    // The camera of the game works at 0.03 and has to find the new value.
    public double RenderOrder => 0.02;
    public int RenderRange => 0;

    /// <summary>How many times closer everything is right now. 1 is the normal view.</summary>
    private float Factor => 1 + (shownStrength - 1) * progress * progress * (3 - 2 * progress);

    // Without a free look around there is a window open or somebody types.
    private bool IsHeld => api.Input.MouseGrabbed && api.Input.IsHotKeyPressed(HotkeyCode);

    public void Start()
    {
        current = this;
        api.Input.RegisterHotKey(HotkeyCode, Lang.Get($"{TrksEssentialsModSystem.LangDomain}:zoom-hotkey"), GlKeys.KeypadAdd, HotkeyType.GUIOrOtherControls);
        api.Input.SetHotKeyHandler(HotkeyCode, _ => api.Input.MouseGrabbed);
        api.Event.RegisterRenderer(this, EnumRenderStage.Before, HotkeyCode);
        api.Event.MouseWheelMove += OnWheel;
        try
        {
            harmony.Patch(AccessTools.Method(typeof(ClientMain), nameof(ClientMain.OnMouseMove)),
                prefix: new HarmonyMethod(typeof(ZoomClient), nameof(BeforeMouseMove)), postfix: new HarmonyMethod(typeof(ZoomClient), nameof(AfterMouseMove)));
        }
        catch (Exception e)
        {
            logger.Warning("The mouse keeps its speed while zooming, this game version may not be supported: {0}", e.Message);
        }
    }

    public void Dispose()
    {
        harmony.UnpatchAll(HarmonyId);
        api.Event.MouseWheelMove -= OnWheel;
        api.Event.UnregisterRenderer(this, EnumRenderStage.Before);
        if (progress > 0) api.Render.MainCamera.Fov = normalFov;
        progress = 0;
        if (current == this) current = null;
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        bool isHeld = IsHeld;
        if (!isHeld && progress == 0) return;

        var camera = api.Render.MainCamera;
        if (progress == 0)
        {
            normalFov = camera.Fov;
            shownStrength = strength;
        }
        progress = Math.Clamp(progress + (isHeld ? deltaTime : -deltaTime) / FadeSeconds, 0, 1);
        shownStrength += (strength - shownStrength) * Math.Min(1, deltaTime / FadeSeconds * 2);

        // The zoom is about sizes on the screen, and those follow the tangent of the angle.
        camera.Fov = progress == 0 ? normalFov : 2 * MathF.Atan(MathF.Tan(normalFov / 2) / Factor);
    }

    private void OnWheel(MouseWheelEventArgs args)
    {
        if (!IsHeld) return;
        strength = Math.Clamp(args.DeltaY > 0 ? strength * WheelStep : strength / WheelStep, Weakest, Strongest);
        args.SetHandled(); // Otherwise the hotbar would move too.
    }

    private static void BeforeMouseMove(ClientMain __instance, out (double X, double Y) __state) => __state = (__instance.MouseDeltaX, __instance.MouseDeltaY);

    /// <summary>Only slows down what this movement added, so the setting of the player stays untouched.</summary>
    private static void AfterMouseMove(ClientMain __instance, (double X, double Y) __state)
    {
        if (current is not { progress: > 0 } zoom) return;
        __instance.MouseDeltaX = __state.X + (__instance.MouseDeltaX - __state.X) / zoom.Factor;
        __instance.MouseDeltaY = __state.Y + (__instance.MouseDeltaY - __state.Y) / zoom.Factor;
    }
}
