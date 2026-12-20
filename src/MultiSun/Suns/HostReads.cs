namespace MultiSun.Suns;

// What a sun lacks and its host has: planets and the system's id. Other stars answer for themselves.
internal static class HostReads
{
    // The host's planets stand for a sun's (DysonSphere.Init reads planets[0] for the avoid radius).
    internal static PlanetData[] PlanetsOf(StarData star) => SunRegistry.HostOf(star).planets;

    internal static int PlanetCountOf(StarData star) => SunRegistry.HostOf(star).planetCount;

    // The id the game compares hive stars with planet stars by, and keeps production statistics under.
    internal static int SystemIdOf(StarData star) => SunRegistry.HostOf(star).id;
}
