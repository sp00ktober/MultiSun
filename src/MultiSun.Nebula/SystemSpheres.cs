using System;
using System.Collections.Generic;
using MultiSun.Suns;

namespace MultiSun.Nebula;

// The spheres a peer holds while it is in a system: one per sun (a host star has none), else the star's own.
internal static class SystemSpheres
{
    public static IReadOnlyList<int> StarIndices(StarData star)
    {
        if (star == null)
            return Array.Empty<int>();
        if (!SunRegistry.TryGetSystem(star, out var system))
            return new[] { star.index };
        var list = new List<int>(system.Suns.Count);
        foreach (var sun in system.Suns)
            list.Add(sun.index);
        return list;
    }
}
