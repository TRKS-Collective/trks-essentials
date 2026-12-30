using System;
using System.Collections.Generic;
using TrksEssentials.Shared.ChatCompletion;
using Vintagestory.API.Server;

namespace TrksEssentials.Modules;

/// <summary>One feature of TRKS Essentials. The mod system decides if it starts.</summary>
public interface IEssentialsModule : IDisposable
{
    /// <summary>Name in the server log.</summary>
    string Name { get; }

    /// <summary>The switch in the settings file.</summary>
    bool Enabled { get; }

    /// <summary>Chat commands of the module, without the slash. The module stays off if another mod already owns one of them.
    /// Every command needs the texts help-command and syntax-command in the language files.</summary>
    string[] Commands { get; }

    /// <summary>Other names of the commands. Known after Start.</summary>
    string[] Aliases => [];

    /// <summary>Mod id of the older mod with the same feature, if there is one. The module stays off while that one is installed.</summary>
    string? StandaloneModId => null;

    /// <summary>Words the chat can offer for the next argument of a command. They are filtered by what the player has typed of it.</summary>
    /// <param name="command">One of Commands.</param>
    /// <param name="arguments">The finished arguments before it.</param>
    IEnumerable<Suggestion> Suggest(IServerPlayer player, string command, string[] arguments) => [];

    /// <summary>Mods of others that the module found and works with, or cannot work with. For the start message in the server console,
    /// each with a text from the language files. Known after Start.</summary>
    IEnumerable<(bool IsGood, string TextKey, object[] Args)> OtherMods => [];

    /// <summary>Registers commands and events. If it throws, the module is disposed and stays off.</summary>
    void Start();

    /// <summary>The settings have new values after "/reload essentials". Only needed for what was handed to the game at the start.</summary>
    void OnSettingsChanged()
    {
    }
}
