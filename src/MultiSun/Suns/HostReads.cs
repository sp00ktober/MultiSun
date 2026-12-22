namespace MultiSun.Suns;

// What a sun lacks and its host has: planets and the system's id. Other stars answer for themselves.
internal static class HostReads
{
    // The host's planets stand for a sun's (DysonSphere.Init reads planets[0] for the avoid radius).
    internal static PlanetData[] PlanetsOf(StarData star) => SunRegistry.HostOf(star).planets;

    internal static int PlanetCountOf(StarData star) => SunRegistry.HostOf(star).planetCount;

    // The id the game compares hive stars with planet stars by, and keeps production statistics under.
    internal static int SystemIdOf(StarData star) => SunRegistry.HostOf(star).id;

    // The same for a star id as the game files kill statistics by; ids of no star stay.
    internal static int SystemIdOfStarId(GalaxyData galaxy, int starId)
    {
        var star = galaxy?.StarById(starId);
        return star == null ? starId : SystemIdOf(star);
    }
}
