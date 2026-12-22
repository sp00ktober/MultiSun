using System;
using System.Collections.Generic;
using System.Linq;
using MultiSun.Suns;

namespace MultiSun.Dyson;

// The statistics window's star list for the Dyson tab.
internal static class StatisticsLists
{
    // Replaces each host's entry by one per sun with a sphere, primary first (the host's own entry stays when none has one).
    // Returns the filter value to select: the host's becomes its first sun's, anything else stays.
    internal static int ListSuns(List<string> items, List<int> values, int filter, DysonSphere[] spheres, Func<StarData, string> nameOf)
    {
        foreach (var system in SunRegistry.Systems)
        {
            var at = values.IndexOf(system.Host.astroId);
            var withSphere = system.Suns.Where(sun => Spheres.AtStar(spheres, sun.index) != null).ToList();
            if (at < 0 || withSphere.Count == 0)
                continue;
            items.RemoveAt(at);
            values.RemoveAt(at);
            items.InsertRange(at, withSphere.Select(nameOf));
            values.InsertRange(at, withSphere.Select(sun => sun.astroId));
            if (filter == system.Host.astroId)
                filter = withSphere[0].astroId;
        }
        return filter;
    }

    // The filter the other tabs can list: a sun's astro id (left by the Dyson tab) becomes its host's; any other value stays.
    internal static int HostFilter(int filter)
    {
        if (filter <= 0 || filter % 100 != 0)
            return filter;
        var star = SunRegistry.Galaxy?.StarById(filter / 100);
        return SunRegistry.IsSun(star) ? SunRegistry.HostOf(star).astroId : filter;
    }
}
