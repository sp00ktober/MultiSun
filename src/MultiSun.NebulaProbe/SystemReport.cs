using System.Collections.Generic;
using System.Linq;
using System.Text;
using MultiSun.Dyson;
using MultiSun.Stars;
using MultiSun.Suns;
using static MultiSun.NebulaProbe.Numbers;

namespace MultiSun.NebulaProbe;

// What the scenarios compare between peers: one line per fact, in a fixed order, so two peers' reports compare line by line.
internal static class SystemReport
{
    private const long FixedTick = 1000000; // where the peers' sun positions are compared

    // The suns, spheres, hives, silo targets and ejector orbits of the birth system.
    internal static string Report()
    {
        var system = BirthSystem.Get();
        if (system == null)
        {
            return "no system";
        }
        var text = new StringBuilder();
        text.Append($"system host={system.Host.id} suns={string.Join(",", system.Suns.Select(sun => sun.index))}\n");
        var expected = new VectorLF3[system.Suns.Count];
        StarsFeature.Source.Positions(system.Host, FixedTick, expected);
        text.Append($"host {system.Host.index} sphere={YesNo(Spheres.Of(system.Host) != null)} hives={BirthSystem.Hives(system.Host)}\n");
        var now = new VectorLF3[system.Suns.Count];
        StarsFeature.Source.Positions(system.Host, GameMain.gameTick, now);
        foreach (var sun in system.Suns)
        {
            var slot = system.IndexOf(sun);
            text.Append(SunLine(sun, now[slot]));
            text.Append($"detail {sun.index} {SailBullets.Detail(Spheres.Of(sun)?.swarm, sun.uPosition)}\n");
            if (SphereExports.Ticks.TryGetValue(sun.index, out var exported))
            {
                text.Append($"export {sun.index} {exported}\n");
            }
            text.Append($"at {FixedTick} {sun.index} {OneDecimal(expected[slot].x)},{OneDecimal(expected[slot].y)},{OneDecimal(expected[slot].z)}\n");
        }
        foreach (var sphere in GameMain.data.dysonSpheres.Where(sphere => sphere != null && !SunRegistry.TryGetSystem(sphere.starData, out _)))
        {
            var star = sphere.starData;
            text.Append($"plain {star.index} bullets={SailBullets.Summary(sphere.swarm, star.uPosition)} radii={Radii(sphere.swarm)}\n");
            text.Append($"detail {star.index} {SailBullets.Detail(sphere.swarm, star.uPosition)}\n");
        }
        foreach (var (planetId, siloId, slot) in SiloTargets.All())
        {
            text.Append($"silo {planetId} {siloId} slot={slot}\n");
        }
        foreach (var factory in GameMain.data.factories.Where(factory => factory?.factorySystem != null))
        {
            var factorySystem = factory.factorySystem;
            for (var i = 1; i < factorySystem.ejectorCursor; i++)
            {
                if (factorySystem.ejectorPool[i].id == i)
                {
                    text.Append($"ejector {factory.planetId} {i} code={factorySystem.ejectorPool[i].orbitId}\n");
                }
            }
        }
        text.Append($"tick {GameMain.gameTick}\n");
        return text.ToString();
    }

    // What each sun's sphere holds, as peers must agree on it: one line per sun.
    internal static string Shape()
    {
        var text = new StringBuilder();
        foreach (var sun in BirthSystem.Get().Suns)
        {
            var sphere = Spheres.Of(sun);
            var layers = Enumerable.Range(1, 10).Select(i => sphere?.layersIdBased[i]).Where(layer => layer != null).ToList();
            var built = layers.Sum(layer => Enumerable.Range(1, layer.nodeCursor - 1).Count(i => layer.nodePool[i]?.id == i && layer.nodePool[i].sp >= layer.nodePool[i].spMax));
            var cells = layers.Sum(layer => Enumerable.Range(1, layer.shellCursor - 1).Where(i => layer.shellPool[i]?.id == i).Sum(i => layer.shellPool[i].cellPoint));
            text.Append($"shape {sun.index} layers={layers.Count} nodes={layers.Sum(layer => layer.nodeCount)} built={built} frames={layers.Sum(layer => layer.frameCount)} " +
                        $"shells={layers.Sum(layer => layer.shellCount)} cells={cells} sails={sphere?.swarm.sailCount ?? 0}\n");
        }
        return text.ToString();
    }

    private static string SunLine(StarData sun, VectorLF3 expected)
    {
        var sphere = Spheres.Of(sun);
        var swarm = sphere?.swarm;
        var orbits = swarm == null ? 0 : Orbits(swarm).Count(orbit => orbit.enabled);
        return $"sun {sun.index} sphere={YesNo(sphere != null)} orbits={orbits} radii={Radii(swarm)} layers={sphere?.layerCount ?? 0} " +
               $"sails={swarm?.sailCount ?? 0} rockets={sphere?.rocketCount ?? 0} bullets={SailBullets.Summary(swarm, sun.uPosition)} undrawn={SailBullets.Undrawn(swarm)} " +
               $"hives={BirthSystem.Hives(sun)} pos={OneDecimal(sun.uPosition.x)},{OneDecimal(sun.uPosition.y)},{OneDecimal(sun.uPosition.z)} " +
               $"drift={OneDecimal((sun.uPosition - expected).magnitude)}\n";
    }

    private static string YesNo(bool yes) => yes ? "yes" : "no";

    private static IEnumerable<SailOrbit> Orbits(DysonSwarm swarm)
    {
        for (var i = 1; i < swarm.orbitCursor; i++)
        {
            if (swarm.orbits[i].id == i)
            {
                yield return swarm.orbits[i];
            }
        }
    }

    private static string Radii(DysonSwarm swarm) => swarm == null ? "" : string.Join(",", Orbits(swarm).Select(orbit => OneDecimal(orbit.radius)));
}
