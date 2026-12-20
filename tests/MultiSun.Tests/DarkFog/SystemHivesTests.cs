using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.DarkFog;
using MultiSun.Suns;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.DarkFog;

[TestClass]
public sealed class SystemHivesTests : IDisposable
{
    private readonly TestGalaxy _galaxy = new();
    private readonly SpaceSector _sector = new() { dfHives = new EnemyDFHiveSystem[4] };

    public void Dispose() => _galaxy.Dispose();

    private EnemyDFHiveSystem Hive(StarData star, EnemyDFHiveSystem after = null)
    {
        var hive = new EnemyDFHiveSystem { starData = star, sector = _sector };
        if (after == null)
            _sector.dfHives[star.index] = hive;
        else
            after.nextSibling = hive;
        return hive;
    }

    private IEnumerable<EnemyDFHiveSystem> HivesOf(StarData star)
    {
        for (var hive = SystemHives.FirstOf(_sector.dfHives, star.index); hive != null; hive = SystemHives.Next(hive))
            yield return hive;
    }

    [TestMethod]
    public void HostAndSunsAreOneSystem()
    {
        Check.AreSame(_galaxy.Host, SunRegistry.HostOf(_galaxy.SunA));
        Check.AreSame(SunRegistry.HostOf(_galaxy.SunA), SunRegistry.HostOf(_galaxy.SunB));
    }

    [TestMethod]
    public void CountIsTheSystemsForHostAndSun()
    {
        _sector.isCombatMode = true;
        var firstOfA = Hive(_galaxy.SunA);
        Hive(_galaxy.SunA, firstOfA);
        Hive(_galaxy.SunB);
        Hive(_galaxy.Plain);
        Check.AreEqual(3, SystemHives.CountIn(_sector, _galaxy.Host.index));
        Check.AreEqual(3, SystemHives.CountIn(_sector, _galaxy.SunB.index));
        Check.AreEqual(1, SystemHives.CountIn(_sector, _galaxy.Plain.index));
        _sector.isCombatMode = false;
        Check.AreEqual(0, SystemHives.CountIn(_sector, _galaxy.SunA.index));
    }

    [TestMethod]
    public void HostWalksTheHivesOfAllSuns()
    {
        var firstOfA = Hive(_galaxy.SunA);
        var secondOfA = Hive(_galaxy.SunA, firstOfA);
        var firstOfB = Hive(_galaxy.SunB);
        CollectionAssert.AreEqual(new[] { firstOfA, secondOfA, firstOfB }, HivesOf(_galaxy.Host).ToArray());
        Check.AreSame(firstOfA, SystemHives.FirstOf(_sector.dfHives, _galaxy.Host.index));
    }

    [TestMethod]
    public void SunWithoutHivesIsSkipped()
    {
        var firstOfB = Hive(_galaxy.SunB);
        Check.AreSame(firstOfB, SystemHives.FirstOf(_sector.dfHives, _galaxy.Host.index));
        Check.IsNull(SystemHives.Next(firstOfB));
    }

    [TestMethod]
    public void SystemWithoutHivesHasNone()
    {
        Check.IsNull(SystemHives.FirstOf(_sector.dfHives, _galaxy.Host.index));
    }

    [TestMethod]
    public void PlainStarKeepsItsOwnList()
    {
        var hive = Hive(_galaxy.Plain);
        Check.AreSame(hive, SystemHives.FirstOf(_sector.dfHives, _galaxy.Plain.index));
        CollectionAssert.AreEqual(new[] { hive }, HivesOf(_galaxy.Plain).ToArray());
    }
}
