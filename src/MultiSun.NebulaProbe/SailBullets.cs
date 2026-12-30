using System;
using System.Collections.Generic;
using System.Linq;
using MultiSun.Dyson;
using MultiSun.Nebula;
using MultiSun.Suns;
using UnityEngine;
using static MultiSun.NebulaProbe.Numbers;

namespace MultiSun.NebulaProbe;

// Sail bullets, as an ejector's update adds them to a sphere's swarm.
internal static class SailBullets
{
    private const double RingStep = 0.31;

    // The sail bullet from begin to the orbit, ending beside the sun; the caller sets its flight time (maxt) and lBegin.
    internal static SailBullet ToOrbit(DysonSwarm swarm, int orbitId, VectorLF3 center, VectorLF3 begin)
    {
        var orbit = swarm.orbits[orbitId];
        var end = center + VectorLF3.Cross(orbit.up, center - begin).normalized * orbit.radius;
        return new SailBullet
        {
            uBegin = begin,
            uEnd = end,
            uEndVel = VectorLF3.Cross(end - center, orbit.up).normalized * Math.Sqrt(swarm.dysonSphere.gravity / orbit.radius)
        };
    }

    // Count sails that start on a ring around the sun and are absorbed by the swarm at once.
    internal static void AddRing(DysonSwarm swarm, int orbitId, VectorLF3 center, double radius, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var around = center + new VectorLF3(Math.Cos(i * RingStep) * radius, 0.0, Math.Sin(i * RingStep) * radius);
            var bullet = ToOrbit(swarm, orbitId, center, around);
            bullet.maxt = 0.2f;
            swarm.AddBullet(bullet, orbitId);
        }
    }

    // The bullets in flight.
    internal static IEnumerable<SailBullet> InFlight(DysonSwarm swarm)
    {
        for (var i = 1; i < (swarm?.bulletCursor ?? 0); i++)
        {
            if (swarm.bulletPool[i].id == i)
            {
                yield return swarm.bulletPool[i];
            }
        }
    }

    // A sphere of every sun with an orbit each, and sails in them.
    internal static string Rig()
    {
        var system = BirthSystem.Get();
        Spheres.CreateAll(system);
        for (var slot = 0; slot < system.Suns.Count; slot++)
        {
            var sun = system.Suns[slot];
            var sphere = Spheres.Of(sun);
            var swarm = sphere.swarm;
            var radius = Math.Max(sphere.minOrbitRadius, 1f) * (1.5f + slot);
            var orbit = swarm.NewOrbit(radius, Quaternion.Euler(10f * slot, 0f, 0f));
            AddRing(swarm, orbit, sun.uPosition, radius, 200);
            var layer = sphere.layersIdBased[1];
            layer.NewDysonNode(1, new Vector3(0f, 1f, 0f) * layer.orbitRadius); // a node for rockets to go to
        }
        return $"{system.Suns.Count} spheres";
    }

    // Sail bullets from the surface of a planet no peer has loaded (Nebula skips launches from planets a client simulates
    // itself) to the orbit of the sun at slot.
    internal static string Launch(int slot, int orbit, int count)
    {
        var sun = BirthSystem.Get().Suns[slot];
        return LaunchTo(sun, Spheres.Of(sun).swarm, orbit, count);
    }

    // The same to an ordinary star's sphere (made if need be), to compare the bullets' ends with a sun's.
    internal static string LaunchPlain(int count)
    {
        var star = PlainStar();
        var sphere = GameMain.data.CreateDysonSphere(star.index);
        var orbit = Enumerable.Range(1, sphere.swarm.orbitCursor - 1).FirstOrDefault(i => sphere.swarm.orbits[i].id == i);
        if (orbit == 0)
        {
            orbit = sphere.swarm.NewOrbit(Math.Max(sphere.minOrbitRadius, 1f) * 2f, Quaternion.identity);
        }
        return count == 0 ? $"sphere of star {star.index}" : LaunchTo(star, sphere.swarm, orbit, count);
    }

    // The ordinary star both peers use for the comparison.
    private static StarData PlainStar()
    {
        var galaxy = GameMain.galaxy;
        return galaxy.stars.First(star => !SunRegistry.TryGetSystem(star, out _) && star.index != galaxy.birthStarId - 1);
    }

    private static string LaunchTo(StarData star, DysonSwarm swarm, int orbit, int count)
    {
        var planet = BirthSystem.Get().Host.planets.First(p => p.type != EPlanetType.Gas && p.id != GameMain.galaxy.birthPlanetId);
        var astro = GameMain.galaxy.astrosData[planet.id];
        var local = new Vector3(0f, planet.realRadius, 0f);
        for (var i = 0; i < count; i++)
        {
            var begin = astro.uPos + Maths.QRotateLF(astro.uRot, local);
            var bullet = ToOrbit(swarm, orbit, star.uPosition, begin);
            bullet.lBegin = local;
            bullet.maxt = (float)((bullet.uEnd - begin).magnitude / 4000.0);
            LaunchPatches.InContext(planet.id, local, () => swarm.AddBullet(bullet, orbit));
        }
        return $"{count} sails to star {star.index}";
    }

    // Each in-flight bullet as "progress:distance of its end from the star:tick of its launch" (progress is t / maxt), to relate
    // the drift to the bullet's age.
    internal static string Detail(DysonSwarm swarm, VectorLF3 center) =>
        string.Join(" ", InFlight(swarm).Select(bullet => $"{TwoDecimals(bullet.t / Math.Max(bullet.maxt, 0.001f))}:{OneDecimal((bullet.uEnd - center).magnitude)}:{LaunchTick(bullet)}"));

    private static long LaunchTick(SailBullet bullet) => GameMain.gameTick - (long)Math.Round(bullet.t * 60.0);

    // In-flight sail bullets as "count" and the closest and furthest end point from the sun, in units.
    internal static string Summary(DysonSwarm swarm, VectorLF3 center)
    {
        var ends = InFlight(swarm).Select(bullet => (bullet.uEnd - center).magnitude).ToList();
        return ends.Count == 0 ? "0" : $"{ends.Count}[{OneDecimal(ends.Min())}..{OneDecimal(ends.Max())}]";
    }

    // In-flight sail bullets that are not drawn where they end (a swarm the tick takes for undrawn leaves its ends at the origin).
    internal static int Undrawn(DysonSwarm swarm) => InFlight(swarm).Count(bullet =>
    {
        var end = Maths.QInvRotateLF(GameMain.data.relativeRot, bullet.uEnd - GameMain.data.relativePos);
        return bullet.t > 0 && (end - (VectorLF3)bullet.rEnd).magnitude > 100; // the sun and the planet move between ticks
    });
}
