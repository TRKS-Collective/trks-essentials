using TrksCore.Api;

namespace TrksEssentials.Modules.Autofill;

public class AutofillConfig
{
    /// <summary>Switches autofill on or off for the whole server. Players can also switch it off for themselves.</summary>
    [NeedsRestart]
    public bool Enabled { get; set; } = true;
}
