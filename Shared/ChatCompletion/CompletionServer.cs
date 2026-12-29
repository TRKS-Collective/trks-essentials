using System;
using System.Collections.Generic;
using System.Linq;
using TrksEssentials.Modules;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace TrksEssentials.Shared.ChatCompletion;

/// <summary>One possible word.</summary>
/// <param name="Value">What is written into the chat.</param>
/// <param name="Hint">Shown next to it.</param>
/// <param name="SearchHint">Whether typing a part of the hint finds it too, for example the title of a waypoint.</param>
public sealed record Suggestion(string Value, string Hint = "", bool SearchHint = false);

/// <summary>Answers what a command of this mod could continue with. The modules know the words, see IEssentialsModule.Suggest.</summary>
public class CompletionServer
{
    private const int MaxSuggestions = 8;
    private const int MaxTextLength = 200;

    private readonly ICoreServerAPI api;
    private readonly IReadOnlyList<IEssentialsModule> modules;
    private readonly IServerNetworkChannel channel;

    public CompletionServer(ICoreServerAPI api, IReadOnlyList<IEssentialsModule> modules)
    {
        this.api = api;
        this.modules = modules;
        channel = api.Network.RegisterChannel(CompletionNetwork.ChannelName);
        foreach (var type in CompletionNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<CompletionRequest>(OnRequest);
    }

    private void OnRequest(IServerPlayer player, CompletionRequest request)
    {
        string text = request.Text ?? "";
        if (text.Length > MaxTextLength || !text.StartsWith('/')) return;

        int start = text.LastIndexOf(' ') + 1;
        string typed = text[start..];
        var found = (start == 0 ? SuggestCommands(player) : SuggestArguments(player, text[1..start]))
            .Where(suggestion => Matches(suggestion, typed))
            .OrderByDescending(suggestion => suggestion.Value.StartsWith(typed, StringComparison.OrdinalIgnoreCase)) // Keeps the order apart from that.
            .Take(MaxSuggestions)
            .ToList();

        channel.SendPacket(new CompletionReply
        {
            Text = text,
            Start = start,
            Values = found.Select(suggestion => suggestion.Value).ToList(),
            Hints = found.Select(suggestion => suggestion.Hint).ToList()
        }, player);
    }

    private static bool Matches(Suggestion suggestion, string typed)
        => suggestion.Value.Contains(typed, StringComparison.OrdinalIgnoreCase)
            || suggestion.SearchHint && suggestion.Hint.Contains(typed, StringComparison.OrdinalIgnoreCase);

    private IEnumerable<Suggestion> SuggestCommands(IServerPlayer player)
        => modules.SelectMany(module => module.Commands).Where(command => MayUse(player, command)).Select(command => new Suggestion("/" + command));

    private IEnumerable<Suggestion> SuggestArguments(IServerPlayer player, string before)
    {
        string[] words = before.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return [];

        string command = words[0].ToLowerInvariant();
        var module = modules.FirstOrDefault(module => module.Commands.Contains(command));
        return module != null && MayUse(player, command) ? module.Suggest(player, command, words[1..]) : [];
    }

    private bool MayUse(IServerPlayer player, string command) => api.ChatCommands.Get(command)?.IsAvailableTo(Caller.FromPlayer(player)) == true;
}
