using System;
using System.Linq;
using Newtonsoft.Json;

namespace TrksEssentials.Modules.Notes;

/// <summary>One note of the player.</summary>
public class Note
{
    public const int MaxTitle = 60, MaxText = 5000;

    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string Title { get; set; } = "";

    public string Text { get; set; } = "";

    /// <summary>The player who sent it. Empty for own notes.</summary>
    public string From { get; set; } = "";

    /// <summary>From the test mode. It is never saved.</summary>
    [JsonIgnore]
    public bool IsSample { get; set; }

    [JsonIgnore]
    public bool IsEmpty => string.IsNullOrWhiteSpace(Title) && string.IsNullOrWhiteSpace(Text);

    /// <summary>What the list shows: the title, or the first line of a note without one. Empty if there is nothing at all.</summary>
    [JsonIgnore]
    public string Label => string.IsNullOrWhiteSpace(Title)
        ? Text.Split('\n').Select(line => line.Trim()).FirstOrDefault(line => line != "") ?? ""
        : Title.Trim();
}
