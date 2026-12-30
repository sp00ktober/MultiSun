using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Stars;
using MultiSun.Suns;
using MultiSun.Tests.Support;
using TitanWorlds.Api;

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
        var made = StarAppender.Append(galaxy, source, source.HostIds, 0);

        Check.AreEqual(2, made.Count);
        Check.AreEqual(10, galaxy.starCount);
        Check.AreEqual(10, galaxy.stars.Length);
        Check.AreEqual(10, galaxy.graphNodes.Length);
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
            StarAppender.Append(galaxy, source, source.HostIds, 0);
            return SunRegistry.Systems.SelectMany(system => system.Suns).Select(sun => sun.index).ToArray();
        }
        CollectionAssert.AreEqual(Run(), Run());
    }

    [TestMethod]
    public void NoSystemsLeavesTheGalaxyAlone()
    {
        var galaxy = PlainGalaxy.Of(5);
        StarAppender.Append(galaxy, new FakeSunSource(), Array.Empty<int>(), 0);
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
            try { StarAppender.Append(galaxy, source, source.HostIds, 0); }
            finally { SunRegistry.Filled -= OnFilled; }
            CollectionAssert.AreEqual(new[] { (galaxy, hosts.Length, 5 + 2 * hosts.Length) }, seen);
        }
    }

    [TestMethod]
    public void AFailingFilledRollsTheGalaxyBack()
    {
        var galaxy = PlainGalaxy.Of(5);
        var (stars, nodes) = (galaxy.stars, galaxy.graphNodes);
        var source = new FakeSunSource();
        source.Systems.Add(PlainGalaxy.SystemOf(galaxy, 2, 2));
        source.Systems.Add(PlainGalaxy.SystemOf(galaxy, 4, 2));
        static void Fail(GalaxyData _) => throw new InvalidOperationException();
        SunRegistry.Filled += Fail;
        try { Check.ThrowsException<InvalidOperationException>(() => StarAppender.Append(galaxy, source, source.HostIds, 0)); }
        finally { SunRegistry.Filled -= Fail; }

        Check.AreEqual(5, galaxy.starCount);
        Check.AreSame(stars, galaxy.stars);
        Check.AreSame(nodes, galaxy.graphNodes);
        Check.AreEqual(0, SunRegistry.Systems.Count);
        Check.IsFalse(SunRegistry.IsSun(galaxy.StarById(2)));
    }

    [TestMethod]
    public void SystemsBeyondMaxStarsThrow()
    {
        var galaxy = PlainGalaxy.Of(SunIndices.MaxStars - 3);
        var source = new FakeSunSource();
        source.Systems.Add(PlainGalaxy.SystemOf(galaxy, 2, 2));
        source.Systems.Add(PlainGalaxy.SystemOf(galaxy, 4, 2));
        var failure = Check.ThrowsException<InvalidOperationException>(() => StarAppender.Append(galaxy, source, source.HostIds, 0));
        StringAssert.Contains(failure.Message, $"at most {SunIndices.MaxStars} fit");
        Check.AreEqual(SunIndices.MaxStars - 3, galaxy.starCount);
    }

    // 255 stars end at astro id 25599 of the game's 25700; past them the appender grows the table.
    [TestMethod]
    public void ARaisedLimitFitsMoreSuns()
    {
        var galaxy = PlainGalaxy.Of(StarCapacity.Default);
        var source = new FakeSunSource();
        source.Systems.Add(PlainGalaxy.SystemOf(galaxy, 2, 2));
        source.Systems.Add(PlainGalaxy.SystemOf(galaxy, StarCapacity.Default, 4));
        StarLimit.During(StarCapacity.Default + 6, () => StarAppender.Append(galaxy, source, source.HostIds, 0));

        Check.AreEqual(StarCapacity.Default + 6, galaxy.starCount);
        Check.AreEqual(StarCapacity.Default + 3, SunRegistry.Systems[1].Suns[0].id);
        Check.AreEqual((galaxy.starCount + 1) * 100, galaxy.astrosData.Length);
    }

    [TestMethod]
    public void HostsWithOneMemberThrow()
    {
        var galaxy = PlainGalaxy.Of(5);
        var source = new FakeSunSource();
        source.Systems.Add(PlainGalaxy.SystemOf(galaxy, 2, 1));
        Check.ThrowsException<InvalidOperationException>(() => StarAppender.Append(galaxy, source, source.HostIds, 0));
        Check.AreEqual(5, galaxy.starCount);
    }
}
