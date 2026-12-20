using System.Linq;
using HarmonyLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Nebula;
using MultiSun.Tests.Support;
using NebulaWorld.Universe;

namespace MultiSun.Tests.Nebula;

[TestClass]
public class LaunchPatchesTests
{
    [DataTestMethod]
    [DataRow("AddBullet")]
    [DataRow("AddRocket")]
    [DataRow("LaunchProjectile")]
    public void NebulasLaunchMethodsReadTheHostPlanet(string name)
    {
        var method = AccessTools.Method(typeof(LaunchManager), name);
        Check.IsNotNull(method);
        var code = LaunchPatches.ReplacePlanetReads(IlReader.Read(method), method, LaunchPatches.PlanetReads[name]);
        var real = AccessTools.Method(typeof(LaunchIds), nameof(LaunchIds.ToHostPlanet));
        Check.AreEqual(LaunchPatches.PlanetReads[name], code.Count(i => i.Calls(real)));
    }
}
