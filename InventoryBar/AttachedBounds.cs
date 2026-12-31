using Vintagestory.API.Client;

namespace TrksEssentials.InventoryBar;

/// <summary>Sits on the upper right edge of a window and follows it, also while the player drags it or the game moves it.</summary>
public class AttachedBounds : ElementBounds
{
    private const double DistanceToCorner = 10;

    private readonly GuiDialog dialog;
    private readonly string composerKey;

    public AttachedBounds(GuiDialog dialog, string composerKey, double width, double height)
    {
        this.dialog = dialog;
        this.composerKey = composerKey;
        ParentBounds = Empty;
        BothSizing = ElementSizing.Fixed;
        fixedWidth = width;
        fixedHeight = height;
    }

    private ElementBounds? Window => dialog.Composers[composerKey]?.Bounds;

    public override double absX => Window is { } window ? window.absX + window.OuterWidth - OuterWidth - scaled(DistanceToCorner) : 0;

    /// <summary>Below the window if there is no space above.</summary>
    public override double absY => Window is { } window ? window.absY >= OuterHeight ? window.absY - OuterHeight : window.absY + window.OuterHeight : 0;

    public override double renderX => absX + renderOffsetX;

    public override double renderY => absY + renderOffsetY;
}
