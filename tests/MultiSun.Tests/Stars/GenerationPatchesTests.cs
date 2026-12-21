using System.Linq;
using System.Reflection;
using HarmonyLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MultiSun.Tests.Stars;

[TestClass]
public class GenerationPatchesTests
{
    [TestMethod]
    public void NothingPatchesCreateGalaxy()
    {
        var patched = new[] { typeof(Plugin).Assembly, typeof(MultiSun.Nebula.NebulaPlugin).Assembly }
            .SelectMany(assembly => assembly.GetTypes())
            .SelectMany(type => new[] { type.GetCustomAttributes<HarmonyPatch>() }.Concat(type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .Select(method => method.GetCustomAttributes<HarmonyPatch>())))
            .SelectMany(attributes => attributes)
            .Where(attribute => attribute.info.declaringType == typeof(UniverseGen) && attribute.info.methodName == nameof(UniverseGen.CreateGalaxy));
        Check.AreEqual(0, patched.Count(), "Titan Worlds calls the sun provider; no patch on CreateGalaxy orders against it");
    }
}
