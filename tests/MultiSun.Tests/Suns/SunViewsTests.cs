using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Suns;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Suns;

[TestClass]
public class SunViewsTests
{
    [TestCleanup]
    public void Cleanup() => SunRegistry.Reset(null);

    [TestMethod]
    public void OrdinaryStarIsOneSunOfWeightOne()
    {
        var star = TestGalaxy.StarAt(1, 0, 2f);
        var views = new SunView[SunRegistry.MaxSuns];
        Check.AreEqual(1, SunViews.Get(star, new VectorLF3(0, 0, 2 * GalaxyData.AU), views));
        Check.AreEqual(0.5, views[0].Flux, 1e-9);
        Check.AreEqual(1f, views[0].Weight);
        Check.AreEqual(-1, views[0].Direction.z, 1e-9);
    }

    [TestMethod]
    public void SunsComeBrightestFirstWithRelativeWeights()
    {
        var (host, dim, bright) = TestGalaxy.DimAndBright();
        var views = new SunView[SunRegistry.MaxSuns];
        // From 1 AU on +x: dim at 2 AU (flux 0.25), bright at 1 AU (flux 4).
        Check.AreEqual(2, SunViews.Get(host, new VectorLF3(GalaxyData.AU, 0, 0), views));
        Check.AreSame(bright, views[0].Star);
        Check.AreEqual(1f, views[0].Weight);
        Check.AreSame(dim, views[1].Star);
        Check.AreEqual(0.25 / 4, views[1].Weight, 1e-6);
        Check.AreEqual(-1, views[1].Direction.x, 1e-9);
    }
}
