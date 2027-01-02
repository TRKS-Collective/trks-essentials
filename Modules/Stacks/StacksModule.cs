using System;
using TrksCore.Api;
using TrksCore.Internal;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace TrksEssentials.Modules.Stacks;

/// <summary>Changes how many items fit into one stack, for everybody on the server. With the mod on their side admins also get a window for it.</summary>
public sealed class StacksModule : IEssentialsModule
{
    private const string Command = "stacks";

    private readonly ICoreServerAPI api;
    private readonly Mod mod;
    private readonly SettingsFile<EssentialsConfig> settings;
    private readonly OldStacksMod oldMod;
    private StacksServer? server;

    public StacksModule(ICoreServerAPI api, Mod mod, SettingsFile<EssentialsConfig> settings, OldStacksMod oldMod)
    {
        this.api = api;
        this.mod = mod;
        this.settings = settings;
        this.oldMod = oldMod;
    }

    public string Name => "Stack sizes";
    public bool Enabled => settings.Current.Stacks.Enabled;
    public string[] Commands => [Command];
    public string? StandaloneModId => OldStacksMod.ModId;

    /// <summary>Set before Start.</summary>
    public ModCommands? CommandsOfMod { get; set; }

    /// <summary>
    /// Call it in AssetsFinalize, before Start. Later would be too late: the game sends the sizes to every player together with the
    /// items, and that is how players without the mod get them.
    /// </summary>
    public void SetSizes()
    {
        if (!Enabled || oldMod.IsInstalled) return;
        try
        {
            var created = new StacksServer(api, settings.Current.Stacks, mod.Logger, FindProblem, () => settings.Save());
            created.Apply();
            server = created;
        }
        catch (Exception e)
        {
            // Start then fails, which switches off only this module.
            mod.Logger.Error(e);
        }
    }

    public void Start()
    {
        if (server == null || CommandsOfMod == null) throw new InvalidOperationException("The stack sizes could not be set when the world was loaded.");
        server.Tell = (what, text, admin) => ChangeMessage.Add(api, mod.Info!, "stacks " + what, text, admin);
        server.Start();

        CommandsOfMod.Add(Command)
            .WithDescription(StacksText.Local("command"))
            .RequiresPrivilege(Privilege.chat)
            .HandleWith(server.OnCommand);
        var admin = new StacksAdmin(api, server);
        if (CommandsOfMod.AddAdmin(StacksAdmin.Area, admin.Suggest) is not { } command) return;
        admin.Register(command);
        AdminCommands.ListSubcommands(command, StacksAdmin.Area, (language, name) => StacksText.In(language, $"admin-{name}-description"));
    }

    /// <summary>The settings file was read again. Also needed if nothing is new in it, because a mistake in it can be gone.</summary>
    /// <returns>A line for the admin if some of the stack sizes have no effect, otherwise null.</returns>
    public string? OnReloaded(string language)
        => server?.Refresh() is > 0 and var problems ? StacksText.In(language, "reload-problems", problems) : null;

    public void Dispose()
    {
    }

    /// <summary>Why the stack sizes cannot be changed in the game right now, as a text key, or "" if they can.</summary>
    private string FindProblem()
    {
        if (!settings.IsReadable) return "error-config";
        return oldMod.IsFileBroken ? "error-oldfile" : "";
    }
}
