using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Stars;
using MultiSun.Suns;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Stars;

[TestClass]
public class StarAppenderTests
{
    [TestCleanup]
    public void Cleanup() => SunRegistry.Reset(null);

    [TestMethod]
    public void AppendGivesIdsAstroIdsAndRegistry()
    {
        var galaxy = PlainGalaxy.Of(5);
        var source = new FakeSunSource();
        source.Systems.Add(PlainGalaxy.SystemOf(galaxy, 4, 2)); // out of order on purpose
        source.Systems.Add(PlainGalaxy.SystemOf(galaxy, 2, 3));
        var taken = new List<int>();
        var made = StarAppender.Append(galaxy, source, 0, host => taken.Add(host.id));

        Check.AreEqual(2, made.Count);
        Check.AreEqual(10, galaxy.starCount);
        Check.AreEqual(10, galaxy.stars.Length);
        Check.AreEqual(10, galaxy.graphNodes.Length);
        CollectionAssert.AreEqual(new[] { 2, 4 }, taken);
        Check.AreEqual(2, SunRegistry.Systems[0].Host.id);
        Check.AreEqual(3, SunRegistry.Systems[0].Suns.Count);
        var sun = SunRegistry.Systems[0].Suns[1];
        Check.AreEqual(6, sun.index);
        Check.AreEqual(7, sun.id);
        Check.AreEqual(700, sun.astroId);
        Check.AreSame(galaxy, sun.galaxy);
        Check.AreSame(sun, galaxy.stars[6]);
        Check.AreEqual(0, sun.planets.Length);
        Check.AreEqual(8, sun.hiveAstroOrbits.Length);
        Check.AreEqual(sun.uPosition.x, galaxy.astrosData[700].uPos.x);
        Check.AreEqual(EAstroType.Star, galaxy.astrosData[700].type);
    }

    [TestMethod]
    public void AppendIsTheSameEveryTime()
    {
        int[] Run()
        {
            var galaxy = PlainGalaxy.Of(5);
            var source = new FakeSunSource();
            source.Systems.Add(PlainGalaxy.SystemOf(galaxy, 3, 2));
            StarAppender.Append(galaxy, source, 0, _ => { });
            return SunRegistry.Systems.SelectMany(system => system.Suns).Select(sun => sun.index).ToArray();
        }
        CollectionAssert.AreEqual(Run(), Run());
    }

    [TestMethod]
    public void NoSystemsLeavesTheGalaxyAlone()
    {
        var galaxy = PlainGalaxy.Of(5);
        StarAppender.Append(galaxy, new FakeSunSource(), 0, _ => Check.Fail("no takeover"));
        Check.AreEqual(5, galaxy.starCount);
        Check.AreEqual(0, SunRegistry.Systems.Count);
    }

    [TestMethod]
    public void FilledFiresOnceAfterAllSystems()
    {
        foreach (var hosts in new[] { new[] { 2, 4 }, Array.Empty<int>() })
        {
            var galaxy = PlainGalaxy.Of(5);
            var source = new FakeSunSource();
            foreach (var hostId in hosts)
                source.Systems.Add(PlainGalaxy.SystemOf(galaxy, hostId, 2));
            var seen = new List<(GalaxyData, int, int)>();
            void OnFilled(GalaxyData filledGalaxy) => seen.Add((filledGalaxy, SunRegistry.Systems.Count, filledGalaxy.starCount));
            SunRegistry.Filled += OnFilled;
            try { StarAppender.Append(galaxy, source, 0, _ => { }); }
            finally { SunRegistry.Filled -= OnFilled; }
            CollectionAssert.AreEqual(new[] { (galaxy, hosts.Length, 5 + 2 * hosts.Length) }, seen);
        }
    }

    [TestMethod]
    public void AFailingTakeOverRollsTheGalaxyBack()
    {
        var galaxy = PlainGalaxy.Of(5);
        var (stars, nodes) = (galaxy.stars, galaxy.graphNodes);
        var source = new FakeSunSource();
        source.Systems.Add(PlainGalaxy.SystemOf(galaxy, 2, 2));
        source.Systems.Add(PlainGalaxy.SystemOf(galaxy, 4, 2));
        Check.ThrowsException<InvalidOperationException>(() => StarAppender.Append(galaxy, source, 0, _ => throw new InvalidOperationException()));

        Check.AreEqual(5, galaxy.starCount);
        Check.AreSame(stars, galaxy.stars);
        Check.AreSame(nodes, galaxy.graphNodes);
        Check.AreEqual(0, SunRegistry.Systems.Count);
        Check.IsFalse(SunRegistry.IsSun(galaxy.StarById(2)));
    }
}
