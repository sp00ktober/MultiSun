using System;
using MultiSun.Suns;

namespace MultiSun.Tests.Support;

// A host (star 0), an ordinary star (1) and the host's suns A and B (2, 3), registered as one system; Dispose clears the
// registry and GameMain.data.
internal sealed class TestGalaxy : IDisposable
{
    public TestGalaxy()
    {
        Galaxy = new GalaxyData();
        Host = Star(0);
        Plain = Star(1);
        SunA = Star(2);
        SunB = Star(3);
        Galaxy.stars = new[] { Host, Plain, SunA, SunB };
        Galaxy.starCount = 4;
        SunRegistry.Reset(Galaxy);
        SunRegistry.Add(new SunSystem(Host, new[] { SunA, SunB }));
    }

    public GalaxyData Galaxy { get; }

    public StarData Host { get; }

    public StarData Plain { get; }

    public StarData SunA { get; }

    public StarData SunB { get; }

    // A star with an id, luminosity and a position in AU on the x axis.
    public static StarData StarAt(int id, double xAu, float luminosity) =>
        new() { id = id, index = id - 1, luminosity = luminosity, uPosition = new VectorLF3(xAu * GalaxyData.AU, 0, 0) };

    // A host without light of its own and two suns, one at -1 AU of luminosity 1 and one at 2 AU of luminosity 4; they replace
    // the registry's systems.
    public static (StarData Host, StarData Dim, StarData Bright) DimAndBright()
    {
        var host = StarAt(1, 0, 0f);
        var dim = StarAt(2, -1, 1f);
        var bright = StarAt(3, 2, 4f);
        SunRegistry.Reset(null);
        SunRegistry.Add(new SunSystem(host, new[] { dim, bright }));
        return (host, dim, bright);
    }

    public void Dispose()
    {
        SunRegistry.Reset(null);
        GameMain.data = null;
    }

    private StarData Star(int index) => new() { index = index, id = index + 1, galaxy = Galaxy, planets = Array.Empty<PlanetData>() };
}
