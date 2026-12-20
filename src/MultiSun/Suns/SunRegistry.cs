using System;
using System.Collections.Generic;
using MultiSun.Edits;

namespace MultiSun.Suns;

// The only place that knows which suns form a system. Stars fills it on the main thread
// while a galaxy is generated or loaded; everything else only reads it, worker threads included.
public static class SunRegistry
{
    public const int MaxSuns = SunPrelude.MaxSuns; // = TitanWorlds' MasterDesign.MaxStars (RegistryTests)

    private static readonly Dictionary<int, SunSystem> ByStarId = new(); // host and sun ids
    private static readonly List<SunSystem> AllSystems = new();

    public static GalaxyData Galaxy { get; private set; }

    // Raised once the suns of Galaxy are in galaxy.stars and the registry, still inside CreateGalaxy: features that
    // plan per sun (e.g. Dark Fog's hives) do it here, before the game builds anything from the stars.
    public static event Action<GalaxyData> Filled;
    // Raised when the galaxy of the registry is freed (a game ends), after the registry is emptied; never for another galaxy.
    public static event Action Released;

    public static IReadOnlyList<SunSystem> Systems => AllSystems;

    // The system of a host or of one of its suns. Only for stars of Galaxy: preview and menu galaxies reuse star ids.
    public static bool TryGetSystem(StarData star, out SunSystem system)
    {
        system = null;
        return star != null && ReferenceEquals(star.galaxy, Galaxy) && ByStarId.TryGetValue(star.id, out system);
    }

    // The system of a star that is a host (a sun or an ordinary star has none).
    public static bool TryGetHosted(StarData star, out SunSystem system) => TryGetSystem(star, out system) && system.Host == star;

    public static bool IsHost(StarData star) => TryGetHosted(star, out _);

    public static bool IsSun(StarData star) => TryGetSystem(star, out var system) && system.Host != star;

    // The star that owns the planets: a sun's host, any other star itself.
    public static StarData HostOf(StarData star) => TryGetSystem(star, out var system) ? system.Host : star;

    internal static void Reset(GalaxyData galaxy)
    {
        Galaxy = galaxy;
        ByStarId.Clear();
        AllSystems.Clear();
    }

    internal static void Complete() => Filled?.Invoke(Galaxy);

    // Drops the systems of a galaxy being freed: GalaxyData.Free nulls its stars, which the frames still running while a game
    // ends would read.
    internal static void Release(GalaxyData galaxy)
    {
        if (!ReferenceEquals(galaxy, Galaxy))
            return;
        Reset(null);
        Released?.Invoke();
    }

    internal static void Add(SunSystem system)
    {
        AllSystems.Add(system);
        ByStarId.Add(system.Host.id, system);
        foreach (var sun in system.Suns)
            ByStarId.Add(sun.id, system);
    }
}
