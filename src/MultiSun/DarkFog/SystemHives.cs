using MultiSun.Suns;

namespace MultiSun.DarkFog;

// The one place that answers "the system's planets" and "the system's hives" for the Dark Fog patches.
// A hive belongs to its sun and a sun has no planets, so the game's "the hive's star" becomes "the system of that star".
internal static class SystemHives
{
    // The star a hive attacks: the system's host, where the game reads hive.starData as "the system".
    public static StarData StarOf(EnemyDFHiveSystem hive) => SunRegistry.HostOf(hive.starData);

    // A star's astro id, mapped to the host's when it is a sun: the planets' astro ids follow the host's.
    public static int SystemAstroId(int astroId)
    {
        var star = astroId % 100 == 0 ? StarLookup.StarOfPlanet(SunRegistry.Galaxy, astroId) : null;
        return star == null ? astroId : SunRegistry.HostOf(star).astroId;
    }

    // The index of a star's host (the star itself unless it is a sun): what "the first 100 stars get initial hives" counts by.
    public static int HostIndex(int starIndex)
    {
        var stars = SunRegistry.Galaxy?.stars;
        return stars == null || starIndex < 0 || starIndex >= stars.Length ? starIndex : SunRegistry.HostOf(stars[starIndex]).index;
    }

    // dfHives[starIndex], or for a star of a system the first hive of the whole system (its suns' lists in order).
    public static EnemyDFHiveSystem FirstOf(EnemyDFHiveSystem[] hives, int starIndex)
    {
        var galaxy = SunRegistry.Galaxy;
        if (hives == null || galaxy == null || starIndex < 0 || starIndex >= galaxy.stars.Length || starIndex >= hives.Length)
            return hives?[starIndex];
        var star = galaxy.stars[starIndex];
        if (!SunRegistry.TryGetSystem(star, out var system))
            return hives[starIndex];
        foreach (var sun in system.Suns)
            if (sun.index < hives.Length && hives[sun.index] != null)
                return hives[sun.index];
        return null;
    }

    // The hive after this one in its system: its sibling, else the first hive of the next sun that has any.
    public static EnemyDFHiveSystem Next(EnemyDFHiveSystem hive)
    {
        if (hive.nextSibling != null || !SunRegistry.TryGetSystem(hive.starData, out var system))
            return hive.nextSibling;
        var hives = hive.sector.dfHives;
        for (var i = system.IndexOf(hive.starData) + 1; i > 0 && i < system.Suns.Count; i++)
            if (system.Suns[i].index < hives.Length && hives[system.Suns[i].index] != null)
                return hives[system.Suns[i].index];
        return null;
    }

    // SpaceSector.QueryHiveCountInStar over the hives FirstOf and Next walk: the whole system's for a star of one.
    public static int CountIn(SpaceSector sector, int starIndex)
    {
        if (!sector.isCombatMode || sector.dfHives == null)
            return 0;
        var count = 0;
        for (var hive = FirstOf(sector.dfHives, starIndex); hive != null; hive = Next(hive))
            count++;
        return count;
    }
}
