using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Dyson;
using MultiSun.Suns;
using MultiSun.Tests.Support;
using UnityEngine;

namespace MultiSun.Tests.Dyson;

[TestClass]
public sealed class DysonFeatureTests
{
    private TestGalaxy _galaxy;

    [TestInitialize]
    public void Setup()
    {
        _galaxy = new TestGalaxy();
        var planet = new PlanetData { id = 101, star = _galaxy.Host, galaxy = _galaxy.Galaxy, runtimeRotation = Quaternion.identity };
        _galaxy.Host.planets = new[] { planet };
        var factory = (PlanetFactory)RuntimeHelpers.GetUninitializedObject(typeof(PlanetFactory));
        typeof(PlanetFactory).GetField("<planet>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(factory, planet);
        GameMain.data = new GameData { dysonSpheres = new DysonSphere[4] };
        GameMain.gameTick = 1000;
        DysonFeature.Subscribe();
        ReceiverSnapshots.Reset();
        BulletPatches.Reset();
        ReceiverSnapshots.GetOrBuild(factory);
        BulletPatches.Tick(_galaxy.Galaxy);
        Check.AreEqual(1, ReceiverSnapshots.Count);
        Check.AreEqual(2, BulletPatches.Tracked);
    }

    [TestCleanup]
    public void Cleanup()
    {
        DysonFeature.Unsubscribe();
        _galaxy.Dispose();
        ReceiverSnapshots.Reset();
        BulletPatches.Reset();
    }

    [TestMethod]
    public void ReleaseForgetsTheWorldsState()
    {
        SunRegistry.Release(_galaxy.Galaxy); // a world without wide hosts never raises Filled afterwards
        Check.AreEqual(0, ReceiverSnapshots.Count);
        Check.AreEqual(0, BulletPatches.Tracked);
    }

    [TestMethod]
    public void FilledForgetsTheWorldsState()
    {
        SunRegistry.Complete();
        Check.AreEqual(0, ReceiverSnapshots.Count);
        Check.AreEqual(0, BulletPatches.Tracked);
    }
}
