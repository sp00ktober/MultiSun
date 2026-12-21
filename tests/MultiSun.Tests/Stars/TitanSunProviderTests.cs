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
public class TitanSunProviderTests
{
    private readonly List<string> _events = new();
    private GalaxyData _galaxy;
    private FakeSunSource _source;
    private TitanSunProvider _provider;

    [TestInitialize]
    public void Setup()
    {
        _galaxy = PlainGalaxy.Of(5);
        _source = new FakeSunSource();
        _source.Systems.Add(PlainGalaxy.SystemOf(_galaxy, 4, 2)); // out of order on purpose
        _source.Systems.Add(PlainGalaxy.SystemOf(_galaxy, 2, 3));
        _provider = new TitanSunProvider(_source, host => _events.Add($"takeover {host.id}"), () => 0);
        SunRegistry.Filled += OnFilled;
    }

    [TestCleanup]
    public void Cleanup()
    {
        SunRegistry.Filled -= OnFilled;
        SunRegistry.Reset(null);
        TestOverrides.ReverseSystemOrder = false;
    }

    private void OnFilled(GalaxyData _) => _events.Add("filled");

    [TestMethod]
    public void SpansMatchTheRegistry()
    {
        var spans = _provider.CreateSuns(_galaxy, new[] { 2, 4 });
        CollectionAssert.AreEqual(new[] { new SunSpan(2, 6, 3), new SunSpan(4, 9, 2) }, new List<SunSpan>(spans));
        foreach (var span in spans)
        {
            var suns = SunRegistry.Systems.First(system => system.Host.id == span.HostStarId).Suns;
            Check.AreEqual(suns.Count, span.SunCount);
            Check.AreEqual(suns[0].id, span.FirstSunStarId);
            Check.AreEqual(suns[^1].id, span.FirstSunStarId + span.SunCount - 1);
        }
    }

    [TestMethod]
    public void TakeOverRunsAfterFilledForEachSpanHost()
    {
        _provider.CreateSuns(_galaxy, new[] { 2, 4 });
        CollectionAssert.AreEqual(new[] { "filled", "takeover 2", "takeover 4" }, _events);
    }

    [TestMethod]
    public void DiscardReleasesTheRegistry()
    {
        var released = 0;
        void OnReleased() => released++;
        SunRegistry.Released += OnReleased;
        try
        {
            _provider.CreateSuns(_galaxy, new[] { 2, 4 });
            _provider.Discard(_galaxy);
        }
        finally { SunRegistry.Released -= OnReleased; }
        Check.AreEqual(1, released);
        Check.IsNull(SunRegistry.Galaxy);
        Check.AreEqual(0, SunRegistry.Systems.Count);
    }

    [TestMethod]
    public void SourceMemberKLandsAtFirstSunSlotPlusK()
    {
        var spans = _provider.CreateSuns(_galaxy, new[] { 2, 4 });
        foreach (var span in spans)
        {
            var members = _source.Systems.First(system => system.Host.id == span.HostStarId).Members;
            for (var k = 0; k < members.Count; k++)
            {
                Check.AreSame(members[k], _galaxy.stars[span.FirstSunStarId - 1 + k]);
                Check.AreEqual(span.FirstSunStarId + k, members[k].id);
            }
        }
    }

    [TestMethod]
    public void ReverseOrderChangesTheSpans()
    {
        TestOverrides.ReverseSystemOrder = true;
        var spans = _provider.CreateSuns(_galaxy, new[] { 2, 4 });
        CollectionAssert.AreEqual(new[] { new SunSpan(2, 8, 3), new SunSpan(4, 6, 2) }, new List<SunSpan>(spans)); // still in host order
    }

    [TestMethod]
    public void NoHostsMakeNoSpans()
    {
        Check.AreEqual(0, _provider.CreateSuns(_galaxy, Array.Empty<int>()).Count);
        CollectionAssert.AreEqual(new[] { "filled" }, _events);
    }
}
