using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace TrksEssentials.Shared;

/// <summary>
/// Client part: the commands of the TRKS mods also work with a dot, .party is the same as /party. The game's own commands with
/// a dot always go first, and on servers without the mod nothing changes.
/// </summary>
public class DotCommands
{
    private readonly ICoreClientAPI api;
    private readonly HashSet<string> names = new(StringComparer.OrdinalIgnoreCase);

    public DotCommands(ICoreClientAPI api)
    {
        this.api = api;
        api.Event.OnSendChatMessage += OnSend;
    }

    /// <summary>The commands without prefix.</summary>
    public IEnumerable<string> Names => names.Where(name => api.ChatCommands.Get(name) == null);

    /// <summary>Takes the commands that the server offers.</summary>
    public void SetNames(IEnumerable<string> commands)
    {
        names.Clear();
        names.UnionWith(commands);
    }

    /// <summary>Returns the text with a slash if it is one of these commands, otherwise null.</summary>
    public string? WithSlash(string text)
    {
        if (!text.StartsWith('.')) return null;
        string name = text[1..].Split(' ')[0];
        return names.Contains(name) && api.ChatCommands.Get(name) == null ? "/" + text[1..] : null;
    }

    private void OnSend(int groupId, ref string message, ref EnumHandling handled) => message = WithSlash(message) ?? message;
}
