using Vintagestory.API.Client;

namespace TrksEssentials.MapTools;

/// <summary>
/// A window that can lie in front of the game's waypoint windows. Those take every input as long as they are open, so a window in
/// front of them has to do the same, or nobody could click it.
/// </summary>
public abstract class FrontDialog : GuiDialog
{
    protected FrontDialog(ICoreClientAPI capi) : base(capi)
    {
    }

    /// <summary>True if there is a waypoint window behind this one.</summary>
    protected abstract bool IsInFront { get; }

    private bool TakesEverything => IsOpened() && IsInFront;

    public override string ToggleKeyCombinationCode => null!; // No hotkey.

    // In front of the map.
    public override double DrawOrder => 0.2;

    public override bool PrefersUngrabbedMouse => true;

    public override bool CaptureAllInputs() => TakesEverything;

    public override void OnMouseDown(MouseEvent args)
    {
        base.OnMouseDown(args);
        args.Handled |= TakesEverything;
    }

    public override void OnMouseUp(MouseEvent args)
    {
        bool tookEverything = TakesEverything; // A click on a button may close the window.
        base.OnMouseUp(args);
        args.Handled |= tookEverything;
    }

    public override void OnMouseMove(MouseEvent args)
    {
        base.OnMouseMove(args);
        args.Handled |= TakesEverything;
    }

    public override void OnMouseWheel(MouseWheelEventArgs args)
    {
        base.OnMouseWheel(args);
        if (TakesEverything) args.SetHandled();
    }
}
