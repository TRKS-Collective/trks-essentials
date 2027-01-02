using System;
using System.Linq;
using TrksCore.Api;
using TrksCore.Internal.Ui;
using Vintagestory.API.Client;

namespace TrksEssentials.Modules.Notes;

/// <summary>The window with the notes: the list on the left, the chosen note on the right. Everything typed is saved by itself.</summary>
public class NotesDialog : UiWindow
{
    private const double ListWidth = 220, NoteWidth = 450, Height = RowList.RowHeight * 13, Gap = 18, ButtonWidth = 140;

    private readonly NotesStore store;
    private readonly Action<Note>? send;
    private Note current = new();

    // The window asks before it deletes a note.
    private bool isAsking;

    /// <param name="send">Runs for the button to send a note. Null if the server does not have the mod.</param>
    public NotesDialog(ICoreClientAPI capi, NotesStore store, Action<Note>? send) : base(capi)
    {
        this.store = store;
        this.send = send;
    }

    // In front of the inventory.
    public override double DrawOrder => 0.2;

    protected override string WindowId => "trksessentials-notes";

    protected override string Title => Text("notes-title");

    protected override (double Width, double Height) ContentSize => (ListWidth + Gap + NoteWidth, Height + 72);

    private RowList List => Page!.Get<RowList>("list")!;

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
        Page!.Get<UiScrollbar>("listbar")!.SetHeights((float)List.Bounds.InnerHeight, Math.Max(1, List.TotalHeight));
    }

    public void ShowStatus(string text, bool isError) => ShowMessage(text, isError, "status");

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
        if (IsOpened()) Rebuild();
    }

    protected override void Build(UiPage page)
    {
        const double right = ListWidth + Gap, listWidth = ListWidth - UiScrollbar.Width - 6, buttons = Height + 40;
        page.Inset(0, 0, listWidth, Height);
        var list = page.Add(new RowList(capi, page.At(0, 0, listWidth, Height), OnRow), "list", isInteractive: true);
        page.Scrollbar(ListWidth - UiScrollbar.Width, 0, Height, offset => list.ScrollOffset = offset, "listbar", list.Bounds);

        page.Input(right, 0, NoteWidth, current.Title, onTyped: OnTitle, key: "title", placeholder: Text("notes-title-hint")).SetMaxLength(Note.MaxTitle);
        ScrollText(page, right, 38, NoteWidth, Height - 38, current.Text, OnText, "text").SetMaxLength(Note.MaxText);
        page.ChangingText(right, Height + 10, NoteWidth, 24, "", key: "status");

        page.Button(0, buttons, ListWidth, Text("notes-new"), OnNew);
        if (isAsking)
        {
            page.Button(right, buttons, ButtonWidth, Text("notes-keep"), () => Ask(false));
            page.Button(right + NoteWidth - ButtonWidth, buttons, ButtonWidth, Text("notes-delete"), OnDelete, UiButtonKind.Primary);
            return;
        }
        page.Button(right, buttons, ButtonWidth, Text("notes-delete"), AskToDelete);
        if (send != null) page.Button(right + NoteWidth - ButtonWidth, buttons, ButtonWidth, Text("notes-send-button"), OnSend, UiButtonKind.Primary);
    }

    protected override void OnBuilt(UiPage page)
    {
        RefreshList();
        Focus(current.Title == "" ? "title" : "text");
        if (isAsking) ShowStatus(Text("notes-question"), isError: true);
        else if (current.From != "") ShowStatus(Text("notes-from", current.From), isError: false);
    }

    private void OnRow()
    {
        if (List.Selected?.Value is string id && store.Notes.Find(note => note.Id == id) is { } note) Choose(note);
    }

    private void OnTitle(string title)
    {
        current.Title = title;
        HideStatus();
        RefreshList();
        store.SaveSoon();
    }

    private void OnText(string text)
    {
        bool isLabel = current.Title.Trim() == "";
        current.Text = text;
        HideStatus();
        if (isLabel) RefreshList();
        store.SaveSoon();
    }

    private void OnNew()
    {
        if (store.Notes.Find(note => note.IsEmpty) is { } unused) Choose(unused);
        else if (store.IsFull) ShowStatus(Text("notes-full", NotesStore.MaxNotes), isError: true);
        else Choose(null);
    }

    private void Ask(bool asking)
    {
        isAsking = asking;
        Rebuild();
    }

    private void AskToDelete()
    {
        if (current.IsEmpty) OnDelete();
        else Ask(true);
    }

    private void OnDelete()
    {
        int index = store.Notes.IndexOf(current);
        store.Notes.Remove(current);
        store.SaveNow();
        Choose(store.Notes.ElementAtOrDefault(Math.Clamp(index, 0, Math.Max(0, store.Notes.Count - 1))));
    }

    private void OnSend()
    {
        if (current.IsEmpty) ShowStatus(Text("notes-empty"), isError: true);
        else send!(current);
    }
}
