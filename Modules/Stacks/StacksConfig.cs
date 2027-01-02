using System.Collections.Generic;
using Newtonsoft.Json;
using TrksCore.Api;

namespace TrksEssentials.Modules.Stacks;

public class StacksConfig
{
    /// <summary>Switches the stack sizes on or off. Off means the original sizes of the game.</summary>
    [NeedsRestart]
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Factor for everything that is stackable in the base game. The default of 1 keeps the original sizes, so an update of TRKS
    /// Essentials does not change the game of anybody who did not ask for it.
    /// </summary>
    [SettingRange(0.01, StackSizeRules.UpperMultiplier)]
    public double Multiplier { get; set; } = 1;

    /// <summary>
    /// Fixed sizes by item or block code, "*" is a wildcard: "game:stick": 256, "game:ingot-*": 128.
    /// They replace the multiplier. An exact code beats a wildcard, otherwise the first match counts.
    /// </summary>
    public Dictionary<string, int> StackSizes { get; set; } = new();

    /// <summary>True when the values of the old mod TRKS Stacks are already in here, see OldStacksMod. Not a setting, so admins do not see it in the list.</summary>
    [JsonProperty("TookOverTrksStacks", DefaultValueHandling = DefaultValueHandling.Ignore)]
    internal bool TookOverOldMod { get; set; }
}
