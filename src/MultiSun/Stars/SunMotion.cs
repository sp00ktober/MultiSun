using System.Collections.Generic;
using MultiSun.Suns;
using UnityEngine;

namespace MultiSun.Stars;

// Writes each sun's position and astro slot from the source, a pure function of the tick.
internal static class SunMotion
{
    private sealed class Track
    {
        public VectorLF3[] Now, Next;
        public long Tick = long.MinValue;
    }

    private static readonly Dictionary<int, Track> Tracks = new();

    internal static void Reset() => Tracks.Clear();

    // Sets every sun of the registry's galaxy to its place at tick (slot: tick -> uPos, tick + 1 -> uPosNext).
    internal static void Update(ISunSource source, GalaxyData galaxy, long tick)
    {
        if (galaxy == null || galaxy != SunRegistry.Galaxy || tick < 0)
            return;
        foreach (var system in SunRegistry.Systems)
        {
            if (!Tracks.TryGetValue(system.Host.id, out var track))
                Tracks[system.Host.id] = track = new Track { Now = new VectorLF3[system.Suns.Count], Next = new VectorLF3[system.Suns.Count] };
            if (track.Tick == tick)
                continue;
            if (track.Tick == tick - 1)
            {
                (track.Now, track.Next) = (track.Next, track.Now);
                source.Positions(system.Host, tick + 1, track.Next);
            }
            else
            {
                source.Positions(system.Host, tick, track.Now);
                source.Positions(system.Host, tick + 1, track.Next);
            }
            track.Tick = tick;
            for (var slot = 0; slot < system.Suns.Count; slot++)
                WriteAstro(galaxy.astrosData, system.Suns[slot], track.Now[slot], track.Next[slot]);
        }
    }

    // As UpdateRuntimePose writes a planet's slot; the velocity is the difference of the two positions.
    internal static void WriteAstro(AstroData[] astros, StarData sun, VectorLF3 now, VectorLF3 next)
    {
        sun.uPosition = now;
        ref var astro = ref astros[sun.astroId];
        astro.id = sun.astroId;
        astro.type = EAstroType.Star;
        astro.uPos = now;
        astro.uPosNext = next;
        astro.uRot = astro.uRotNext = Quaternion.identity;
        astro.uRadius = sun.physicsRadius;
    }
}
