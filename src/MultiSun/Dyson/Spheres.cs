using System;
using MultiSun.Suns;

namespace MultiSun.Dyson;

// Which star a building's planet belongs to, and which sphere a sun slot names. Hosts never hold a sphere.
internal static class Spheres
{
    // The system of a planet when it belongs to a host (null for ordinary stars and compact systems).
    public static SunSystem SystemOf(GalaxyData galaxy, int planetId)
    {
        return SunRegistry.TryGetHosted(StarLookup.StarOfPlanet(galaxy, planetId), out var system) ? system : null;
    }

    public static SunSystem SystemOf(PlanetFactory factory) => factory?.planet == null ? null : SystemOf(factory.planet.galaxy, factory.planet.id);

    // The sun at slot, or null when the slot names none.
    public static StarData SunAt(SunSystem system, int slot) => slot >= 0 && slot < system.Suns.Count ? system.Suns[slot] : null;

    // The slot a stored one stands for: itself, or the primary sun's when the system has no such sun (fewer suns than when it
    // was set).
    public static int SlotOrPrimary(int slot, int sunCount) => slot >= 0 && slot < sunCount ? slot : 0;

    public static DysonSphere Of(StarData sun) => Of(GameMain.data?.dysonSpheres, sun);

    private static DysonSphere Of(DysonSphere[] spheres, StarData sun) =>
        spheres != null && sun != null && sun.index < spheres.Length ? spheres[sun.index] : null;

    // The game's `dysonSpheres[starIndex]`, where a host's index reads its primary sun's; null when out of range.
    public static DysonSphere AtStar(DysonSphere[] spheres, int starIndex)
    {
        if (spheres == null || (uint)starIndex >= (uint)spheres.Length)
            return null;
        return SunRegistry.TryGetHosted(StarLookup.StarAt(SunRegistry.Galaxy, starIndex), out var system) ? Of(spheres, system.Suns[0]) : spheres[starIndex];
    }

    public static DysonSphere At(SunSystem system, int slot) => Of(SunAt(system, slot));

    // What the game's single "the star's sphere" becomes for a host: the primary sun's.
    public static DysonSphere Primary(SunSystem system) => Of(system.Suns[0]);

    // The game's creation; tests replace it (it needs Unity's configs).
    internal static Func<int, DysonSphere> Create = index => GameMain.data.CreateDysonSphere(index);

    // Creates the spheres of every sun (a building of the system may name any of them).
    public static void CreateAll(SunSystem system)
    {
        foreach (var sun in system.Suns)
            Create(sun.index);
    }
}
