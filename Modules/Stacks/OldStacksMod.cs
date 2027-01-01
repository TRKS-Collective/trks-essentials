using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksEssentials.Modules.Stacks;

/// <summary>
/// Until 0.3.0 the stack sizes were their own mod, TRKS Stacks. While its zip is still installed it does the work and this module stays
/// off. At the first start without it, this class takes over its values. Its file is never changed, so going back is possible too.
/// </summary>
public class OldStacksMod
{
    public const string ModId = "trksstacks";
    public const string FileName = "trksstacks.json";

    private readonly ICoreServerAPI api;
    private readonly ILogger logger;

    public OldStacksMod(ICoreServerAPI api, ILogger logger)
    {
        this.api = api;
        this.logger = logger;
    }

    public bool IsInstalled => api.ModLoader.IsModEnabled(ModId);

    /// <summary>True while its file has a mistake and waits to be taken over. Until then the stack sizes cannot be changed in the game.</summary>
    public bool IsFileBroken { get; private set; }

    /// <summary>True if the values were taken over since this server started.</summary>
    public bool HasTakenOver { get; private set; }

    /// <summary>Runs after each reading of our settings file, before the values count.</summary>
    public void TakeOver(StacksConfig config)
    {
        if (IsInstalled)
        {
            // Admins can still change the values there, so they are taken over when it is gone.
            config.TookOverOldMod = false;
            return;
        }
        if (config.TookOverOldMod) return;

        try
        {
            IsFileBroken = false;
            if (api.LoadModConfig<OldSettings>(FileName) is not { } old) return;
            config.Multiplier = old.Multiplier;
            config.StackSizes = old.StackSizes ?? new();
            config.TookOverOldMod = true;
            HasTakenOver = true;
            logger.Notification("Took over the stack sizes of TRKS Stacks from {0}: multiplier {1}, {2} own values.", FileName, config.Multiplier, config.StackSizes.Count);
        }
        catch (Exception e)
        {
            IsFileBroken = true;
            logger.Error("Could not read {0}, so the stack sizes of TRKS Stacks are not taken over yet. Fix it and restart, or delete it to start anew.", FileName);
            logger.Error(e);
        }
    }

    /// <summary>Tells admins in the chat that they can remove the old mod.</summary>
    public void StartNotice()
    {
        if (!IsInstalled) return;
        api.Event.PlayerNowPlaying += player =>
        {
            if (player.HasPrivilege(Privilege.controlserver)) player.Tell("stacks-moved");
        };
    }

    /// <summary>The settings file of TRKS Stacks with its defaults.</summary>
    private sealed class OldSettings
    {
        public double Multiplier { get; set; } = 2;

        public Dictionary<string, int>? StackSizes { get; set; }
    }
}
