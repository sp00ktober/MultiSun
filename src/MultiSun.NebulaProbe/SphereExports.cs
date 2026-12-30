using System.Collections.Generic;
using HarmonyLib;
using MultiSun.Nebula;

namespace MultiSun.NebulaProbe;

// The host's tick of each sun's sphere this client received last: a sail launched before it came with the sphere.
[HarmonyPatch(typeof(SphereLoading), nameof(SphereLoading.ExpectTick))]
internal static class SphereExports
{
    internal static readonly Dictionary<int, long> Ticks = new();

    [HarmonyPostfix]
    private static void Keep(int starIndex, long tick) => Ticks[starIndex] = tick;
}
