using System.Linq;
using MultiSun.Suns;

namespace MultiSun.Tests.Support;

// A galaxy of ordinary stars, one million units apart on the x axis, and the systems a source reports for it.
internal static class PlainGalaxy
{
    public static GalaxyData Of(int starCount)
    {
        var galaxy = new GalaxyData { starCount = starCount, stars = Enumerable.Range(0, starCount).Select(Star).ToArray() };
        foreach (var star in galaxy.stars)
            star.galaxy = galaxy;
        galaxy.graphNodes = galaxy.stars.Select(star => new StarGraphNode(star)).ToArray();
        return galaxy;
    }

    public static SourceSystem SystemOf(GalaxyData galaxy, int hostId, int sunCount) =>
        new(galaxy.StarById(hostId), Enumerable.Range(0, sunCount).Select(_ => new StarData()).ToList());

    private static StarData Star(int index) =>
        new() { index = index, id = index + 1, position = new VectorLF3(index, 0, 0), uPosition = new VectorLF3(index * 1e6, 0, 0), radius = 1f };
}
