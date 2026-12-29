using System;
using System.Collections.Generic;
using System.Linq;
using TrksEssentials.Modules;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace TrksEssentials.Shared.ChatCompletion;

/// <summary>Answers what a command with a slash could continue with. For the commands of this mod the modules know the words, see IEssentialsModule.Suggest.</summary>
public class CompletionServer
{
    private const int MaxTextLength = 200;

    private readonly ICoreServerAPI api;
    private readonly IReadOnlyList<IEssentialsModule> modules;
    private readonly IServerNetworkChannel channel;

    public CompletionServer(ICoreServerAPI api, IReadOnlyList<IEssentialsModule> modules)
    {
        this.api = api;
        this.modules = modules;
        channel = api.Network.RegisterChannel(CompletionNetwork.ChannelName);
        foreach (var type in CompletionNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<CompletionRequest>(OnRequest);
    }

    private void OnRequest(IServerPlayer player, CompletionRequest request)
    {
        string text = request.Text ?? "";
        if (text.Length > MaxTextLength || !text.StartsWith('/')) return;
        try
        {
            channel.SendPacket(CompletionReply.For(text, typed => Suggest(player, text, typed)), player);
        }
        catch (Exception e)
        {
            // Commands of other mods can fail here, and the game would disconnect the player for it.
            api.Logger.VerboseDebug("[trksessentials] No completion for \"{0}\": {1}", text, e.Message);
        }
    }

    private IEnumerable<Suggestion> Suggest(IServerPlayer player, string text, string typed)
    {
        var caller = Caller.FromPlayer(player);
        if (!text.Contains(' ')) return CommandTree.SuggestCommands(api, caller, "/");

        string[] words = text[1..^typed.Length].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return [];

        // The modules know more than the game, for example the titles of waypoints.
        string command = words[0].ToLowerInvariant();
        var module = modules.FirstOrDefault(module => module.Commands.Contains(command) || module.Aliases.Contains(command));
        SharedCommands.All(api).TryGetValue(command, out var ofOtherMod);
        if (module == null && ofOtherMod == null) return CommandTree.SuggestArguments(api, caller, words, typed);
        if (api.ChatCommands.Get(command)?.IsAvailableTo(caller) != true) return [];
        return module?.Suggest(player, command, words[1..]) ?? ofOtherMod!(player, words[1..]).Select(word => new Suggestion(word.Key, word.Value));
    }
}
