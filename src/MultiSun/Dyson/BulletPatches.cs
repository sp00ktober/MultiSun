using System.Collections.Generic;
using HarmonyLib;
using MultiSun.Suns;

namespace MultiSun.Dyson;

// A sun moves (up to about 11% of its orbit radius per minute), the game's spheres assume it does not:
// - an in-flight sail bullet keeps an absolute end point, which becomes a sail position relative to the sun on arrival;
// - a rocket at its node is carried by the layer's rotation only, and its final approach (speed 0.75 x distance + 15)
//   never closes once the sun is faster than 15 units/s, so the rockets would hover off their slot.
// So each tick the end points and the rockets near the sphere follow the sun.
[HarmonyPatch]
internal static class BulletPatches
{
    private const float RocketMargin = 2000f; // the game carries rockets with a layer within 1800 of its radius

    private static readonly Dictionary<int, VectorLF3> LastPositions = new(); // sun index -> position at the last tick

    internal static void Reset() => LastPositions.Clear();

    internal static int Tracked => LastPositions.Count;

    [HarmonyPatch(typeof(GalaxyData), nameof(GalaxyData.GameTick))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Low)] // after the suns have moved
    internal static void Tick(GalaxyData __instance)
    {
        if (__instance != SunRegistry.Galaxy)
            return;
        foreach (var system in SunRegistry.Systems)
        {
            foreach (var sun in system.Suns)
            {
                var position = sun.uPosition;
                if (LastPositions.TryGetValue(sun.index, out var last) && position != last)
                    MoveWithSun(Spheres.Of(sun), position, position - last);
                LastPositions[sun.index] = position;
            }
        }
    }

    // A sphere imported at hostTick (the host's export) onto a sun that stands where it does at its own tick: its bullet ends
    // and rockets move by pos(now) - pos(hostTick), and Last becomes pos(now), so later ticks follow from there.
    internal static void Reanchor(StarData sun, ISunSource source, long exportTick)
    {
        if (!SunRegistry.TryGetSystem(sun, out var system) || system.Host == sun)
            return;
        var positionsAtExport = new VectorLF3[system.Suns.Count];
        source.Positions(system.Host, exportTick, positionsAtExport);
        var now = sun.uPosition;
        var moved = now - positionsAtExport[system.IndexOf(sun)];
        MoveWithSun(Spheres.Of(sun), now, moved);
        LastPositions[sun.index] = now;
        Plugin.Log?.LogInfo($"MultiSun: re-anchored sphere of star {sun.index}: export tick {exportTick}, own tick {GameMain.gameTick}, moved {moved.magnitude:F1}");
    }

    // Moves the sphere's in-flight bullets, and the rockets within reach of its layers, by what the sun moved.
    private static void MoveWithSun(DysonSphere sphere, VectorLF3 sun, VectorLF3 moved)
    {
        if (sphere == null)
            return;
        var swarm = sphere.swarm;
        for (var i = 1; i < swarm.bulletCursor; i++)
            if (swarm.bulletPool[i].id == i)
                swarm.bulletPool[i].uEnd += moved;
        var reach = sphere.maxOrbitRadius + RocketMargin;
        for (var i = 1; i < sphere.rocketCursor; i++)
            if (sphere.rocketPool[i].id == i && (sphere.rocketPool[i].uPos - (sun - moved)).magnitude < reach)
                sphere.rocketPool[i].uPos += moved;
    }
}
