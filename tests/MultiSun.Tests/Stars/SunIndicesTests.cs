using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Stars;

namespace MultiSun.Tests.Stars;

[TestClass]
public class SunIndicesTests
{
    [TestMethod]
    public void PlanNumbersSystemsAfterTheGeneratedStars()
    {
        CollectionAssert.AreEqual(new[] { 10, 12, 15 }, SunIndices.FirstIndices(10, new[] { 2, 3, 2 }, out var fitting));
        Check.AreEqual(3, fitting);
    }

    [TestMethod]
    public void RevisionOneRule()
    {
        Check.AreEqual(1, SunIndices.Revision);
        CollectionAssert.AreEqual(new[] { 81, 84, 86 }, SunIndices.FirstIndices(81, new[] { 3, 2, 4 }, out _));
    }

    [TestMethod]
    public void PlanStopsAtTheStarLimit()
    {
        SunIndices.FirstIndices(SunIndices.MaxStars - 3, new[] { 2, 2, 2 }, out var fitting);
        Check.AreEqual(1, fitting);
    }
}
