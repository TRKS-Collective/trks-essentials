using System;
using System.Collections.Generic;
using TrksCore.Internal.Window;
using TrksEssentials.Modules.WaypointShare;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace TrksEssentials.Modules.Notes;

/// <summary>Client part: the own notes with their window. They work on every server, only sending them needs the mod on the server too.</summary>
public sealed class NotesClient : IDisposable
{
    private readonly ICoreClientAPI api;
    private readonly ILogger logger;
    private IClientNetworkChannel? channel;
    private NotesStore? store;
    private NotesDialog? dialog;
    private ShareDialog? receiverDialog;
    private Note? toSend;

    public NotesClient(ICoreClientAPI api, ILogger logger)
    {
        this.api = api;
        this.logger = logger;
    }

    /// <summary>The world is not known yet when the mod starts.</summary>
    private NotesStore Store => store ??= new NotesStore(api, logger);

    private bool CanSend => channel is { Connected: true };

    public static string Text(string key, params object[] args) => Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{key}", args);

    public void Start()
    {
        channel = api.Network.RegisterChannel(NotesNetwork.ChannelName);
        foreach (var type in NotesNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<NotesOpen>(_ => Show());
        channel.SetMessageHandler<NoteReceivers>(AskReceivers);
        channel.SetMessageHandler<NoteReply>(OnReply);
        channel.SetMessageHandler<NoteReceived>(OnReceived);

        TrksWindow.AddButton(api, TrksEssentialsModSystem.LangDomain, () => Text("notes-title"), () => Text("notes-about"), () => Show());

        // With a dot it also works on servers without the mod.
        if (api.ChatCommands.Get("notes") == null)
        {
            api.ChatCommands.Create("notes").WithDescription(Text("notes-description")).HandleWith(_ =>
            {
                Show();
                return TextCommandResult.Success();
            });
        }
    }

    public void Dispose()
    {
        if (dialog?.IsOpened() == true) dialog.TryClose();
        dialog?.Dispose();
        receiverDialog?.Dispose();
    }

    /// <summary>For the button above the inventory.</summary>
    public void Toggle()
    {
        if (dialog?.IsOpened() == true) dialog.TryClose();
        else Show();
    }

    private void Show(Note? selected = null)
    {
        dialog ??= new NotesDialog(api, Store, CanSend ? OnSend : null);
        dialog.Show(selected);
    }

    private void OnSend(Note note)
    {
        toSend = note;
        channel!.SendPacket(new NoteReceiversRequest());
    }

    private void AskReceivers(NoteReceivers receivers)
    {
        if (toSend == null || dialog?.IsOpened() != true) return;
        if (receivers.Players.Count == 0)
        {
            dialog.ShowStatus(Text("notes-nobody"), isError: true);
            return;
        }

        receiverDialog ??= new ShareDialog(api);
        var choices = new ShareWindow { Players = receivers.Players, OnlineCount = receivers.Players.Count, Groups = receivers.Groups };
        receiverDialog.Ask(choices, new ReceiverQuestion(Text("notes-send-title"), Text("notes-send"), Text("notes-cancel"), IsInFront: false, WithEveryone: false, OnChosen));
    }

    private void OnChosen(List<ShareReceiver> chosen, string label)
    {
        if (toSend != null && chosen.Count > 0) channel!.SendPacket(new NoteSend { Title = toSend.Title, Text = toSend.Text, Receivers = chosen });
        toSend = null;
    }

    private void OnReply(NoteReply reply)
    {
        if (dialog?.IsOpened() == true) dialog.ShowStatus(reply.Text, !reply.Success);
        else api.ShowChatMessage(reply.Text);
    }

    private void OnReceived(NoteReceived received)
    {
        string from = Escape(received.From);
        if (Store.IsFull && !received.IsSample)
        {
            api.ShowChatMessage(Text("notes-full-received", from));
            return;
        }

        var note = new Note { Title = Shorten(received.Title, Note.MaxTitle), Text = Shorten(received.Text, Note.MaxText), From = received.From ?? "", IsSample = received.IsSample };
        Store.Notes.Insert(0, note);
        if (!note.IsSample) Store.SaveNow();
        api.ShowChatMessage(Text("notes-received", from, Escape(note.Label)));

        if (note.IsSample) Show(note);
        else if (dialog?.IsOpened() == true) dialog.RefreshList();
    }

    private static string Shorten(string? text, int length) => text is null ? "" : text.Length <= length ? text : text[..length];

    // The chat reads markup, and other players choose these texts.
    private static string Escape(string? text) => (text ?? "").Replace("<", "&lt;").Replace(">", "&gt;");
}
