using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.DarkFog;
using MultiSun.Suns;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.DarkFog;

[TestClass]
public sealed class DarkFogFeatureTests
{
    [TestMethod]
    public void ReleaseForgetsTheOrbitOwners()
    {
        using var world = new TestGalaxy();
        world.SunA.hiveAstroOrbits = Enumerable.Range(0, 8).Select(_ => new AstroOrbitData()).ToArray();
        DarkFogFeature.Subscribe();
        OrbitMotion.Reset();
        OrbitMotion.Register(world.SunA);
        Check.AreEqual(8, OrbitMotion.Count);
        try
        {
            SunRegistry.Release(world.Galaxy); // a world without wide hosts never raises Filled afterwards
            Check.AreEqual(0, OrbitMotion.Count);
        }
        finally { DarkFogFeature.Unsubscribe(); }
    }
}
