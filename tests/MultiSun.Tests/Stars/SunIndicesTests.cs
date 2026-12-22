using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Stars;
using MultiSun.Tests.Support;
using TitanWorlds.Validation;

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

    // Star id n has astro ids n * 100 .. n * 100 + 99; the game's pose buffers end below their length.
    [TestMethod]
    public void MaxStarsFitsTheGamesPoseBuffers()
    {
        var lengths = IlReader.Read(AccessTools.Method(typeof(SectorModel), nameof(SectorModel.CreateGalaxyAstroBuffer)))
            .Where(instruction => instruction.opcode == OpCodes.Ldc_I4).Select(instruction => (int)instruction.operand).Distinct().ToList();
        CollectionAssert.AreEqual(new[] { 25600 }, lengths);
        Check.AreEqual(lengths[0] / 100 - 1, SunIndices.MaxStars);
        Check.AreEqual(GalaxyValidator.MaximumSupportedStars, SunIndices.MaxStars);
    }

    [TestMethod]
    public void PlanStopsAtTheStarLimit()
    {
        SunIndices.FirstIndices(SunIndices.MaxStars - 3, new[] { 2, 2, 2 }, out var fitting);
        Check.AreEqual(1, fitting);
    }
}
