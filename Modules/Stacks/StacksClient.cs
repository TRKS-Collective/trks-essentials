using System;
using System.Linq;
using TrksCore.Internal.Window;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;

namespace TrksEssentials.Modules.Stacks;

/// <summary>
/// Client part: keeps the sizes equal to the server and opens the window. Only for players who installed the mod. It also works on servers
/// that still have TRKS Stacks 0.3.0.
/// </summary>
public class StacksClient : IDisposable
{
    // The name from TRKS Stacks, so a key that a player chose there stays.
    private const string HotkeyCode = "trksstacks-window";
    /// <summary>Used until TRKS Stacks 0.2.5 with Ctrl+K as default, which another mod uses too.</summary>
    private const string OldHotkeyCode = "trksstacks";

    private readonly ICoreClientAPI api;
    private readonly ILogger logger;
    private IClientNetworkChannel? channel;
    private StackSizeRules? feature;
    private StacksDialog? dialog;

    public StacksClient(ICoreClientAPI api, ILogger logger)
    {
        this.api = api;
        this.logger = logger;
    }

    /// <summary>Call in StartClientSide.</summary>
    public void Start()
    {
        // The old mod on this computer does the same. Two of them cannot share one channel and one key.
        if (api.ModLoader.IsModEnabled(OldStacksMod.ModId)) return;

        channel = api.Network.RegisterChannel(StacksNetwork.ChannelName);
        foreach (var type in StacksNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<SettingsMessage>(OnSettings);
        channel.SetMessageHandler<ChangeReply>(reply => dialog?.ShowReply(reply));
        channel.SetMessageHandler<OpenWindow>(_ => dialog?.TryOpen());

        api.Event.LevelFinalize += () =>
        {
            if (channel.Connected) channel.SendPacket(new OpenRequest());
        };

        TrksWindow.AddButton(api, TrksEssentialsModSystem.LangDomain, () => StacksText.Local("title"), () => StacksText.Local("about"), () => ToggleDialog(), () => dialog != null);

        KeepChosenKey();
        api.Input.RegisterHotKey(HotkeyCode, StacksText.Local("hotkey"), GlKeys.L, HotkeyType.GUIOrOtherControls, ctrlPressed: true, shiftPressed: true);
        api.Input.SetHotKeyHandler(HotkeyCode, _ => ToggleDialog());
        api.Event.KeyDown += OnKeyDown;
    }

    public void Dispose() => dialog?.Dispose();

    private void OnSettings(SettingsMessage message)
    {
        if (message.OriginalBlockSizes != null && message.OriginalItemSizes != null)
        {
            feature = new StackSizeRules(api.World, logger, message.OriginalBlockSizes, message.OriginalItemSizes);
        }
        if (feature == null) return;

        var config = new StacksConfig { Multiplier = message.Multiplier };
        foreach (var (code, size) in message.Codes.Zip(message.Sizes)) config.StackSizes[code] = size;
        feature.Apply(config);

        dialog ??= new StacksDialog(api, feature, request => channel!.SendPacket(request), HotkeyCode);
        dialog.ShowSettings(config, message.ReadOnlyReason);
    }

    /// <summary>A key the player chose in an older version stays. Only the old default is replaced.</summary>
    private static void KeepChosenKey()
    {
        if (ClientSettings.KeyMapping.ContainsKey(HotkeyCode)) return;
        if (!ClientSettings.KeyMapping.TryGetValue(OldHotkeyCode, out var chosen)) return;
        bool isOldDefault = chosen is { KeyCode: (int)GlKeys.K, Ctrl: true, Alt: false, Shift: false };
        if (!isOldDefault) ClientSettings.Inst.SetKeyMapping(HotkeyCode, chosen.Clone());
    }

    /// <summary>Runs before all hotkeys, so the window also opens when another mod uses the same key.</summary>
    private void OnKeyDown(KeyEvent key)
    {
        var hotkey = api.Input.GetHotKeyByCode(HotkeyCode);
        if (hotkey == null || !hotkey.DidPress(key, api.World, api.World.Player, allowCharacterControls: true)) return;

        // Not while the player chooses a new key in the settings or types a letter into a text field.
        var windows = api.Gui.OpenedGuis;
        if (windows.Exists(window => window.CaptureAllInputs())) return;
        bool isLetter = !hotkey.CurrentMapping.Ctrl && !hotkey.CurrentMapping.Alt;
        if (isLetter && windows.Exists(window => window.Focused && (window is HudDialogChat || window.Composers.Values.Any(composer => composer.CurrentTabIndexElement is GuiElementEditableTextBase)))) return;

        key.Handled = ToggleDialog();
    }

    /// <summary>False leaves the key to others, on servers without this mod.</summary>
    private bool ToggleDialog()
    {
        if (channel is not { Connected: true }) return false;
        if (dialog == null) api.TriggerIngameError(this, "trksessentials-stacks-notready", StacksText.Local("error-notready"));
        else dialog.Toggle();
        return true;
    }
}
