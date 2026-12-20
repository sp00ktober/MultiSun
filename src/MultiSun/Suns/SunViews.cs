using System;
using System.Collections.Generic;

namespace MultiSun.Suns;

// The suns of a point's system, brightest first. A pure function of the suns' current positions, which Stars writes at
// the start of each tick, so it may be called from worker threads afterwards.
public static class SunViews
{
    public static int Get(PlanetData planet, SunView[] views) => Get(planet.star, planet.uPosition, views);

    // star: the system's host or any of its suns, or an ordinary star; into needs SunRegistry.MaxSuns entries.
    public static int Get(StarData star, VectorLF3 point, SunView[] views)
    {
        if (TestOverrides.SunViews != null)
            return TestOverrides.SunViews(star, point, views);
        if (!SunRegistry.TryGetSystem(star, out var system))
        {
            views[0] = ViewOf(star, point, 1f);
            return 1;
        }
        var count = system.Suns.Count;
        for (var i = 0; i < count; i++)
            views[i] = ViewOf(system.Suns[i], point, 0f);
        Array.Sort(views, 0, count, BrightestFirst);
        var brightestFlux = views[0].Flux;
        for (var i = 0; i < count; i++)
            views[i] = new SunView(views[i].Star, views[i].Direction, views[i].Flux, brightestFlux > 0 ? (float)(views[i].Flux / brightestFlux) : 1f);
        return count;
    }

    private static readonly IComparer<SunView> BrightestFirst = Comparer<SunView>.Create((a, b) => b.Flux.CompareTo(a.Flux));

    private static SunView ViewOf(StarData sun, VectorLF3 point, float weight)
    {
        var offset = sun.uPosition - point;
        var distance = offset.magnitude;
        var distanceAu = Math.Max(distance / GalaxyData.AU, 1e-6);
        var direction = distance > 0 ? offset / distance : new VectorLF3(0, 1, 0);
        return new SunView(sun, direction, sun.luminosity / (distanceAu * distanceAu), weight);
    }
}
