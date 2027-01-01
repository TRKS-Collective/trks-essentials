using System;
using System.Collections.Generic;
using TrksCore.Internal;
using TrksCore.Internal.Window;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace TrksEssentials.Modules.Ping;

/// <summary>Client part: the key that pings what the player looks at, and the marks in the world.</summary>
public sealed class PingClient : IRenderer
{
    private const string HotkeyCode = "trksessentials-ping";

    // Longer than any useful range, so the server can say that something is too far away.
    private const float LookDistance = 520;

    // While a key is held down the game reports it again and again.
    private const long RepeatMs = 700;

    private readonly ICoreClientAPI api;
    private readonly List<(PingMark Mark, Vec3d Place, int Range)> pings = new();
    private IClientNetworkChannel? channel;
    private long lastPressMs;
    private bool released = true;

    public PingClient(ICoreClientAPI api)
    {
        this.api = api;
    }

    public double RenderOrder => 1;
    public int RenderRange => 0;

    public void Start()
    {
        channel = api.Network.RegisterChannel(PingNetwork.ChannelName);
        foreach (var type in PingNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<PingShown>(OnPing);

        api.Input.RegisterHotKey(HotkeyCode, Text("ping-hotkey"), GlKeys.V, HotkeyType.GUIOrOtherControls);
        api.Input.SetHotKeyHandler(HotkeyCode, OnHotkey);
        // Not hidden where the server has no ping, because it also counts for the pings of TRKS Guilds.
        TrksWindow.AddSwitch(api, TrksEssentialsModSystem.LangDomain, () => Text("ping-sound"), () => PingMark.HasSound(api), isOn => PingMark.SetSound(api, isOn));
        api.Event.KeyUp += OnKeyUp;
        api.Event.RegisterRenderer(this, EnumRenderStage.Ortho, HotkeyCode);
    }

    public void Dispose()
    {
        api.Event.KeyUp -= OnKeyUp;
        api.Event.UnregisterRenderer(this, EnumRenderStage.Ortho);
        foreach (var ping in pings) ping.Mark.Dispose();
        pings.Clear();
    }

    private static string Text(string key) => Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{key}");

    private void OnKeyUp(KeyEvent key)
    {
        if (key.KeyCode == api.Input.GetHotKeyByCode(HotkeyCode)?.CurrentMapping.KeyCode) released = true;
    }

    private bool OnHotkey(KeyCombination keys)
    {
        // Not over a window, there the player looks at something else.
        if (channel is not { Connected: true } || !api.Input.MouseGrabbed) return false;

        long now = api.ElapsedMilliseconds;
        bool isRepeat = !released && now - lastPressMs < RepeatMs;
        lastPressMs = now;
        released = false;
        if (isRepeat) return true;

        if (FindTarget() is { } place) channel.SendPacket(new PingRequest { X = place.X, Y = place.Y, Z = place.Z });
        else api.TriggerIngameError(this, "ping-nothing", Text("ping-nothing"));
        return true;
    }

    /// <summary>The place on a block or the middle of a creature the player looks at.</summary>
    private Vec3d? FindTarget()
    {
        var player = api.World.Player.Entity;
        BlockSelection? block = null;
        EntitySelection? creature = null;
        var eyes = new Vec3d(player.Pos.X, player.Pos.InternalY, player.Pos.Z).Add(player.LocalEyePos);
        api.World.RayTraceForSelection(eyes, player.Pos.Pitch, player.Pos.Yaw, LookDistance, ref block, ref creature, efilter: entity => entity != player && entity.IsInteractable);
        if (creature?.Entity is { } entity) return new Vec3d(entity.Pos.X, entity.Pos.InternalY + entity.SelectionBox.YSize / 2, entity.Pos.Z);
        return block?.FullPosition;
    }

    private void OnPing(PingShown ping)
    {
        pings.Add((new PingMark(api, ping.Name, ping.Color, ping.Seconds), new Vec3d(ping.X, ping.Y, ping.Z), ping.Range));
        if (PingMark.HasSound(api)) api.World.PlaySoundAt(PingMark.Sound, ping.X, ping.Y, ping.Z, null, randomizePitch: false, range: ping.Range * 1.5f, volume: PingMark.Volume);
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        for (int i = pings.Count - 1; i >= 0; i--)
        {
            if (!pings[i].Mark.IsOver) continue;
            pings[i].Mark.Dispose();
            pings.RemoveAt(i);
        }
        if (pings.Count == 0 || api.HideGuis) return;

        var render = api.Render;
        var player = api.World.Player.Entity;
        var own = new Vec3d(player.Pos.X, player.Pos.InternalY, player.Pos.Z).Add(player.LocalEyePos);
        foreach (var (mark, place, range) in pings)
        {
            // Some blocks more, so it does not flicker for somebody right at the edge.
            double distance = own.DistanceTo(place);
            if (distance > range + 10) continue;

            var point = MatrixToolsd.Project(place, render.PerspectiveProjectionMat, render.PerspectiveViewMat, render.FrameWidth, render.FrameHeight);
            if (point.Z < 0) continue; // Behind the player.
            mark.Draw(point.X, render.FrameHeight - point.Y, 20, $"{(int)Math.Round(distance)} m");
        }
    }
}
