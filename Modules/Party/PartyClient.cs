using System;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;

namespace TrksEssentials.Modules.Party;

/// <summary>Client part: the party window and the key that opens it.</summary>
public class PartyClient : IDisposable
{
    // Up to 0.4.2 the code was "trksessentials-party". The game saves changed keys under it, and an old P would never work.
    private const string HotkeyCode = "trksessentials-partywindow";

    private readonly ICoreClientAPI api;
    private IClientNetworkChannel? channel;
    private PartyDialog? dialog;

    public PartyClient(ICoreClientAPI api)
    {
        this.api = api;
    }

    public static string Text(string key, params object[] args) => Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{key}", args);

    public void Start()
    {
        channel = api.Network.RegisterChannel(PartyNetwork.ChannelName);
        foreach (var type in PartyNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<PartyState>(OnState);
        channel.SetMessageHandler<PartyReply>(reply => dialog?.ShowReply(reply));

        // Not P alone: the game uses it for visors and the night vision device.
        api.Input.RegisterHotKey(HotkeyCode, Text("party-hotkey"), GlKeys.P, HotkeyType.GUIOrOtherControls, ctrlPressed: true);
        api.Input.SetHotKeyHandler(HotkeyCode, OnHotkey);

        // The game gives a key to the first hotkey that takes it, and some take every press. This event comes before all of them.
        api.Event.KeyDown += OnKeyDown;
    }

    public void Dispose() => dialog?.Dispose();

    private void OnKeyDown(KeyEvent key)
    {
        var hotkey = api.Input.GetHotKeyByCode(HotkeyCode);
        if (hotkey == null || !hotkey.DidPress(key, api.World, api.World.Player, allowCharacterControls: true)) return;

        // Not while the player chooses a new key in the settings or types a letter into a text field.
        var windows = api.Gui.OpenedGuis;
        if (windows.Exists(window => window.CaptureAllInputs())) return;
        bool isLetter = !hotkey.CurrentMapping.Ctrl && !hotkey.CurrentMapping.Alt;
        if (isLetter && windows.Exists(window => window.Focused && (window is HudDialogChat || window.Composers.Values.Any(composer => composer.CurrentTabIndexElement is GuiElementEditableTextBase)))) return;

        key.Handled = OnHotkey(hotkey.CurrentMapping);
    }

    private bool OnHotkey(KeyCombination keys)
    {
        if (channel is not { Connected: true }) return false; // The server does not have the mod or switched the module off.
        if (dialog?.IsOpened() == true) dialog.TryClose();
        else channel.SendPacket(new PartyRequest { Action = PartyAction.Open });
        return true;
    }

    private void OnState(PartyState state)
    {
        dialog ??= new PartyDialog(api, request => channel!.SendPacket(request));
        dialog.Show(state);
    }
}
