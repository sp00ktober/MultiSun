using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Edits;
using MultiSun.Lighting;

namespace MultiSun.Tests.Lighting;

[TestClass]
public class EditSetsTests
{
    private static string[] Named => EditSets.All.SelectMany(set => set.Shaders).ToArray();

    [TestMethod]
    public void EveryShaderIsNamedByOneSet()
    {
        var twice = Named.GroupBy(name => name).Where(group => group.Count() > 1).Select(group => group.Key).ToArray();
        CollectionAssert.AreEqual(Array.Empty<string>(), twice);
        Check.AreEqual(101, Named.Length);
    }

    [TestMethod]
    public void NoSetNamesAKeptShader()
    {
        CollectionAssert.AreEqual(Array.Empty<string>(), Named.Where(KeptShaders.Has).ToArray());
    }

    [TestMethod]
    public void LayerNineFamilyIsSurfaceReformAndGasGiants()
    {
        CollectionAssert.AreEquivalent(new[]
        {
            "VF Shaders/Forward/Planet Surface", "VF Shaders/Forward/Planet Surface Specular", "VF Shaders/Forward/Planet Surface Specular Color Shift",
            "VF Shaders/Forward/Terrain Reform", "Universe/GasGiant", "Universe/GasGiant2",
        }, EditSets.Terrain.ToArray());
    }
}
