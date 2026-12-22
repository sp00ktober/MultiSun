using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.DarkFog;
using MultiSun.Suns;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.DarkFog;

[TestClass]
public class SeedPatchesTests
{
    private static readonly MethodInfo HostIndex = AccessTools.Method(typeof(SystemHives), nameof(SystemHives.HostIndex));

    [TestMethod]
    public void IndexTestOfSetForNewGameCountsByHostIndex()
    {
        var transpiler = typeof(SeedPatches).GetMethod("HostIndexForSeeding", BindingFlags.Static | BindingFlags.NonPublic);
        var original = IlReader.Read(AccessTools.Method(typeof(SpaceSector), nameof(SpaceSector.SetForNewGame)));
        var result = ((IEnumerable<CodeInstruction>)transpiler.Invoke(null, new object[] { original })).ToList();
        var calls = Enumerable.Range(0, result.Count).Where(index => result[index].Calls(HostIndex)).ToList();
        Check.AreEqual(1, calls.Count);
        Check.IsTrue(result[calls[0] + 1].LoadsConstant(SeedPatches.SeededStars), "the call precedes the 100 of the index test");
    }

    [TestMethod]
    public void SunBeyondTheSeededStarsUsesItsHostsIndex()
    {
        var galaxy = new GalaxyData { starCount = 130 };
        galaxy.stars = Enumerable.Range(0, 130).Select(index => new StarData { index = index, id = index + 1, galaxy = galaxy }).ToArray();
        SunRegistry.Reset(galaxy);
        try
        {
            SunRegistry.Add(new SunSystem(galaxy.stars[5], new[] { galaxy.stars[120], galaxy.stars[121] }));
            SunRegistry.Add(new SunSystem(galaxy.stars[110], new[] { galaxy.stars[122], galaxy.stars[123] }));
            Check.AreEqual(5, SystemHives.HostIndex(120));
            Check.AreEqual(5, SystemHives.HostIndex(121));
            Check.AreEqual(5, SystemHives.HostIndex(5));
            Check.IsTrue(SystemHives.HostIndex(121) < SeedPatches.SeededStars, "a sun of a seeded host is seeded");
            Check.AreEqual(110, SystemHives.HostIndex(122));
            Check.IsTrue(SystemHives.HostIndex(122) >= SeedPatches.SeededStars, "a sun of an unseeded host is not");
            Check.AreEqual(50, SystemHives.HostIndex(50));
            Check.AreEqual(500, SystemHives.HostIndex(500));
        }
        finally
        {
            SunRegistry.Reset(null);
        }
    }

    [TestMethod]
    public void WithoutAGalaxyTheIndexIsKept()
    {
        SunRegistry.Reset(null);
        Check.AreEqual(7, SystemHives.HostIndex(7));
    }
}
