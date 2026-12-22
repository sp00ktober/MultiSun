using System;
using System.Collections.Generic;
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

    // A site names its type, so one a Nebula rename removes fails alone (Resolve) and does not keep the others from installing.
    internal readonly struct Site
    {
        public Site(string assembly, string type, string method, Func<Type, PatchedMethod> make)
        {
            Assembly = assembly;
            Type = type;
            Method = method;
            Make = make;
        }

        public string Assembly { get; }
        public string Type { get; }
        public string Method { get; }
        public Func<Type, PatchedMethod> Make { get; }
    }

    internal static readonly Site[] Sites =
    {
        // The player's system's hives: dfHives[star] -> the system's hives.
        Walks(PatcherAssembly, DynamicPatches + "PlayerAction_Combat_Patch", "ActivateNearbyEnemyHive"),
        Walks(NetworkAssembly, "NebulaNetwork.PacketProcessors.Planet.FactoryLoadRequestProcessor", "OnPlanetFactoryLoad"),
        Processor("NebulaNetwork.PacketProcessors.Players.PlayerUpdateLocalStarIdProcessor", typeof(PlayerUpdateLocalStarId), new HiveReads { FirstOf = 1, Next = 1 }),
        // The hive's siblings are the hives of its system (the first one comes from the game's getter).
        Processor("NebulaNetwork.PacketProcessors.Combat.DFRelay.DFRelayLeaveBaseProcessor", typeof(DFRelayLeaveBasePacket), new HiveReads { Next = 1 }),
        // "The player is in the hive's system": the hive's star id is its system's id.
        SystemId(PatcherAssembly, DynamicPatches + "EnemyDFHiveSystem_Patch", "SensorLogic_Prefix"),
        SystemId(PatcherAssembly, DynamicPatches + "DFSTurretComponent_Patch", "TargetIsInRange_Prefix"),
        SystemId(PatcherAssembly, DynamicPatches + "DFSTurretComponent_Patch", "SearchTarget"),
        SystemId(PatcherAssembly, DynamicPatches + "EnemyUnitComponent_Patch", "PlayerSearchLogic"),
        SystemId(PatcherAssembly, "NebulaPatcher.Patches.Transpilers.EnemyDFHiveSystem_Transpiler", "LaunchCondition"),
        SystemId(WorldAssembly, "NebulaWorld.Combat.EnemyManager", "BroadcastHiveStatusPackets"),
        // The planets a hive sends its seed to are the host's.
        new Site(PatcherAssembly, DynamicPatches + "DFTinderComponent_Patch", "DispatchFromHive_Prefix",
            type => new PatchedMethod(type, "DispatchFromHive_Prefix", new HiveReads { Planets = 1 })),
    };

    private static Site Walks(string assembly, string type, string method) => new(assembly, type, method, found => WalksHives(found, method));

    private static Site SystemId(string assembly, string type, string method) =>
        new(assembly, type, method, found => new PatchedMethod(found, method, new HiveReads { SystemId = 1 }));

    // The processor's own ProcessPacket (the one that takes Nebula's connection class), not the interface's.
    private static Site Processor(string type, Type packet, HiveReads edits) =>
        new(NetworkAssembly, type, "ProcessPacket", found => new PatchedMethod(found, "ProcessPacket", edits, new[] { packet, typeof(NebulaConnection) }));

    // The sites whose type is found; each one that is not is reported to failed.
    internal static List<PatchedMethod> Resolve(IEnumerable<Site> sites, Action<string> failed)
    {
        var found = new List<PatchedMethod>();
        foreach (var site in sites)
        {
            try
            {
                found.Add(site.Make(NebulaTypes.Find(site.Assembly, site.Type)));
            }
            catch (Exception exception)
            {
                failed($"MultiSun: Nebula site {site.Type}.{site.Method} not patched: {exception.Message}");
            }
        }
        return found;
    }

    internal static List<PatchedMethod> Methods => Resolve(Sites, message => throw new TypeLoadException(message));

    internal static void Install(Harmony harmony) => SystemHivePatches.Install(harmony, Resolve(Sites, Plugin.Log.LogError));
}
