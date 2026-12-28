namespace TrksEssentials.Modules.Back;

public class BackConfig
{
    public bool Enabled { get; set; } = true;

    /// <summary>Privilege needed to run /back. "chat" is granted to every player by default.</summary>
    public string RequiredPrivilege { get; set; } = "chat";

    /// <summary>Seconds a player has to wait between two uses. 0 disables the cooldown.</summary>
    public int CooldownSeconds { get; set; } = 0;

    /// <summary>If true, every death can be returned to only once.</summary>
    public bool OneUsePerDeath { get; set; } = false;
}
