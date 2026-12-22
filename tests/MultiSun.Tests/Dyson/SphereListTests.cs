using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Dyson;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Dyson;

// The editor's sphere list at a host: its suns stand for the local star.
[TestClass]
public sealed class SphereListTests : IDisposable
{
    private readonly TestGalaxy _galaxy = new();

    public SphereListTests() => GameMain.data = new GameData { galaxy = _galaxy.Galaxy, dysonSpheres = new DysonSphere[4] };

    public void Dispose() => _galaxy.Dispose();

    [TestMethod]
    public void AtAHostThePrimarySunIsTheLocalStar()
    {
        Local(_galaxy.Host);
        Check.AreSame(_galaxy.SunA, SpherePatches.ListedLocalStar(GameMain.data));
        Local(_galaxy.Plain);
        Check.AreSame(_galaxy.Plain, SpherePatches.ListedLocalStar(GameMain.data));
        Local(null);
        Check.IsNull(SpherePatches.ListedLocalStar(GameMain.data));
    }

    [TestMethod]
    public void TheLocalSystemsEmptySunsStayListed()
    {
        Local(_galaxy.Host);
        Check.IsFalse(SpherePatches.HiddenWhenEmpty(Empty(_galaxy.SunA)));
        Check.IsFalse(SpherePatches.HiddenWhenEmpty(Empty(_galaxy.SunB)));
        Check.IsTrue(SpherePatches.HiddenWhenEmpty(Empty(_galaxy.Plain)));
        Local(_galaxy.Plain);
        Check.IsTrue(SpherePatches.HiddenWhenEmpty(Empty(_galaxy.SunA)));
        Local(null);
        Check.IsTrue(SpherePatches.HiddenWhenEmpty(Empty(_galaxy.SunB)));
    }

    private static void Local(StarData star) =>
        AccessTools.PropertySetter(typeof(GameData), nameof(GameData.localStar)).Invoke(GameMain.data, new object[] { star });

    // A sphere without cells, structure or sails.
    private static DysonSphere Empty(StarData star) =>
        new() { starData = star, layersIdBased = new DysonSphereLayer[1], swarm = (DysonSwarm)RuntimeHelpers.GetUninitializedObject(typeof(DysonSwarm)) };
}
