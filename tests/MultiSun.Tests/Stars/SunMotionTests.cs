using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Stars;
using MultiSun.Suns;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Stars;

[TestClass]
public class SunMotionTests
{
    [TestCleanup]
    public void Cleanup() => SunRegistry.Reset(null);

    [TestMethod]
    public void MotionWritesSlotsAsAPureFunctionOfTheTick()
    {
        var galaxy = PlainGalaxy.Of(4);
        var source = new FakeSunSource();
        source.Systems.Add(PlainGalaxy.SystemOf(galaxy, 1, 2));
        StarAppender.Append(galaxy, source, source.HostIds, 0);
        var sun = SunRegistry.Systems[0].Suns[0];
        foreach (var tick in new long[] { 5, 6, 7, 100, 3 }) // consecutive, then jumps
        {
            SunMotion.Update(source, galaxy, tick);
            Check.AreEqual(sun.uPosition.x, galaxy.astrosData[sun.astroId].uPos.x);
            Check.AreEqual(galaxy.stars[0].uPosition.x + GalaxyData.AU + tick, sun.uPosition.x);
            Check.AreEqual(sun.uPosition.x + 1, galaxy.astrosData[sun.astroId].uPosNext.x);
        }
    }
}
