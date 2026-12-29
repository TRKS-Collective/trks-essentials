using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace TrksEssentials.Modules.Party;

/// <summary>Client part: the party window and the key that opens it.</summary>
public class PartyClient : IDisposable
{
    private const string HotkeyCode = "trksessentials-party";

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

        // Not P alone: the game uses it for visors and the night vision device, and they take every press.
        api.Input.RegisterHotKey(HotkeyCode, Text("party-hotkey"), GlKeys.P, HotkeyType.GUIOrOtherControls, ctrlPressed: true);
        api.Input.SetHotKeyHandler(HotkeyCode, OnHotkey);
    }

    public void Dispose() => dialog?.Dispose();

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
