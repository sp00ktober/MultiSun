using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Suns;
using TitanWorlds.Models;

namespace MultiSun.Tests.Suns;

[TestClass]
public class SunRegistryTests
{
    [TestCleanup]
    public void Cleanup() => SunRegistry.Reset(null);

    [TestMethod]
    public void MaxSunsIsTitanWorldsMaxStars() => Check.AreEqual(MasterDesign.MaxStars, SunRegistry.MaxSuns);

    [TestMethod]
    public void StarOfAnotherGalaxyHasNoSystem()
    {
        var galaxy = new GalaxyData();
        var host = new StarData { id = 1, galaxy = galaxy };
        var sunA = new StarData { id = 2, galaxy = galaxy };
        var sunB = new StarData { id = 3, galaxy = galaxy };
        SunRegistry.Reset(galaxy);
        SunRegistry.Add(new SunSystem(host, new[] { sunA, sunB }));
        Check.AreSame(host, SunRegistry.HostOf(sunB));
        var preview = new StarData { id = 2, galaxy = new GalaxyData() };
        Check.IsFalse(SunRegistry.TryGetSystem(preview, out _));
        Check.AreSame(preview, SunRegistry.HostOf(preview));
    }

    [TestMethod]
    public void FreeingTheGalaxyDropsItsSystems()
    {
        var galaxy = new GalaxyData();
        var host = new StarData { id = 1, galaxy = galaxy };
        var sun = new StarData { id = 2, galaxy = galaxy };
        SunRegistry.Reset(galaxy);
        SunRegistry.Add(new SunSystem(host, new[] { sun, new StarData { id = 3, galaxy = galaxy } }));
        SunRegistry.Release(new GalaxyData());
        Check.IsTrue(SunRegistry.IsSun(sun));
        SunRegistry.Release(galaxy);
        Check.IsNull(SunRegistry.Galaxy);
        Check.IsFalse(SunRegistry.IsSun(sun));
    }

    [TestMethod]
    public void ReleasedIsRaisedForTheRegistrysOwnGalaxyOnly()
    {
        var galaxy = new GalaxyData(); // no suns: the registry still holds it
        SunRegistry.Reset(galaxy);
        var raised = 0;
        void OnReleased() => raised++;
        SunRegistry.Released += OnReleased;
        try
        {
            SunRegistry.Release(new GalaxyData());
            Check.AreEqual(0, raised);
            SunRegistry.Release(galaxy);
            Check.AreEqual(1, raised);
            SunRegistry.Release(galaxy);
            Check.AreEqual(1, raised);
        }
        finally
        {
            SunRegistry.Released -= OnReleased;
        }
    }
}
