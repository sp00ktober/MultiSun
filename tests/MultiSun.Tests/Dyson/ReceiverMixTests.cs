using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Dyson;

namespace MultiSun.Tests.Dyson;

[TestClass]
public class ReceiverMixTests
{
    private static readonly long[] None = new long[4];

    private static (float Total, float[] Fraction) Split(float[] strength, long[] output)
    {
        var fraction = new float[4];
        var total = ReceiverMix.Split(strength.Length, strength, output, fraction);
        return (total, fraction);
    }

    [TestMethod]
    public void OneSunIsTheGamesValues()
    {
        var (total, fraction) = Split(new[] { 0.6f }, new[] { 100L });
        Check.AreEqual(0.6f, total);
        Check.AreEqual(1f, fraction[0]);
    }

    [TestMethod]
    public void UnderTheRatingEachSunGivesItsOwn()
    {
        var (total, fraction) = Split(new[] { 0.4f, 0.5f }, new[] { 1L, 1000L });
        Check.AreEqual(0.9f, total, 1e-6);
        Check.AreEqual(1f, fraction[0]);
        Check.AreEqual(1f, fraction[1]);
    }

    [TestMethod]
    public void PastTheRatingSharesFollowOutput()
    {
        var (total, fraction) = Split(new[] { 1f, 1f }, new[] { 300L, 100L });
        Check.AreEqual(1f, total, 1e-6);
        Check.AreEqual(0.75f, fraction[0], 1e-6);
        Check.AreEqual(0.25f, fraction[1], 1e-6);
    }

    [TestMethod]
    public void AnEmptySphereTakesNoShare()
    {
        var (total, fraction) = Split(new[] { 1f, 1f }, new[] { 0L, 100L });
        Check.AreEqual(1f, total);
        Check.AreEqual(0f, fraction[0]);
        Check.AreEqual(1f, fraction[1]);
    }

    [TestMethod]
    public void NoOutputAnywhereKeepsTheFacingStrength()
    {
        var (total, fraction) = Split(new[] { 1f, 1f }, None);
        Check.AreEqual(1f, total, 1e-6);
        Check.AreEqual(0.5f, fraction[0], 1e-6);
        Check.AreEqual(0.5f, fraction[1], 1e-6);
    }

    [TestMethod]
    public void ASunSeenSideOnGivesAtMostItsStrength()
    {
        // The big sphere would take almost all by output, but the receiver sees its sun at 0.3 only.
        var (total, fraction) = Split(new[] { 0.3f, 1f }, new[] { 1000L, 1L });
        Check.AreEqual(1f, total, 1e-6);
        Check.AreEqual(1f, fraction[0]);
        Check.AreEqual(0.7f, fraction[1], 1e-6);
    }

    [TestMethod]
    public void SharesStayWithinStrengthAndRating()
    {
        var random = new Random(7);
        for (var run = 0; run < 2000; run++)
        {
            var count = random.Next(1, 5);
            var strength = Enumerable.Range(0, count).Select(_ => random.Next(3) == 0 ? 1f : (float)random.NextDouble()).ToArray();
            var output = Enumerable.Range(0, count).Select(_ => random.Next(3) == 0 ? 0L : random.Next(1, 1000)).ToArray();
            var (total, fraction) = Split(strength, output);
            var counted = output.Any(amount => amount > 0) ? strength.Where((_, sun) => output[sun] > 0).Sum() : strength.Sum();
            var share = strength.Select((value, sun) => value * fraction[sun]).ToArray();
            Check.AreEqual(Math.Min(1f, counted), total, 1e-5, $"run {run}");
            Check.AreEqual(total, share.Sum(), 1e-5, $"run {run}");
            for (var sun = 0; sun < count; sun++)
                Check.IsTrue(fraction[sun] >= 0 && fraction[sun] <= 1 + 1e-6, $"run {run} sun {sun}: {fraction[sun]}");
        }
    }

    [TestMethod]
    public void WarmupIsTheGamesAtTheTotalStrength()
    {
        Check.AreEqual((1f - 0.75f) * 4f * 1.3888889E-05f, ReceiverMix.WarmupSpeed(1f));
        Check.IsTrue(ReceiverMix.WarmupSpeed(0.5f) < 0);
    }

    [TestMethod]
    public void ResponseIsTheCapacityWeightedMean()
    {
        // 300 from a sun whose sphere delivers all, 100 from one that delivers half.
        Check.AreEqual(0.875f, ReceiverMix.Response(2, new[] { 300L, 100L }, new[] { 1f, 0.5f }, 0.1f), 1e-6);
    }

    [TestMethod]
    public void ResponseWithoutCapacityIsTheFallback() => Check.AreEqual(0.3f, ReceiverMix.Response(2, None, new[] { 1f, 1f }, 0.3f));
}
