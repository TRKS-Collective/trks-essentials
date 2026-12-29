using System;
using System.Collections.Generic;
using System.Linq;
using ProtoBuf;

namespace TrksEssentials.Shared.ChatCompletion;

public static class CompletionNetwork
{
    public const string ChannelName = "trksessentials-completion";

    // Order matters, it has to be the same on both sides.
    public static readonly Type[] MessageTypes = [typeof(CompletionRequest), typeof(CompletionReply)];
}

/// <summary>Client to server: this is in the chat input now. Only sent for texts that start with a slash.</summary>
[ProtoContract]
public class CompletionRequest
{
    [ProtoMember(1)] public string Text { get; set; } = "";
}

/// <summary>Server to client: what the last word could become.</summary>
[ProtoContract]
public class CompletionReply
{
    private const int MaxShown = 8;

    /// <summary>The text this answers. The player may have typed more since then.</summary>
    [ProtoMember(1)] public string Text { get; set; } = "";

    /// <summary>Where the last word begins.</summary>
    [ProtoMember(2)] public int Start { get; set; }
    [ProtoMember(3)] public List<string> Values { get; set; } = new();
    [ProtoMember(4)] public List<string> Hints { get; set; } = new();

    /// <summary>How many more there are.</summary>
    [ProtoMember(5)] public int More { get; set; }

    /// <summary>Picks what fits to the last word of the text.</summary>
    /// <param name="suggest">Gets the last word and returns everything that is possible there.</param>
    public static CompletionReply For(string text, Func<string, IEnumerable<Suggestion>> suggest)
    {
        int start = text.LastIndexOf(' ') + 1;
        string typed = text[start..];
        var found = suggest(typed)
            .Where(suggestion => suggestion.Matches(typed))
            .OrderByDescending(suggestion => suggestion.Value.StartsWith(typed, StringComparison.OrdinalIgnoreCase)) // Keeps the order apart from that.
            .ToList();
        var shown = found.Take(MaxShown).ToList();

        return new CompletionReply
        {
            Text = text,
            Start = start,
            Values = shown.Select(suggestion => suggestion.Value).ToList(),
            Hints = shown.Select(suggestion => suggestion.Hint).ToList(),
            More = found.Count - shown.Count
        };
    }
}
