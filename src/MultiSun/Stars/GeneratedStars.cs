using System;
using MultiSun.Suns;

namespace MultiSun.Stars;

// The stars the galaxy had before the suns were appended, and the pool size the statistics need.
internal static class GeneratedStars
{
    private static GalaxyData _galaxy;
    private static StarData[] _generated = Array.Empty<StarData>();

    // Subscribed before anything can be remembered, so every world that stores stars also releases them.
    static GeneratedStars() => SunRegistry.Released += Forget;

    private static void Forget()
    {
        _galaxy = null;
        _generated = Array.Empty<StarData>();
    }

    internal static void Remember(GalaxyData galaxy, int generated)
    {
        _galaxy = galaxy;
        _generated = new StarData[generated];
        Array.Copy(galaxy.stars, _generated, generated);
    }

    public static int CountOf(GalaxyData galaxy) => galaxy != null && galaxy == _galaxy ? _generated.Length : galaxy.starCount;

    public static StarData[] Of(GalaxyData galaxy) => galaxy != null && galaxy == _galaxy ? _generated : galaxy.stars;

    // Size of the statistics pools: the requested count, or more when suns were appended.
    public static int PoolSize(GameDesc desc) => Math.Max(desc.starCount, SunRegistry.Galaxy?.starCount ?? 0);
}
