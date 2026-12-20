using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Nebula;
using MultiSun.Suns;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Nebula;

[TestClass]
public sealed class LaunchIdsTests : IDisposable
{
    private readonly TestGalaxy _galaxy = new();

    public void Dispose() => _galaxy.Dispose();

    [TestMethod]
    public void AVirtualIdNamesTheSunAndKeepsThePlanetNumber()
    {
        var planetId = (_galaxy.Host.index + 1) * 100 + 7;
        var virtualId = LaunchIds.ForSun(_galaxy.SunB, planetId);
        Check.AreEqual(_galaxy.SunB.index, virtualId / 100 - 1);
        Check.AreEqual(7, virtualId % 100);
    }

    [TestMethod]
    public void TheRealIdOfAVirtualOneIsTheHostPlanet()
    {
        var planetId = (_galaxy.Host.index + 1) * 100 + 7;
        Check.AreEqual(planetId, LaunchIds.ToHostPlanet(LaunchIds.ForSun(_galaxy.SunA, planetId)));
        Check.AreEqual(planetId, LaunchIds.ToHostPlanet(LaunchIds.ForSun(_galaxy.SunB, planetId)));
    }

    [TestMethod]
    public void OrdinaryIdsStayAsTheyAre()
    {
        Check.AreEqual(205, LaunchIds.ToHostPlanet(205)); // a planet of the other star
        Check.AreEqual(107, LaunchIds.ToHostPlanet(107)); // a planet of the host itself
        Check.AreEqual(9905, LaunchIds.ToHostPlanet(9905)); // no such star
    }

    [TestMethod]
    public void NoGalaxyLeavesIdsAlone()
    {
        SunRegistry.Reset(null);
        Check.AreEqual(407, LaunchIds.ToHostPlanet(407));
    }
}
