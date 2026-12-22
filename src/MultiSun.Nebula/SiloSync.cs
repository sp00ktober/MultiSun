using MultiSun.Dyson;
using NebulaAPI;
using NebulaAPI.Networking;
using NebulaAPI.Packets;

namespace MultiSun.Nebula;

// Silo targets (SiloTargets) are the core's own store, kept beside the save and not in any data Nebula sends a joining
// client, so a client asks the host for the whole store when its star loads (after the client's game has started, which
// resets the store); the answer replaces the client's store. Changes travel as our packet: a client's to the host, which passes it on, and the host's to every client.
internal static class SiloSync
{
    internal static void Install()
    {
        SiloTargets.Changed += SendChange;
        NebulaModAPI.OnStarLoadRequest += RequestAll;
    }

    private static void SendChange(int planetId, int siloId, int slot)
    {
        if (NebulaModAPI.IsMultiplayerActive)
            NebulaModAPI.MultiplayerSession.Network.SendPacket(SiloTargetPacket.Of(new[] { (planetId, siloId, slot) }));
    }

    private static void RequestAll(int starIndex)
    {
        if (NebulaModAPI.IsMultiplayerActive && NebulaModAPI.MultiplayerSession.IsClient)
            NebulaModAPI.MultiplayerSession.Network.SendPacket(new SiloTargetPacket { Request = true });
    }

    // Applies a packet without raising Changed, so it is not sent back.
    internal static void Apply(SiloTargetPacket packet)
    {
        if (packet.Full)
        {
            SiloTargets.ReplaceSilently(packet.Entries());
            return;
        }
        foreach (var (planetId, siloId, slot) in packet.Entries())
            SiloTargets.SetSilently(planetId, siloId, slot);
    }

    internal static void Handle(SiloTargetPacket packet, INebulaConnection sender, bool isServer)
    {
        if (packet.Request)
        {
            if (isServer)
                sender.SendPacket(SiloTargetPacket.Of(SiloTargets.All(), full: true));
            return;
        }
        Apply(packet);
        if (isServer)
            NebulaModAPI.MultiplayerSession.Network.SendPacketExclude(packet, sender);
    }
}

[RegisterPacketProcessor]
internal class SiloTargetProcessor : BasePacketProcessor<SiloTargetPacket>
{
    public override void ProcessPacket(SiloTargetPacket packet, INebulaConnection connection) => SiloSync.Handle(packet, connection, IsHost);
}
