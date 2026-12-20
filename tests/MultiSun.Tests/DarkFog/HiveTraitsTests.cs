using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.DarkFog;

namespace MultiSun.Tests.DarkFog;

[TestClass]
public class HiveTraitsTests
{
    private static readonly HiveTraits Host = new(0.4f, 1, 3, 5);
    private static readonly HiveTraits Own = new(0.8f, 0, 1, 2);

    [TestMethod]
    public void PrimaryTakesTheHostsTraits()
    {
        var traits = HiveTraits.For(true, new HiveTraits(1f, 0, 0, 0), Host);
        Check.AreEqual((0.4f, 1, 3, 5), (traits.SafetyFactor, traits.PatternLevel, traits.InitialCount, traits.MaxCount));
    }

    [TestMethod]
    public void CompanionKeepsItsOwn()
    {
        var traits = HiveTraits.For(false, Own, Host);
        Check.AreEqual((0.8f, 0, 1, 2), (traits.SafetyFactor, traits.PatternLevel, traits.InitialCount, traits.MaxCount));
    }

    [TestMethod]
    public void CountsStayWithinTheEightSlots()
    {
        var traits = HiveTraits.For(false, new HiveTraits(0.5f, 0, 12, 20), Host);
        Check.AreEqual((8, 8), (traits.InitialCount, traits.MaxCount));
    }

    [TestMethod]
    public void InitialNeverExceedsMax()
    {
        var traits = HiveTraits.For(false, new HiveTraits(0.5f, 0, 4, 2), Host);
        Check.AreEqual((2, 2), (traits.InitialCount, traits.MaxCount));
    }

    [TestMethod]
    public void NoneKeepsTheTraitsAndDropsTheCounts()
    {
        var traits = Own.WithoutHives();
        Check.AreEqual((0.8f, 0, 0), (traits.SafetyFactor, traits.PatternLevel, traits.MaxCount));
    }

    [TestMethod]
    public void ApplyWritesTheStar()
    {
        var star = new StarData();
        Host.ApplyTo(star);
        Check.AreEqual((0.4f, 1, 3, 5), (star.safetyFactor, star.hivePatternLevel, star.initialHiveCount, star.maxHiveCount));
    }
}
