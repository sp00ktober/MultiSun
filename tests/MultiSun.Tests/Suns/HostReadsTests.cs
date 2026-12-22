using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Dyson;
using MultiSun.Suns;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Suns;

[TestClass]
public sealed class HostReadsTests : IDisposable
{
    private readonly TestGalaxy _galaxy = new();

    public HostReadsTests()
    {
        _galaxy.Host.planets = new[] { new PlanetData { id = 101 }, new PlanetData { id = 102 } };
        _galaxy.Host.planetCount = 2;
        _galaxy.Plain.planets = new[] { new PlanetData { id = 201 } };
    }

    public void Dispose() => _galaxy.Dispose();

    [TestMethod]
    public void SunSharesTheHostsPlanetsAndId()
    {
        Check.AreSame(_galaxy.Host.planets, HostReads.PlanetsOf(_galaxy.SunB));
        Check.AreEqual(2, HostReads.PlanetCountOf(_galaxy.SunA));
        Check.AreEqual(_galaxy.Host.id, HostReads.SystemIdOf(_galaxy.SunA));
    }

    [TestMethod]
    public void AStarIdMapsToItsSystemsId()
    {
        Check.AreEqual(_galaxy.Host.id, HostReads.SystemIdOfStarId(_galaxy.Galaxy, _galaxy.SunA.id));
        Check.AreEqual(_galaxy.Host.id, HostReads.SystemIdOfStarId(_galaxy.Galaxy, _galaxy.SunB.id));
        Check.AreEqual(_galaxy.Host.id, HostReads.SystemIdOfStarId(_galaxy.Galaxy, _galaxy.Host.id));
        Check.AreEqual(_galaxy.Plain.id, HostReads.SystemIdOfStarId(_galaxy.Galaxy, _galaxy.Plain.id));
        Check.AreEqual(99, HostReads.SystemIdOfStarId(_galaxy.Galaxy, 99));
        Check.AreEqual(0, HostReads.SystemIdOfStarId(null, 0));
    }

    [TestMethod]
    public void KillsOfASunAreFiledUnderItsSystem()
    {
        var starId = _galaxy.SunB.id;
        StatisticsPatches.KillsOfTheSystem(ref starId);
        Check.AreEqual(_galaxy.Host.id, starId);
    }

    [TestMethod]
    public void OtherStarsStayThemselves()
    {
        Check.AreEqual(_galaxy.Plain.id, HostReads.SystemIdOf(_galaxy.Plain));
        Check.AreNotSame(SunRegistry.HostOf(_galaxy.Plain), SunRegistry.HostOf(_galaxy.SunA));
    }

    [TestMethod]
    public void PlanetsOfAHostBelongToItsSuns()
    {
        Check.AreSame(_galaxy.Host.planets, HostReads.PlanetsOf(_galaxy.SunA));
        Check.AreSame(_galaxy.Host.planets, HostReads.PlanetsOf(_galaxy.SunB));
        Check.AreSame(_galaxy.Plain.planets, HostReads.PlanetsOf(_galaxy.Plain));
    }

    [TestMethod]
    public void StatisticsOfASunAreTheHosts()
    {
        Check.AreEqual(_galaxy.Host.id, HostReads.SystemIdOf(_galaxy.SunA));
        Check.AreEqual(_galaxy.Host.id, HostReads.SystemIdOf(_galaxy.SunB));
        Check.AreEqual(_galaxy.Plain.id, HostReads.SystemIdOf(_galaxy.Plain));
    }
}
