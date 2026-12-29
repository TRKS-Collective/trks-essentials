using System;

namespace TrksEssentials.Shared.ChatCompletion;

/// <summary>One possible word.</summary>
/// <param name="Value">What is written into the chat.</param>
/// <param name="Hint">Shown next to it.</param>
/// <param name="SearchHint">Whether typing a part of the hint finds it too, for example the title of a waypoint.</param>
public sealed record Suggestion(string Value, string Hint = "", bool SearchHint = false)
{
    /// <param name="typed">What the player has typed of the word.</param>
    public bool Matches(string typed)
        => Value.Contains(typed, StringComparison.OrdinalIgnoreCase) || SearchHint && Hint.Contains(typed, StringComparison.OrdinalIgnoreCase);
}
