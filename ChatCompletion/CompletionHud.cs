using System.Linq;
using TrksCore.Api;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace TrksEssentials.ChatCompletion;

/// <summary>The list of possible words next to the chat. It only shows something, the keyboard stays with the chat.</summary>
public class CompletionHud : HudElement
{
    private const double Width = 380;
    private const double Padding = 8;
    private const double Gap = 4;

    public CompletionHud(ICoreClientAPI capi) : base(capi)
    {
    }

    public override bool Focusable => false;

    public override bool ShouldReceiveKeyboardEvents() => false;

    public override bool ShouldReceiveMouseEvents() => false;

    /// <param name="chosen">Index of the word that is in the chat now, or -1.</param>
    /// <param name="chat">Where the chat is on the screen.</param>
    public void Show(CompletionReply reply, int chosen, ElementBounds chat)
    {
        double listHeight = RowList.RowHeight * reply.Values.Count;
        double height = listHeight + 24 + 2 * Padding;

        // Above the chat, or beside it if the player moved the chat to the top.
        double scale = RuntimeEnv.GUIScale;
        double x = chat.absX / scale;
        double y = chat.absY / scale - height - Gap;
        if (y < 0)
        {
            x += chat.OuterWidth / scale + Gap;
            y = chat.absY / scale;
        }

        var listBounds = ElementBounds.Fixed(Padding, Padding, Width - 2 * Padding, listHeight);
        var hintBounds = ElementBounds.Fixed(Padding + 10, Padding + listHeight + 4, Width - 2 * Padding - 10, 20);
        SingleComposer?.Dispose();
        SingleComposer = capi.Gui.CreateCompo("trksessentials-completion", ElementBounds.Fixed(x, y, Width, height))
            .AddGameOverlay(ElementBounds.Fixed(0, 0, Width, height), GuiStyle.DialogStrongBgColor)
            .AddInteractiveElement(new RowList(capi, listBounds, () => { }), "list")
            .AddStaticText(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{(reply.More > 0 ? "completion-more" : "completion-hint")}", reply.More), CairoFont.WhiteDetailText(), hintBounds)
            .Compose(focusFirstElement: false);

        var list = (RowList)SingleComposer.GetElement("list");
        list.SetRows(reply.Values.Select((value, i) => new ListRow(i, value, reply.Hints[i])).ToList());
        if (chosen >= 0) list.Select(chosen);
        TryOpen();
    }
}
