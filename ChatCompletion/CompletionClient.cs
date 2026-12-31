using System;
using System.Collections.Generic;
using System.Linq;
using TrksCore.Internal;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;

namespace TrksEssentials.ChatCompletion;

/// <summary>
/// Client part: shows the possible words above the chat while the player types a command, with a slash or a dot. Tab takes the first
/// one, Tab again the next one. For all other texts Tab keeps its normal function, which is closing the chat.
/// </summary>
public class CompletionClient : IDisposable
{
    private const int PollMs = 50;

    private readonly ICoreClientAPI api;
    private readonly DotCommands dotCommands;
    private IClientNetworkChannel? channel;
    private CompletionHud? hud;

    private string lastText = "";
    private CompletionReply? reply;
    private int chosen = -1;
    private string finishedText = "";

    public CompletionClient(ICoreClientAPI api, DotCommands dotCommands)
    {
        this.api = api;
        this.dotCommands = dotCommands;
    }

    public void Start()
    {
        channel = api.Network.RegisterChannel(CompletionNetwork.ChannelName);
        foreach (var type in CompletionNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<CompletionReply>(OnReply);

        // The game has no event for changes in the chat input.
        api.Event.RegisterGameTickListener(_ => OnTick(), PollMs);
        api.Event.KeyDown += OnKeyDown;
    }

    public void Dispose() => hud?.Dispose();

    /// <summary>The chat while the player types in it, otherwise null.</summary>
    private HudDialogChat? FocusedChat()
        => api.Gui.OpenedGuis.OfType<HudDialogChat>().FirstOrDefault(chat => chat.Focused);

    private static GuiElementChatInput Input(HudDialogChat chat) => chat.Composers["chat"].GetChatInput("chatinput");

    private void OnTick()
    {
        if (channel is not { Connected: true }) return;

        string text = FocusedChat() is { } chat ? Input(chat).GetText() ?? "" : "";
        if (text == lastText) return;
        lastText = text;

        // After Tab the list stays as it was, so the next Tab can take the next word.
        if (chosen >= 0 && reply != null && text == TextWith(chosen)) return;

        if (text.Length < 2 || text[0] is not ('/' or '.'))
        {
            Forget();
            return;
        }

        // The old list stays on the screen until the answer arrives, otherwise it would flicker with every letter.
        reply = null;
        chosen = -1;

        // The server knows its own commands. The ones with a dot belong to the game of the player.
        string? request = text[0] == '/' ? text : text.Contains(' ') ? dotCommands.WithSlash(text) : null;
        if (request != null) channel.SendPacket(new CompletionRequest { Text = request });
        else ShowLocal(text);
    }

    private void ShowLocal(string text)
    {
        try
        {
            Show(CompletionReply.For(text, typed => SuggestLocal(text, typed)));
        }
        catch (Exception e)
        {
            // Commands of other mods can fail here.
            api.Logger.VerboseDebug("[trksessentials] No completion for \"{0}\": {1}", text, e.Message);
            Forget();
        }
    }

    private IEnumerable<Suggestion> SuggestLocal(string text, string typed)
    {
        var caller = Caller.FromPlayer(api.World.Player);
        if (!text.Contains(' '))
        {
            return CommandTree.SuggestCommands(api, caller, ".")
                .Concat(dotCommands.Names.Select(name => new Suggestion("." + name)))
                .OrderBy(suggestion => suggestion.Value, StringComparer.OrdinalIgnoreCase);
        }

        string[] words = text[1..^typed.Length].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length == 0 ? [] : CommandTree.SuggestArguments(api, caller, words, typed);
    }

    private void OnReply(CompletionReply newReply)
    {
        if (lastText.StartsWith('.') && newReply.Text == dotCommands.WithSlash(lastText)) newReply.Text = lastText;
        Show(newReply);
    }

    private void Show(CompletionReply newReply)
    {
        if (newReply.Text != lastText || FocusedChat() is not { } chat) return;

        bool isFinished = newReply.Values.Count == 1 && newReply.Text[newReply.Start..] == newReply.Values[0];
        if (newReply.Values.Count == 0 || isFinished)
        {
            Forget();
            return;
        }

        reply = newReply;
        hud ??= new CompletionHud(api);
        hud.Show(newReply, chosen, chat.Composers["chat"].Bounds);
    }

    private void OnKeyDown(KeyEvent key)
    {
        if (key.KeyCode != (int)GlKeys.Tab || FocusedChat() is not { } chat) return;

        // Pressing Tab once too often must not close the chat.
        string typed = Input(chat).GetText();
        bool isFinished = typed != "" && typed == finishedText;
        if (hud?.IsOpened() != true && !isFinished) return;

        key.Handled = true;
        if (hud?.IsOpened() != true || reply == null || typed != lastText) return; // The list for the newest letter is still on its way.

        int count = reply.Values.Count;
        chosen = key.ShiftPressed ? (Math.Max(chosen, 0) + count - 1) % count : (chosen + 1) % count;
        string text = TextWith(chosen);

        // With only one possibility the word is finished, so the player can go on with the next one.
        if (count == 1)
        {
            finishedText = text + " ";
            Input(chat).SetValue(finishedText);
            Forget();
            return;
        }
        Input(chat).SetValue(text);
        lastText = text;
        hud.Show(reply, chosen, chat.Composers["chat"].Bounds);
    }

    private string TextWith(int index) => reply!.Text[..reply.Start] + reply.Values[index];

    private void Forget()
    {
        reply = null;
        chosen = -1;
        hud?.TryClose();
    }
}
