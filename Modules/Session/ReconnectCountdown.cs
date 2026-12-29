using System;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace TrksEssentials.Modules.Session;

/// <summary>Counts down in the middle of the screen and then runs the action.</summary>
public class ReconnectCountdown : HudElement
{
    private const int Seconds = 3;

    private readonly Action finished;
    private long tickListener;
    private int remaining;

    public ReconnectCountdown(ICoreClientAPI capi, Action finished) : base(capi)
    {
        this.finished = finished;
    }

    public override bool Focusable => false;

    public override bool ShouldReceiveKeyboardEvents() => false;

    public override bool ShouldReceiveMouseEvents() => false;

    /// <summary>Starts the countdown. Stops it if it is already running.</summary>
    public void StartOrCancel()
    {
        if (IsOpened())
        {
            TryClose();
            return;
        }

        remaining = Seconds;
        Compose();
        TryOpen();
        tickListener = capi.Event.RegisterGameTickListener(_ => OnSecond(), 1000);
    }

    public override void OnGuiClosed()
    {
        base.OnGuiClosed();
        capi.Event.UnregisterGameTickListener(tickListener);
    }

    private void OnSecond()
    {
        remaining--;
        if (remaining > 0)
        {
            Compose();
            return;
        }
        TryClose();
        finished();
    }

    private void Compose()
    {
        const double width = 520, height = 96;
        string Text(string key, params object[] args) => Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{key}", args);

        var window = ElementBounds.Fixed(EnumDialogArea.CenterMiddle, 0, -120, width, height);
        SingleComposer?.Dispose();
        SingleComposer = capi.Gui.CreateCompo("trksessentials-reconnect", window)
            .AddGameOverlay(ElementBounds.Fixed(0, 0, width, height), GuiStyle.DialogStrongBgColor)
            .AddStaticText(Text("reconnect-countdown", remaining), CairoFont.WhiteMediumText().WithOrientation(EnumTextOrientation.Center), ElementBounds.Fixed(0, 18, width, 36))
            .AddStaticText(Text("reconnect-cancel"), CairoFont.WhiteDetailText().WithOrientation(EnumTextOrientation.Center), ElementBounds.Fixed(0, 60, width, 24))
            .Compose();
    }
}
