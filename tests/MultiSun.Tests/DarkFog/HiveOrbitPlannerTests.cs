using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.DarkFog;
using TitanWorlds.Api;

namespace MultiSun.Tests.DarkFog;

[TestClass]
public class HiveOrbitPlannerTests
{
    private static HiveSun Site(float orbitScaler, int seed = 7)
    {
        var sun = new StarData { orbitScaler = orbitScaler, dysonRadius = orbitScaler * 0.28f, mass = 1f, seed = seed };
        return new HiveSun(seed, orbitScaler, WideSystems.HiveScale(sun), WideSystems.RoomAu(sun),
            HiveOrbitPlanner.SphereMaxAu(sun.dysonRadius), sun.mass);
    }

    [DataTestMethod]
    [DataRow(0.6f)]
    [DataRow(1f)]
    [DataRow(1.8f)]
    [DataRow(2.4f)]
    [DataRow(4f)]
    [DataRow(8f)]
    public void OrbitsLieBetweenSphereAndRoom(float scaler)
    {
        var site = Site(scaler);
        var orbits = HiveOrbitPlanner.Plan(site);
        Check.AreEqual(StarData.kMaxDFHiveOrbit, orbits.Length);
        foreach (var orbit in orbits)
        {
            Check.IsTrue(orbit.Radius > site.SphereMaxAu, $"{orbit.Radius} inside the sphere {site.SphereMaxAu}");
            Check.IsTrue(orbit.Radius < site.RoomAu, $"{orbit.Radius} outside the room {site.RoomAu}");
        }
    }

    [TestMethod]
    public void RadiiAreDistinct() => Check.AreEqual(8, HiveOrbitPlanner.Plan(Site(1f)).Select(orbit => orbit.Radius).Distinct().Count());

    [TestMethod]
    public void SameSeedSameOrbits()
    {
        var first = HiveOrbitPlanner.Plan(Site(1.3f, 99));
        var second = HiveOrbitPlanner.Plan(Site(1.3f, 99));
        for (var i = 0; i < first.Length; i++)
            Check.AreEqual((first[i].Radius, first[i].Inclination, first[i].Longitude, first[i].Phase, first[i].Period),
                (second[i].Radius, second[i].Inclination, second[i].Longitude, second[i].Phase, second[i].Period));
    }

    [TestMethod]
    public void OtherSeedOtherOrbits()
    {
        var first = HiveOrbitPlanner.Plan(Site(1.3f, 1));
        var second = HiveOrbitPlanner.Plan(Site(1.3f, 2));
        Check.IsFalse(first.Select(orbit => orbit.Phase).SequenceEqual(second.Select(orbit => orbit.Phase)));
    }

    [TestMethod]
    public void TableRadiiScaleWithOrbitScaler()
    {
        var radii = HiveOrbitPlanner.Candidates(Site(2f));
        Check.IsTrue(radii.All(radius => StarGen.hiveOrbitRadius.Any(tableRadius => Math.Abs(tableRadius * 2f - radius) < 1e-4)));
    }

    [TestMethod]
    public void GiantRadiiShrinkToTheCap()
    {
        var site = Site(8f); // room 6 AU instead of 20
        Check.AreEqual(6.0, site.RoomAu);
        Check.AreEqual(6.0 / 20.0, site.HiveScale, 1e-9);
        Check.IsTrue(HiveOrbitPlanner.Candidates(site).All(radius => radius < 6f));
    }

    [TestMethod]
    public void FewTableOrbitsFallBackToEvenSpacing()
    {
        var site = new HiveSun(1, 1f, 1, 1.0, 0.9, 1); // no table radius lies in (0.9, 1.0)
        var radii = HiveOrbitPlanner.Candidates(site);
        Check.AreEqual(8, radii.Count);
        Check.IsTrue(radii.All(radius => radius > 0.9 && radius < 1.0));
    }

    [TestMethod]
    public void NoRoomNoOrbits()
    {
        var site = new HiveSun(1, 1f, 1, 0.5, 0.56, 1);
        Check.IsNull(HiveOrbitPlanner.Plan(site));
    }

    [TestMethod]
    public void PeriodFollowsKeplerForTheSunsMass()
    {
        var light = HiveOrbitPlanner.Plan(Site(1f))[0];
        var site = Site(1f);
        var heavy = HiveOrbitPlanner.Plan(new HiveSun(site.Seed, site.OrbitScaler, site.HiveScale, site.RoomAu, site.SphereMaxAu, 4.0))[0];
        Check.AreEqual(light.Period / 2, heavy.Period, 1e-6 * light.Period);
    }

    [TestMethod]
    public void SphereMaxRoundsLikeTheGame()
    {
        Check.AreEqual(2 * 0.28 * 1.0, HiveOrbitPlanner.SphereMaxAu(0.28f), 100.0 / 40000.0);
    }
}
