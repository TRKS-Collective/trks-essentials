using System;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace TrksEssentials.Modules.Trash;

/// <summary>The window of the trash can. Closing it throws away what is in it. If there are bags with contents, it asks first.</summary>
public class TrashDialog : GuiDialog
{
    // The game places chests and similar windows side by side with this name.
    private const string PlaceGroup = "smallblockgui";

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
        Compose();
    }

    public override string? ToggleKeyCombinationCode => null;

    public override double DrawOrder => 0.2;

    public override bool UnregisterOnClose => true;

    /// <summary>Stays open and asks if there are bags with contents. Closing it again then keeps those bags.</summary>
    public override bool TryClose()
    {
        if (!IsOpened()) return base.TryClose();
        if (!isAnswered && !isAsking && can.Any(TrashCan.IsFullBag))
        {
            isAsking = true;
            Compose();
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
        SingleComposer.GetSlotGrid("slots").OnGuiClosed(capi);
        capi.World.Player.InventoryManager.CloseInventory(can);
        FreePos(PlaceGroup, place);
    }

    private static string Text(string key) => Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{key}");

    private bool Answer(bool fullBagsToo)
    {
        empty(fullBagsToo);
        isAnswered = true;
        TryClose();
        return true;
    }

    private void Compose()
    {
        const double padding = 20, titleBar = 30, gap = 10, buttonHeight = 30;
        var slots = ElementStdBounds.SlotGrid(EnumDialogArea.None, padding, padding + titleBar - 10, TrashCan.Columns, TrashCan.Slots / TrashCan.Columns);
        double width = slots.fixedWidth, y = slots.fixedY + slots.fixedHeight + gap;

        var font = CairoFont.WhiteDetailText();
        string text = Text(isAsking ? "trash-question" : "trash-hint");
        var textBounds = ElementBounds.Fixed(padding, y, width, 0);
        textBounds.fixedHeight = capi.Gui.Text.GetMultilineTextHeight(font, text, GuiElement.scaled(width)) / RuntimeEnv.GUIScale + 4;
        y += textBounds.fixedHeight;
        if (isAsking) y += gap + 2 * (buttonHeight + gap) - gap;

        bool isRight = IsRight(place);
        var window = ElementBounds.Fixed(isRight ? EnumDialogArea.RightMiddle : EnumDialogArea.LeftMiddle, 0, 0, width + 2 * padding, y + padding)
            .WithFixedAlignmentOffset(isRight ? -GuiStyle.DialogToScreenPadding : GuiStyle.DialogToScreenPadding, 0);
        window.fixedOffsetX += (window.fixedWidth + 10) * XOffsetMul(place);
        window.fixedOffsetY += (window.fixedHeight + 10) * YOffsetMul(place);

        var composer = capi.Gui.CreateCompo("trksessentials-trash", window)
            .AddShadedDialogBG(ElementBounds.Fill)
            .AddDialogTitleBar(Text("trash-title"), () => TryClose())
            .AddItemSlotGrid(can, packet => capi.Network.SendPacketClient(packet), TrashCan.Columns, slots, "slots")
            .AddStaticText(text, font, textBounds);
        if (isAsking)
        {
            double buttons = textBounds.fixedY + textBounds.fixedHeight + gap;
            composer
                .AddSmallButton(Text("trash-delete"), () => Answer(true), ElementBounds.Fixed(padding, buttons, width, buttonHeight), EnumButtonStyle.Small)
                .AddSmallButton(Text("trash-keep"), () => Answer(false), ElementBounds.Fixed(padding, buttons + buttonHeight + gap, width, buttonHeight), EnumButtonStyle.Small);
        }
        SingleComposer = composer.Compose(focusFirstElement: false);
    }
}
