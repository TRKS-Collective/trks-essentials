using System;
using System.Linq;
using TrksCore.Internal.Ui;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace TrksEssentials.Modules.Trash;

/// <summary>The window of the trash can. Closing it throws away what is in it. If there are bags with contents, it asks first.</summary>
public class TrashDialog : UiWindow
{
    // The game places chests and similar windows side by side with this name.
    private const string PlaceGroup = "smallblockgui";

    private const double Gap = 10, ButtonHeight = 32;

    private readonly InventoryGeneric can;
    private readonly Action<bool> empty;
    private readonly EnumPosFlag place;
    private bool isAsking, isAnswered;

    /// <param name="empty">Runs when the items can go, with true if that includes bags with contents.</param>
    public TrashDialog(ICoreClientAPI capi, Action<bool> empty) : base(capi)
    {
        this.empty = empty;
        can = TrashCan.Create(capi, capi.World.Player);
        place = GetFreePos(PlaceGroup);
    }

    protected override string WindowId => "trksessentials-trash";

    protected override string Title => Text("trash-title");

    protected override (double Width, double Height) ContentSize
        => (SlotsWidth, SlotsHeight + Gap + TextHeight + (isAsking ? 2 * (ButtonHeight + Gap) : 0));

    private static double SlotsWidth => TrashCan.Columns * SlotSize;

    private static double SlotsHeight => TrashCan.Slots / TrashCan.Columns * SlotSize;

    private static double SlotSize => GuiElementPassiveItemSlot.unscaledSlotSize + GuiElementItemSlotGridBase.unscaledSlotPadding;

    private string Explanation => Text(isAsking ? "trash-question" : "trash-hint");

    private double TextHeight => capi.Gui.Text.GetMultilineTextHeight(UiLook.Current.Text, Explanation, GuiElement.scaled(SlotsWidth)) / RuntimeEnv.GUIScale;

    public override double DrawOrder => 0.2;

    public override bool UnregisterOnClose => true;

    /// <summary>Stays open and asks if there are bags with contents. Closing it again then keeps those bags.</summary>
    public override bool TryClose()
    {
        if (!IsOpened()) return base.TryClose();
        if (!isAnswered && !isAsking && can.Any(TrashCan.IsFullBag))
        {
            isAsking = true;
            Rebuild();
            return false;
        }
        if (!isAnswered) empty(false);
        return base.TryClose();
    }

    /// <summary>For when the server has already closed the trash can.</summary>
    public void CloseWithoutEmptying()
    {
        isAnswered = true;
        TryClose();
    }

    public override void OnGuiOpened()
    {
        base.OnGuiOpened();
        // The server opened it before it told us to, so it does not need the packet.
        capi.World.Player.InventoryManager.OpenInventory(can);
        if (capi.Gui.GetDialogPosition(SingleComposer.DialogName) == null) OccupyPos(PlaceGroup, place);
    }

    public override void OnGuiClosed()
    {
        base.OnGuiClosed();
        Page!.Get<GuiElementItemSlotGrid>("slots")!.OnGuiClosed(capi);
        capi.World.Player.InventoryManager.CloseInventory(can);
        FreePos(PlaceGroup, place);
    }

    private static string Text(string key) => Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{key}");

    private void Answer(bool fullBagsToo)
    {
        empty(fullBagsToo);
        isAnswered = true;
        TryClose();
    }

    /// <summary>Beside chests and similar windows that are open.</summary>
    protected override ElementBounds PlaceOf(double width, double height)
    {
        bool isRight = IsRight(place);
        var window = ElementBounds.Fixed(isRight ? EnumDialogArea.RightMiddle : EnumDialogArea.LeftMiddle, 0, 0, width, height)
            .WithFixedAlignmentOffset(isRight ? -GuiStyle.DialogToScreenPadding : GuiStyle.DialogToScreenPadding, 0);
        window.fixedOffsetX += (width + 10) * XOffsetMul(place);
        window.fixedOffsetY += (height + 10) * YOffsetMul(place);
        return window;
    }

    protected override void Build(UiPage page)
    {
        page.Slots(0, 0, can, TrashCan.Columns, TrashCan.Slots / TrashCan.Columns, packet => capi.Network.SendPacketClient(packet), "slots");
        double y = SlotsHeight + Gap;
        y += page.Text(0, y, page.Width, Explanation) + Gap;
        if (!isAsking) return;
        page.Button(0, y, page.Width, Text("trash-delete"), () => Answer(true));
        page.Button(0, y + ButtonHeight + Gap, page.Width, Text("trash-keep"), () => Answer(false), UiButtonKind.Primary);
    }
}
