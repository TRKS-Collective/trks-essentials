using System.Collections.Generic;
using ProtoBuf;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace TrksEssentials.Shared;

/// <summary>Client to server, once after joining: "I have the mod."</summary>
[ProtoContract]
public class ClientHello
{
}

/// <summary>Knows which online players installed the mod, so commands can offer the others something that works without it.</summary>
public class ClientPresence
{
    private const string ChannelName = "trksessentials-client";

    private readonly HashSet<string> playersWithMod = new();

    public ClientPresence(ICoreServerAPI api)
    {
        api.Network.RegisterChannel(ChannelName)
            .RegisterMessageType<ClientHello>()
            .SetMessageHandler<ClientHello>((player, _) => playersWithMod.Add(player.PlayerUID));
        api.Event.PlayerDisconnect += player => playersWithMod.Remove(player.PlayerUID);
    }

    public bool HasMod(IPlayer player) => playersWithMod.Contains(player.PlayerUID);

    /// <summary>Client part. Call in StartClientSide.</summary>
    public static void Announce(ICoreClientAPI api)
    {
        var channel = api.Network.RegisterChannel(ChannelName).RegisterMessageType<ClientHello>();
        api.Event.LevelFinalize += () =>
        {
            if (channel.Connected) channel.SendPacket(new ClientHello());
        };
    }
}
