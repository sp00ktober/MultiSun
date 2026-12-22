using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Dyson;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Dyson;

[TestClass]
public sealed class StatisticsListsTests : IDisposable
{
    private readonly TestGalaxy _galaxy = new();
    private readonly DysonSphere[] _spheres = new DysonSphere[4];
    private readonly List<string> _items = new();
    private readonly List<int> _values = new();

    public StatisticsListsTests()
    {
        _items.AddRange(new[] { "all", "host", "plain" });
        _values.AddRange(new[] { -1, _galaxy.Host.astroId, _galaxy.Plain.astroId });
    }

    public void Dispose() => _galaxy.Dispose();

    private int List(int filter) => StatisticsLists.ListSuns(_items, _values, filter, _spheres, star => "sun" + star.index);

    [TestMethod]
    public void AHostIsListedAsItsSunsWithASpherePrimaryFirst()
    {
        _spheres[_galaxy.SunA.index] = new DysonSphere();
        _spheres[_galaxy.SunB.index] = new DysonSphere();
        Check.AreEqual(_galaxy.SunA.astroId, List(_galaxy.Host.astroId), "the host's selection moves to its primary sun");
        CollectionAssert.AreEqual(new[] { "all", "sun2", "sun3", "plain" }, _items);
        CollectionAssert.AreEqual(new[] { -1, _galaxy.SunA.astroId, _galaxy.SunB.astroId, _galaxy.Plain.astroId }, _values);
    }

    [TestMethod]
    public void OnlySunsWithASphereAreListed()
    {
        _spheres[_galaxy.SunB.index] = new DysonSphere();
        Check.AreEqual(_galaxy.SunB.astroId, List(_galaxy.Host.astroId));
        CollectionAssert.AreEqual(new[] { "all", "sun3", "plain" }, _items);
    }

    [TestMethod]
    public void AHostWithoutSpheresStaysAndOtherSelectionsStay()
    {
        Check.AreEqual(_galaxy.Host.astroId, List(_galaxy.Host.astroId));
        CollectionAssert.AreEqual(new[] { "all", "host", "plain" }, _items);
        _spheres[_galaxy.SunA.index] = new DysonSphere();
        Check.AreEqual(_galaxy.Plain.astroId, List(_galaxy.Plain.astroId));
    }

    [TestMethod]
    public void OtherTabsFilterASunByItsHost()
    {
        Check.AreEqual(_galaxy.Host.astroId, StatisticsLists.HostFilter(_galaxy.SunA.astroId));
        Check.AreEqual(_galaxy.Host.astroId, StatisticsLists.HostFilter(_galaxy.SunB.astroId));
        Check.AreEqual(_galaxy.Host.astroId, StatisticsLists.HostFilter(_galaxy.Host.astroId));
        Check.AreEqual(_galaxy.Plain.astroId, StatisticsLists.HostFilter(_galaxy.Plain.astroId));
        Check.AreEqual(101, StatisticsLists.HostFilter(101));
        Check.AreEqual(-1, StatisticsLists.HostFilter(-1));
        Check.AreEqual(0, StatisticsLists.HostFilter(0));
        Check.AreEqual(-2, StatisticsLists.HostFilter(-2));
    }
}
