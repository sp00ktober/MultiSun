using MultiSun.Suns;

namespace MultiSun.NebulaProbe;

// The system the scenarios look at, and what hangs on its stars.
internal static class BirthSystem
{
    // The birth star's system, else the first one.
    internal static SunSystem Get()
    {
        var galaxy = GameMain.galaxy;
        var birth = galaxy.StarById(galaxy.birthStarId);
        return SunRegistry.TryGetSystem(birth, out var system) ? system : SunRegistry.Systems.Count > 0 ? SunRegistry.Systems[0] : null;
    }

    internal static int Hives(StarData star)
    {
        var count = 0;
        for (var hive = GameMain.data.spaceSector.dfHives[star.index]; hive != null; hive = hive.nextSibling)
        {
            count++;
        }
        return count;
    }
}
