using System;
using System.Collections.Generic;

namespace MultiSun.Suns;

// A system whose suns are real galaxy stars: the host stays at the barycenter and owns the planets, without light, body
// or sphere; each sun has its own light, sphere and hives.
public sealed class SunSystem
{
    public SunSystem(StarData host, IReadOnlyList<StarData> suns)
    {
        if (suns.Count is < 2 or > SunRegistry.MaxSuns)
            throw new ArgumentException($"{suns.Count} suns; 2 to {SunRegistry.MaxSuns} fit");
        Host = host;
        Suns = suns;
    }

    public StarData Host { get; }

    // Galaxy stars appended after the generated ones, in the source's member order; Suns[0] is the primary.
    public IReadOnlyList<StarData> Suns { get; }

    // The sun's position in Suns, or -1.
    public int IndexOf(StarData star)
    {
        for (var i = 0; i < Suns.Count; i++)
            if (Suns[i] == star)
                return i;
        return -1;
    }
}
