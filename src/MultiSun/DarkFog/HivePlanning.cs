using System;
using MultiSun.Suns;
using TitanWorlds.Api;
using UnityEngine;

namespace MultiSun.DarkFog;

// Gives every sun its hive traits, counts and orbits, once per generated galaxy and before the game spawns hives from them.
internal static class HivePlanning
{
    // Tests replace it to capture the message; the game's log is not available to them.
    internal static Action<string> LogError = message => Plugin.Log?.LogError(message);
    internal static Func<HiveOrbit[], AstroOrbitData[]> BuildOrbits = Build; // Unity's maths is not available to tests

    internal static void OnFilled()
    {
        OrbitMotion.Reset();
        try
        {
            foreach (var system in SunRegistry.Systems)
                for (var slot = 0; slot < system.Suns.Count; slot++)
                    Plan(system, slot);
        }
        catch (Exception exception)
        {
            LogError($"planning the suns' hives failed: {exception}");
            foreach (var system in SunRegistry.Systems)
                foreach (var sun in system.Suns)
                    ClearHives(sun);
            throw; // the append rolls back and Titan Worlds fails the generation
        }
    }

    private static void Plan(SunSystem system, int slot)
    {
        var sun = system.Suns[slot];
        var hostTraits = NativeTraits.TryGet(system.Host, out var native) ? native : HiveTraits.Of(system.Host);
        if (slot == 0 && hostTraits.MaxCount == 0 && hostTraits.InitialCount == 0)
            Plugin.Log?.LogWarning($"no native hive counts recorded for host {system.Host.id}; its primary gets none");
        var traits = HiveTraits.For(slot == 0, HiveTraits.Of(sun), hostTraits);
        var orbitInputs = new HiveSun(sun.seed, sun.orbitScaler, WideSystems.HiveScale(sun), WideSystems.RoomAu(sun),
            HiveOrbitPlanner.SphereMaxAu(sun.dysonRadius), sun.mass);
        var orbits = HiveOrbitPlanner.Plan(orbitInputs);
        if (orbits == null)
        {
            Plugin.Log?.LogWarning($"sun {sun.id} has no room for hives (room {orbitInputs.RoomAu:F2} AU, sphere {orbitInputs.SphereMaxAu:F2} AU)");
            traits = traits.WithoutHives();
        }
        else
        {
            sun.hiveAstroOrbits = BuildOrbits(orbits);
        }
        traits.ApplyTo(sun);
        OrbitMotion.Register(sun);
    }

    private static void ClearHives(StarData sun)
    {
        sun.initialHiveCount = 0;
        sun.maxHiveCount = 0;
    }

    // The orbit objects the game keeps per hive slot, as StarGen builds them.
    internal static AstroOrbitData[] Build(HiveOrbit[] orbits)
    {
        var result = new AstroOrbitData[orbits.Length];
        for (var i = 0; i < orbits.Length; i++)
        {
            var orbit = orbits[i];
            var data = new AstroOrbitData
            {
                orbitRadius = orbit.Radius,
                orbitInclination = orbit.Inclination,
                orbitLongitude = orbit.Longitude,
                orbitPhase = orbit.Phase,
                orbitalPeriod = orbit.Period,
                orbitRotation = Quaternion.AngleAxis(orbit.Longitude, Vector3.up) * Quaternion.AngleAxis(orbit.Inclination, Vector3.forward)
            };
            data.orbitNormal = Maths.QRotateLF(data.orbitRotation, new VectorLF3(0f, 1f, 0f)).normalized;
            result[i] = data;
        }
        return result;
    }
}
