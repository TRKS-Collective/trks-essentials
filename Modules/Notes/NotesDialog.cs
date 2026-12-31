using System;
using System.Linq;
using TrksCore.Api;
using Vintagestory.API.Client;

namespace TrksEssentials.Modules.Notes;

/// <summary>The window with the notes: the list on the left, the chosen note on the right. Everything typed is saved by itself.</summary>
public class NotesDialog : GuiDialog
{
    private const double ListWidth = 200, NoteWidth = 420, Height = RowList.RowHeight * 13, Scrollbar = 20, Gap = 12;
    private const double ButtonWidth = 130, ButtonHeight = 30;

    private readonly NotesStore store;
    private readonly Action<Note>? send;
    private Note current = new();

    // The window asks before it deletes a note.
    private bool isAsking;

    // Filling the fields calls the same functions as typing.
    private bool isFilling;

    /// <param name="send">Runs for the button to send a note. Null if the server does not have the mod.</param>
    public NotesDialog(ICoreClientAPI capi, NotesStore store, Action<Note>? send) : base(capi)
    {
        this.store = store;
        this.send = send;
    }

    public override string ToggleKeyCombinationCode => null!; // No hotkey, a button above the inventory and .notes open it.

    // In front of the inventory.
    public override double DrawOrder => 0.2;

    public override bool PrefersUngrabbedMouse => true;

    private RowList List => (RowList)SingleComposer.GetElement("list");

    private GuiElementTextArea TextArea => SingleComposer.GetTextArea("text");

    public void Show(Note? selected = null)
    {
        Choose(selected ?? (store.Notes.Contains(current) ? current : store.Notes.FirstOrDefault()));
        TryOpen();
    }

    /// <summary>After a note has arrived. What the player is typing stays as it is.</summary>
    public void RefreshList()
    {
        List.SetRows(store.Notes.Select(note => new ListRow(note.Id, note.Label == "" ? Text("notes-untitled") : note.Label, note.From)).ToList());
        if (List.Selected?.Value as string != current.Id && List.IndexOf(current.Id) is var index and >= 0) List.Select(index);
        SingleComposer.GetScrollbar("listbar").SetHeights((float)List.Bounds.InnerHeight, Math.Max(1, List.TotalHeight));
    }

    public void ShowStatus(string text, bool isError)
    {
        var status = SingleComposer.GetDynamicText("status");
        status.Font.Color = isError ? GuiStyle.ErrorTextColor : GuiStyle.SuccessTextColor;
        status.SetNewText(text, forceRedraw: true);
    }

    /// <summary>Messages are old as soon as the player goes on writing. The question and the sender stay.</summary>
    private void HideStatus()
    {
        if (!isAsking && current.From == "") ShowStatus("", isError: false);
    }

    public override void OnGuiClosed()
    {
        base.OnGuiClosed();
        store.Notes.RemoveAll(note => note.IsEmpty || note.IsSample);
        store.SaveNow();
    }

    private static string Text(string key, params object[] args) => NotesClient.Text(key, args);

    /// <summary>Shows this note. There is always one to write in, so without any note a new one appears.</summary>
    private void Choose(Note? note)
    {
        if (note == null)
        {
            note = new Note();
            store.Notes.Insert(0, note);
        }
        current = note;
        isAsking = false;
        Compose();
    }

    private void Compose()
    {
        double top = GuiStyle.TitleBarHeight + 8;
        double right = ListWidth + Gap + Scrollbar + Gap;
        double textTop = top + 38, textHeight = Height - 38;
        double bottom = top + Height + Gap;

        var background = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
        background.BothSizing = ElementSizing.FitToChildren;
        var normal = CairoFont.WhiteSmallText();
        var list = ElementBounds.Fixed(0, top, ListWidth, Height);

        // The text lies in a window of fixed size and moves up and down in it.
        var textWindow = ElementBounds.Fixed(right, textTop, NoteWidth, textHeight);
        var text = ElementBounds.Fixed(0, 0, NoteWidth, textHeight);

        SingleComposer?.Dispose();
        var composer = capi.Gui.CreateCompo("trksessentials-notes", ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.CenterMiddle))
            .AddShadedDialogBG(background)
            .AddDialogTitleBar(Text("notes-title"), () => TryClose())
            .BeginChildElements(background)
            .AddInset(list.FlatCopy(), 3)
            .AddInteractiveElement(new RowList(capi, list, OnRow), "list")
            .AddVerticalScrollbar(offset => List.ScrollOffset = offset, ElementBounds.Fixed(ListWidth + 6, top, Scrollbar, Height), "listbar")
            .AddTextInput(ElementBounds.Fixed(right, top, NoteWidth + 6 + Scrollbar, 30), OnTitle, CairoFont.WhiteSmallishText(), "title")
            .BeginClip(textWindow)
            .AddTextArea(text, OnText, CairoFont.WhiteSmallText(), "text")
            .EndClip()
            .AddVerticalScrollbar(OnTextScroll, ElementBounds.Fixed(right + NoteWidth + 6, textTop, Scrollbar, textHeight), "textbar")
            .AddDynamicText("", normal, ElementBounds.Fixed(right, bottom, NoteWidth, 22), "status");

        double buttons = bottom + 28, end = right + NoteWidth + 6 + Scrollbar;
        composer.AddSmallButton(Text("notes-new"), OnNew, ElementBounds.Fixed(0, buttons, ListWidth, ButtonHeight));
        if (isAsking)
        {
            composer
                .AddSmallButton(Text("notes-keep"), () => Ask(false), ElementBounds.Fixed(right, buttons, ButtonWidth, ButtonHeight))
                .AddSmallButton(Text("notes-delete"), OnDelete, ElementBounds.Fixed(end - ButtonWidth, buttons, ButtonWidth, ButtonHeight));
        }
        else
        {
            composer.AddSmallButton(Text("notes-delete"), () => current.IsEmpty ? OnDelete() : Ask(true), ElementBounds.Fixed(right, buttons, ButtonWidth, ButtonHeight));
            if (send != null) composer.AddSmallButton(Text("notes-send-button"), OnSend, ElementBounds.Fixed(end - ButtonWidth, buttons, ButtonWidth, ButtonHeight));
        }

        SingleComposer = composer.EndChildElements().Compose(focusFirstElement: false);
        Fill(textHeight);
        if (isAsking) ShowStatus(Text("notes-question"), isError: true);
        else if (current.From != "") ShowStatus(Text("notes-from", current.From), isError: false);
    }

    private void Fill(double textHeight)
    {
        isFilling = true;
        SingleComposer.GetTextInput("title").SetPlaceHolderText(Text("notes-title-hint"));
        SingleComposer.GetTextInput("title").SetMaxLength(Note.MaxTitle);
        SingleComposer.GetTextInput("title").SetValue(current.Title);
        TextArea.SetMaxLength(Note.MaxText);
        SingleComposer.GetScrollbar("textbar").SetHeights((float)textHeight, (float)textHeight);
        TextArea.SetValue(current.Text, setCaretPosToEnd: false);
        TextArea.OnCursorMoved = OnCursor;
        isFilling = false;

        GrowTextbar();
        RefreshList();
        SingleComposer.FocusElement(current.Title == "" ? SingleComposer.GetTextInput("title").TabIndex : TextArea.TabIndex);
    }

    private void OnRow()
    {
        if (List.Selected?.Value is string id && store.Notes.Find(note => note.Id == id) is { } note) Choose(note);
    }

    private void OnTitle(string title)
    {
        if (isFilling) return;
        current.Title = title;
        HideStatus();
        RefreshList();
        store.SaveSoon();
    }

    private void OnText(string text)
    {
        if (isFilling) return;
        bool isLabel = current.Title.Trim() == "";
        current.Text = text;
        HideStatus();
        GrowTextbar();
        if (isLabel) RefreshList();
        store.SaveSoon();
    }

    private void GrowTextbar() => SingleComposer.GetScrollbar("textbar").SetNewTotalHeight((float)TextArea.Bounds.OuterHeight);

    private void OnTextScroll(float offset)
    {
        TextArea.Bounds.fixedY = -offset;
        TextArea.Bounds.CalcWorldBounds();
    }

    /// <summary>Scrolls along while the player writes further down.</summary>
    private void OnCursor(double x, double y)
    {
        var bar = SingleComposer.GetScrollbar("textbar");
        bar.EnsureVisible(x, y);
        bar.EnsureVisible(x, y + TextArea.Font.GetFontExtents().Height + 5);
    }

    private bool OnNew()
    {
        if (store.Notes.Find(note => note.IsEmpty) is { } unused) Choose(unused);
        else if (store.IsFull) ShowStatus(Text("notes-full", NotesStore.MaxNotes), isError: true);
        else Choose(null);
        return true;
    }

    private bool Ask(bool asking)
    {
        isAsking = asking;
        Compose();
        return true;
    }

    private bool OnDelete()
    {
        int index = store.Notes.IndexOf(current);
        store.Notes.Remove(current);
        store.SaveNow();
        Choose(store.Notes.ElementAtOrDefault(Math.Clamp(index, 0, Math.Max(0, store.Notes.Count - 1))));
        return true;
    }

    private bool OnSend()
    {
        if (current.IsEmpty) ShowStatus(Text("notes-empty"), isError: true);
        else send!(current);
        return true;
    }
}
