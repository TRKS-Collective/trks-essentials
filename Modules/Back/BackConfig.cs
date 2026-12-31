using TrksCore.Api;

namespace TrksEssentials.Modules.Back;

public class BackConfig
{
    [NeedsRestart]
    public bool Enabled { get; set; } = true;

    /// <summary>Privilege needed to run /back. "chat" is granted to every player by default.</summary>
    [SettingPrivilege]
    public string RequiredPrivilege { get; set; } = "chat";

    /// <summary>Seconds a player has to wait between two uses. 0 disables the cooldown.</summary>
    [SettingRange(0)]
    public int CooldownSeconds { get; set; } = 0;

    /// <summary>If true, every death can be returned to only once.</summary>
    public bool OneUsePerDeath { get; set; } = false;

    /// <summary>How many blocks around the death point are searched for a safe place. At most 48.</summary>
    [SettingRange(1, 48)]
    public int SafeSearchRadius { get; set; } = 24;
}
