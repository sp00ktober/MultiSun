using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.DarkFog;
using MultiSun.Suns;

namespace MultiSun.Tests.DarkFog;

[TestClass]
public class HivePlanningTests
{
    private GalaxyData _galaxy;
    private StarData _host, _primary, _companion;

    [TestInitialize]
    public void Setup()
    {
        _galaxy = new GalaxyData();
        StarData Make(int index, int seed) => new()
        {
            index = index,
            id = index + 1,
            galaxy = _galaxy,
            seed = seed,
            orbitScaler = 1f,
            dysonRadius = 0.28f,
            mass = 1f,
            hiveAstroOrbits = Enumerable.Range(0, 8).Select(_ => new AstroOrbitData()).ToArray() // as Stars appends them
        };
        _host = Make(0, 11);
        _primary = Make(1, 11); // a copy of the host's physical fields only
        _primary.safetyFactor = 1f;
        _companion = Make(2, 22);
        _companion.safetyFactor = 0.7f;
        _companion.initialHiveCount = 2;
        _companion.maxHiveCount = 3;
        _galaxy.stars = new[] { _host, _primary, _companion };
        _galaxy.starCount = 3;
        SunRegistry.Reset(_galaxy);
        SunRegistry.Add(new SunSystem(_host, new[] { _primary, _companion }));
        _host.safetyFactor = 0.5f;
        _host.hivePatternLevel = 1;
        _host.initialHiveCount = 3;
        _host.maxHiveCount = 4;
        NativeTraits.Record(_host);
        _host.initialHiveCount = 0; // TitanWorlds zeroes a wide host's counts after StarGen made them
        _host.maxHiveCount = 0;
        HivePlanning.BuildOrbits = orbits => orbits.Select(_ => new AstroOrbitData()).ToArray();
    }

    [TestCleanup]
    public void Cleanup()
    {
        SunRegistry.Reset(null);
        HivePlanning.BuildOrbits = HivePlanning.Build;
    }

    [TestMethod]
    public void PrimaryGetsTheHostsNativeTraitsAndCounts()
    {
        HivePlanning.OnFilled();
        Check.AreEqual((0.5f, 1, 3, 4), (_primary.safetyFactor, _primary.hivePatternLevel, _primary.initialHiveCount, _primary.maxHiveCount));
    }

    [TestMethod]
    public void CompanionKeepsItsOwn()
    {
        HivePlanning.OnFilled();
        Check.AreEqual((0.7f, 2, 3), (_companion.safetyFactor, _companion.initialHiveCount, _companion.maxHiveCount));
    }

    [TestMethod]
    public void HostStaysWithoutHives()
    {
        HivePlanning.OnFilled();
        Check.AreEqual((0, 0), (_host.initialHiveCount, _host.maxHiveCount));
    }

    [TestMethod]
    public void EverySunGetsEightOrbits()
    {
        HivePlanning.OnFilled();
        Check.AreEqual(8, _primary.hiveAstroOrbits.Length);
        Check.AreEqual(8, _companion.hiveAstroOrbits.Length);
    }

    [TestMethod]
    public void FailureFailsTheAppend()
    {
        string logged = null;
        HivePlanning.LogError = message => logged = message;
        HivePlanning.BuildOrbits = _ => throw new InvalidOperationException("boom");
        Check.ThrowsException<InvalidOperationException>(HivePlanning.OnFilled);
        Check.AreEqual((0, 0, 0, 0), (_primary.initialHiveCount, _primary.maxHiveCount, _companion.initialHiveCount, _companion.maxHiveCount));
        StringAssert.Contains(logged, "boom");
    }

    [TestMethod]
    public void SunWithoutRoomGetsNoHives()
    {
        _companion.dysonRadius = 20f; // the sphere alone fills the room
        HivePlanning.OnFilled();
        Check.AreEqual((0, 0), (_companion.initialHiveCount, _companion.maxHiveCount));
        Check.AreEqual(3, _primary.initialHiveCount);
    }

    [TestMethod]
    public void SameSeedsSameOrbitsOnReload()
    {
        float[] Radii()
        {
            var seen = Array.Empty<float>();
            HivePlanning.BuildOrbits = orbits => { seen = orbits.Select(orbit => orbit.Radius).ToArray(); return orbits.Select(_ => new AstroOrbitData()).ToArray(); };
            HivePlanning.OnFilled();
            return seen;
        }
        CollectionAssert.AreEqual(Radii(), Radii());
    }
}
