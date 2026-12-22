using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Stars;
using MultiSun.Suns;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Stars;

[TestClass]
public class GeneratedStarsTests
{
    [TestCleanup]
    public void Cleanup() => SunRegistry.Reset(null);

    [TestMethod]
    public void MapsSunToHostAndCountsGenerated()
    {
        var galaxy = PlainGalaxy.Of(5);
        var source = new FakeSunSource();
        source.Systems.Add(PlainGalaxy.SystemOf(galaxy, 3, 2));
        StarAppender.Append(galaxy, source, source.HostIds, 0);
        var host = galaxy.StarById(3);
        var sun = SunRegistry.Systems[0].Suns[0];
        Check.AreSame(host, SunRegistry.HostOf(sun));
        Check.AreSame(host, SunRegistry.HostOf(host));
        Check.AreSame(galaxy.stars[0], SunRegistry.HostOf(galaxy.stars[0]));
        Check.IsTrue(SunRegistry.IsSun(sun));
        Check.IsFalse(SunRegistry.IsSun(host));
        Check.IsTrue(SunRegistry.IsHost(host));
        Check.AreEqual(5, GeneratedStars.CountOf(galaxy));
        Check.AreEqual(5, GeneratedStars.Of(galaxy).Length);
        Check.AreEqual(7, GeneratedStars.PoolSize(new GameDesc { starCount = 5 }));
    }

    [TestMethod]
    public void ReleasingTheWorldForgetsTheGeneratedStars()
    {
        var galaxy = PlainGalaxy.Of(5);
        var source = new FakeSunSource();
        source.Systems.Add(PlainGalaxy.SystemOf(galaxy, 3, 2));
        StarAppender.Append(galaxy, source, source.HostIds, 0);
        Check.AreEqual(5, GeneratedStars.CountOf(galaxy));

        SunRegistry.Release(galaxy);

        Check.AreEqual(galaxy.starCount, GeneratedStars.CountOf(galaxy));
        Check.AreSame(galaxy.stars, GeneratedStars.Of(galaxy));
    }
}
