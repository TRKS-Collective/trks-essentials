using System;

namespace TrksEssentials.Modules;

/// <summary>One feature of TRKS Essentials. The mod system decides if it starts.</summary>
public interface IEssentialsModule : IDisposable
{
    /// <summary>Name in the server log.</summary>
    string Name { get; }

    /// <summary>The switch in the settings file.</summary>
    bool Enabled { get; }

    /// <summary>Chat command of the module, without the slash. The module stays off if another mod already owns it.</summary>
    string Command { get; }

    /// <summary>Mod id of the older mod with the same feature. The module stays off while that one is installed.</summary>
    string StandaloneModId { get; }

    /// <summary>Registers commands and events. If it throws, the module is disposed and stays off.</summary>
    void Start();
}
