using System;
using HarmonyLib;
using MultiSun.DarkFog;
using NebulaModel.Networking;
using NebulaModel.Packets.Combat.DFRelay;
using NebulaModel.Packets.Players;
using static MultiSun.DarkFog.SystemHivePatches;

namespace MultiSun.Nebula;

// Nebula's copies of the "hive's star is the system" reads, rewritten like the game's own
// (SystemHivePatches). Nebula's Combat.Players hold the id of each player's local star, which is a system's host.
internal static class NebulaSites
{
    private const string PatcherAssembly = "NebulaPatcher", NetworkAssembly = "NebulaNetwork", WorldAssembly = "NebulaWorld";
    private const string DynamicPatches = "NebulaPatcher.Patches.Dynamic.";

    internal static readonly PatchedMethod[] Methods =
    {
        // The player's system's hives: dfHives[star] -> the system's hives.
        WalksHives(NebulaTypes.Find(PatcherAssembly, DynamicPatches + "PlayerAction_Combat_Patch"), "ActivateNearbyEnemyHive"),
        WalksHives(NebulaTypes.Find(NetworkAssembly, "NebulaNetwork.PacketProcessors.Planet.FactoryLoadRequestProcessor"), "OnPlanetFactoryLoad"),
        PacketProcessor(NebulaTypes.Find(NetworkAssembly, "NebulaNetwork.PacketProcessors.Players.PlayerUpdateLocalStarIdProcessor"), typeof(PlayerUpdateLocalStarId), new HiveReads { FirstOf = 1, Next = 1 }),
        // The hive's siblings are the hives of its system (the first one comes from the game's getter).
        PacketProcessor(NebulaTypes.Find(NetworkAssembly, "NebulaNetwork.PacketProcessors.Combat.DFRelay.DFRelayLeaveBaseProcessor"), typeof(DFRelayLeaveBasePacket), new HiveReads { Next = 1 }),
        // "The player is in the hive's system": the hive's star id is its system's id.
        ReadsSystemId(NebulaTypes.Find(PatcherAssembly, DynamicPatches + "EnemyDFHiveSystem_Patch"), "SensorLogic_Prefix"),
        ReadsSystemId(NebulaTypes.Find(PatcherAssembly, DynamicPatches + "DFSTurretComponent_Patch"), "TargetIsInRange_Prefix"),
        ReadsSystemId(NebulaTypes.Find(PatcherAssembly, DynamicPatches + "DFSTurretComponent_Patch"), "SearchTarget"),
        ReadsSystemId(NebulaTypes.Find(PatcherAssembly, DynamicPatches + "EnemyUnitComponent_Patch"), "PlayerSearchLogic"),
        ReadsSystemId(NebulaTypes.Find(PatcherAssembly, "NebulaPatcher.Patches.Transpilers.EnemyDFHiveSystem_Transpiler"), "LaunchCondition"),
        ReadsSystemId(NebulaTypes.Find(WorldAssembly, "NebulaWorld.Combat.EnemyManager"), "BroadcastHiveStatusPackets"),
        // The planets a hive sends its seed to are the host's.
        new PatchedMethod(NebulaTypes.Find(PatcherAssembly, DynamicPatches + "DFTinderComponent_Patch"), "DispatchFromHive_Prefix", new HiveReads { Planets = 1 }),
    };

    // The processor's own ProcessPacket (the one that takes Nebula's connection class), not the interface's.
    private static PatchedMethod PacketProcessor(Type type, Type packet, HiveReads edits) =>
        new(type, "ProcessPacket", edits, new[] { packet, typeof(NebulaConnection) });

    private static PatchedMethod ReadsSystemId(Type type, string method) => new(type, method, new HiveReads { SystemId = 1 });

    internal static void Install(Harmony harmony) => SystemHivePatches.Install(harmony, Methods);
}
