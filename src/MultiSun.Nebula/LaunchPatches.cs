using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MultiSun.Suns;
using NebulaModel.DataStructures;
using NebulaWorld;
using NebulaWorld.Universe;
using UnityEngine;

namespace MultiSun.Nebula;

// Projectiles of a sun's sphere (see LaunchIds). Host: Nebula's own capture keys by the launching planet's star, which has
// no sphere, so a sun's launches are captured where the game hands them to the sphere. Client: the three Nebula methods
// that read a projectile's planet id read the host planet instead (the sun's id still gives the star position).
[HarmonyPatch]
internal static class LaunchPatches
{
    [ThreadStatic] private static int _planetId; // the planet of the ejector or silo whose update runs on this thread
    [ThreadStatic] private static Vector3 _localPos;

    // Runs launch as if an ejector or silo of the planet were updating on this thread (launches made outside the game's own update).
    internal static void InContext(int planetId, Vector3 localPos, Action launch)
    {
        _planetId = planetId;
        _localPos = localPos;
        try
        {
            launch();
        }
        finally
        {
            _planetId = 0;
        }
    }

    [HarmonyPatch(typeof(EjectorComponent), nameof(EjectorComponent.InternalUpdate))]
    [HarmonyPrefix]
    private static void EjectorStarts(ref EjectorComponent __instance) => _planetId = __instance.planetId;

    [HarmonyPatch(typeof(SiloComponent), nameof(SiloComponent.InternalUpdate))]
    [HarmonyPrefix]
    private static void SiloStarts(ref SiloComponent __instance)
    {
        _planetId = __instance.planetId;
        _localPos = __instance.localPos;
    }

    [HarmonyPatch(typeof(EjectorComponent), nameof(EjectorComponent.InternalUpdate))]
    [HarmonyFinalizer]
    private static void EjectorDone() => _planetId = 0;

    [HarmonyPatch(typeof(SiloComponent), nameof(SiloComponent.InternalUpdate))]
    [HarmonyFinalizer]
    private static void SiloDone() => _planetId = 0;

    [HarmonyPatch(typeof(DysonSwarm), nameof(DysonSwarm.AddBullet))]
    [HarmonyPrefix]
    private static void CaptureBullet(DysonSwarm __instance, SailBullet bullet, int orbitId)
    {
        var shot = bullet;
        Capture(__instance.starData, orbitId, shot.lBegin);
    }

    [HarmonyPatch(typeof(DysonSphere), nameof(DysonSphere.AddDysonRocket))]
    [HarmonyPrefix]
    private static void CaptureRocket(DysonSphere __instance, DysonNode node)
    {
        if (node != null) // a silo with no node to go for adds none
            Capture(__instance.starData, node.layerId << 12 | node.id & 0x0FFF, _localPos);
    }

    // Bullet targets are orbit ids (at most 40) and rocket targets layer << 12 | node, as Nebula's own capture packs them.
    private static void Capture(StarData sun, int target, Vector3 localPos)
    {
        if (_planetId == 0 || !Multiplayer.IsActive || !Multiplayer.Session.IsServer || !SunRegistry.IsSun(sun))
            return;
        var launch = Multiplayer.Session.Launch;
        if (!launch.Snapshots.ContainsKey(sun.index)) // nobody subscribes to this sphere
            return;
        launch.ProjectileBag.Add(new DysonLaunchData.Projectile
        {
            PlanetId = LaunchIds.ForSun(sun, _planetId),
            TargetId = (ushort)target,
            LocalPos = localPos
        });
    }

    // LaunchManager.AddBullet, AddRocket and LaunchProjectile (the factory-loaded check): the planet is the host's. The
    // star position of a bullet's end (planetId / 100 * 100) keeps the sun's id.
    [HarmonyPatch]
    private static class ReceivePatches
    {
        private static IEnumerable<MethodBase> TargetMethods() => PlanetReads.Keys.Select(name =>
            AccessTools.Method(typeof(LaunchManager), name) ?? throw new MissingMethodException(nameof(LaunchManager), name));

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> ReadHostPlanet(IEnumerable<CodeInstruction> code, MethodBase original) =>
            ReplacePlanetReads(code, original, PlanetReads[original.Name]);
    }

    // The methods that read a projectile's planet id, and how many reads each holds (a mismatch means Nebula changed).
    internal static readonly Dictionary<string, int> PlanetReads = new()
    {
        ["AddBullet"] = 2,
        ["AddRocket"] = 4,
        ["LaunchProjectile"] = 2
    };

    internal static List<CodeInstruction> ReplacePlanetReads(IEnumerable<CodeInstruction> code, MethodBase original, int expected)
    {
        var planetId = AccessTools.Field(typeof(DysonLaunchData.Projectile), nameof(DysonLaunchData.Projectile.PlanetId));
        var toHostPlanet = AccessTools.Method(typeof(LaunchIds), nameof(LaunchIds.ToHostPlanet));
        var instructions = new List<CodeInstruction>(code);
        var found = 0;
        for (var i = 0; i < instructions.Count; i++)
        {
            if (!instructions[i].LoadsField(planetId))
                continue;
            if (i + 2 < instructions.Count && instructions[i + 1].LoadsConstant(100) && instructions[i + 2].opcode == OpCodes.Div) // planetId / 100: the star
                continue;
            instructions.Insert(i + 1, new CodeInstruction(OpCodes.Call, toHostPlanet));
            found++;
            i++;
        }
        TranspilerHelpers.RequireCount(found, expected, $"LaunchManager.{original.Name} Projectile.PlanetId reads");
        return instructions;
    }
}
