using System;
using System.Reflection;
using HarmonyLib;
using MultiSun.Suns;
using NebulaAPI;
using NebulaAPI.Networking;
using NebulaAPI.Packets;
using NebulaModel.Networking;
using NebulaModel.Packets.Universe;

namespace MultiSun.Nebula;

// A sphere a client imports holds bullet ends relative to the host's sun at the host's tick, and the client's sun is at
// its own tick (BulletPatches.Reanchor). So the host sends its tick on the same connection, ahead of each sun's sphere.
[HarmonyPatch]
internal static class SphereTick
{
    // NebulaNetwork is not referenced: the processor is found by name, and a rename fails loudly at start.
    private static MethodBase TargetMethod()
    {
        const string ProcessorName = "NebulaNetwork.PacketProcessors.Universe.DysonSphereRequestProcessor";
        var type = NebulaTypes.Find("NebulaNetwork", ProcessorName);
        return AccessTools.Method(type, "ProcessPacket", new[] { typeof(DysonSphereLoadRequest), typeof(NebulaConnection) })
            ?? throw new MissingMethodException(ProcessorName, "ProcessPacket");
    }

    [HarmonyPrefix]
    private static void Send(DysonSphereLoadRequest packet, NebulaConnection conn)
    {
        if (!NebulaModAPI.IsMultiplayerActive || NebulaModAPI.MultiplayerSession.IsClient
            || packet.Event is not (DysonSphereRequestEvent.Load or DysonSphereRequestEvent.Query)
            || !SunRegistry.IsSun(StarLookup.StarAt(GameMain.galaxy, packet.StarIndex)))
            return;
        conn.SendPacket(new SphereTickPacket { StarIndex = packet.StarIndex, Tick = GameMain.gameTick });
    }
}

[RegisterPacketProcessor]
internal class SphereTickProcessor : BasePacketProcessor<SphereTickPacket>
{
    public override void ProcessPacket(SphereTickPacket packet, INebulaConnection connection)
    {
        if (!IsHost)
            SphereLoading.ExpectTick(packet.StarIndex, packet.Tick);
    }
}
