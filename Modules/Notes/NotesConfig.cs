using TrksCore.Api;

namespace TrksEssentials.Modules.Notes;

/// <summary>The settings of the server. They are only about sending notes, because everybody keeps the own notes on the own computer.</summary>
public class NotesConfig
{
    /// <summary>Switches /notes and sending notes on or off.</summary>
    [NeedsRestart]
    public bool Enabled { get; set; } = true;

    /// <summary>Who may send notes to others. Every player has chat.</summary>
    [SettingPrivilege]
    public string RequiredPrivilege { get; set; } = "chat";

    /// <summary>How many notes in a row a player can send before a break.</summary>
    [SettingRange(1)]
    public int MaxInARow { get; set; } = 3;

    /// <summary>Seconds of that break. 0 switches it off.</summary>
    [SettingRange(0, 3600)]
    public int PauseSeconds { get; set; } = 30;
}
