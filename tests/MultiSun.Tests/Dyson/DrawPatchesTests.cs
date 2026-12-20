using System;
using System.Linq;
using HarmonyLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Dyson;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Dyson;

[TestClass]
public sealed class DrawPatchesTests : IDisposable
{
    private readonly TestGalaxy _galaxy = new();

    public DrawPatchesTests()
    {
        GameMain.data = new GameData();
        View(_galaxy.Host);
        DysonSphere.renderPlace = ERenderPlace.Universe;
    }

    public void Dispose() => _galaxy.Dispose();

    private static void View(StarData star) => AccessTools.Property(typeof(GameData), nameof(GameData.localStar)).SetValue(GameMain.data, star);

    private static DysonSwarm Swarm(StarData star) => new(new DysonSphere { starData = star });

    [TestMethod]
    public void ASunsSwarmIsDrawnInEitherOrder()
    {
        var sun = Swarm(_galaxy.SunB);
        Check.IsTrue(DrawPatches.IsDrawn(sun, null), "serial tick");
        Check.IsTrue(DrawPatches.IsDrawn(null, sun), "parallel tick");
    }

    [TestMethod]
    public void AnotherStarsSwarmIsNotDrawn()
    {
        var plain = Swarm(_galaxy.Plain);
        Check.IsFalse(DrawPatches.IsDrawn(plain, null));
        Check.IsFalse(DrawPatches.IsDrawn(null, plain));
        View(_galaxy.Plain);
        Check.IsFalse(DrawPatches.IsDrawn(plain, Swarm(_galaxy.SunB)));
        Check.IsTrue(DrawPatches.IsDrawn(plain, plain));
    }

    [TestMethod]
    [DataRow("DysonSwarmGameTick")]
    [DataRow("_dyson_sphere_bullet_parallel")]
    public void BothTicksAskRendersOnce(string name)
    {
        var method = AccessTools.Method(typeof(GameLogic), name);
        var code = DrawPatches.ReplaceSwarmComparison(IlReader.Read(method), method);
        Check.AreEqual(1, code.Count(instruction => instruction.Calls(AccessTools.Method(typeof(DrawPatches), nameof(DrawPatches.IsDrawn)))));
    }
}
