using System.Linq;
using TrksCore.Api;
using TrksCore.Internal.Ui;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace TrksEssentials.ChatCompletion;

/// <summary>The list of possible words next to the chat. It only shows something, the keyboard stays with the chat.</summary>
public class CompletionHud(ICoreClientAPI capi) : HudElement(capi)
{
    private const double Width = 540;
    private const double Padding = 10;
    private const double Gap = 4;
    private const double TextHeight = 40; // Two lines for the whole explanation of a word.

    public override bool Focusable => false;

    // In front of the displays that other mods have at the edge of the screen.
    public override double DrawOrder => 0.3;

    public override bool ShouldReceiveKeyboardEvents() => false;

    public override bool ShouldReceiveMouseEvents() => false;

    /// <param name="chosen">Index of the word that is in the chat now, or -1.</param>
    /// <param name="chat">Where the chat is on the screen.</param>
    public void Show(CompletionReply reply, int chosen, ElementBounds chat)
    {
        var look = UiLook.Current;
        bool hasHints = reply.Hints.Any(hint => hint.Length > 0);
        double listHeight = RowList.RowHeight * reply.Values.Count, textY = Padding + listHeight + 7;
        double keysY = hasHints ? textY + TextHeight + 2 : textY;
        double height = keysY + 20 + Padding, inner = Width - 2 * Padding;

        // Above the chat, or beside it if the player moved the chat to the top.
        double scale = RuntimeEnv.GUIScale;
        double x = chat.absX / scale;
        double y = chat.absY / scale - height - Gap;
        if (y < 0)
        {
            x += chat.OuterWidth / scale + Gap;
            y = chat.absY / scale;
        }

        SingleComposer?.Dispose();
        var composer = capi.Gui.CreateCompo("trksessentials-completion", ElementBounds.Fixed(x, y, Width, height));
        composer.AddStaticElement(new UiDrawing(capi, ElementBounds.Fixed(0, 0, Width, height), (context, left, top, w, h) => look.DrawHud(context, capi, left, top, w, h, 1)));
        composer.AddInteractiveElement(new RowList(capi, ElementBounds.Fixed(Padding, Padding, inner, listHeight), () => { }), "list");
        composer.AddStaticElement(new UiDrawing(capi, ElementBounds.Fixed(Padding, textY - 4, inner, 2), (context, left, top, w, _) => look.DrawDivider(context, left, top, w)));

        // The line of a word may be too short for its explanation, so the chosen one has it here as a whole.
        if (hasHints) composer.AddStaticText(reply.Hints[chosen < 0 ? 0 : chosen], look.Muted.WithColor(look.TextColor), ElementBounds.Fixed(Padding + 10, textY, inner - 20, TextHeight));
        composer.AddStaticText(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{(reply.More > 0 ? "completion-more" : "completion-hint")}", reply.More), look.Muted, ElementBounds.Fixed(Padding + 10, keysY, inner - 20, 20));
        SingleComposer = composer.Compose(focusFirstElement: false);

        var list = (RowList)SingleComposer.GetElement("list");
        list.SetRows(reply.Values.Select((value, i) => new ListRow(i, value, reply.Hints[i])).ToList());
        list.Select(chosen < 0 ? 0 : chosen);
        TryOpen();
    }
}
