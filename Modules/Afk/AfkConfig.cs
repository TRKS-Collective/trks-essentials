using TrksCore.Api;

namespace TrksEssentials.Modules.Afk;

public class AfkConfig
{
    [NeedsRestart]
    public bool Enabled { get; set; } = true;

    /// <summary>Seconds a player has to stand still after /afk until the protection starts.</summary>
    [SettingRange(0)]
    public int StandStillSeconds { get; set; } = 5;

    /// <summary>Seconds after taking damage in which /afk is not possible.</summary>
    [SettingRange(0)]
    public int CombatBlockSeconds { get; set; } = 15;

    /// <summary>Seconds between the end of AFK and the next /afk.</summary>
    [SettingRange(0)]
    public int CooldownSeconds { get; set; } = 30;
}
