using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Dyson;
using MultiSun.Suns;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Dyson;

// The editor's sphere list at a host: its suns stand for the local star.
[TestClass]
public sealed class SphereListTests : IDisposable
{
    private readonly TestGalaxy _galaxy = new();

    private readonly List<int> _created = new();

    public SphereListTests()
    {
        GameMain.data = new GameData { galaxy = _galaxy.Galaxy, dysonSpheres = new DysonSphere[4] };
        Spheres.Create = index =>
        {
            _created.Add(index);
            return GameMain.data.dysonSpheres[index] ??= Empty(_galaxy.Galaxy.stars[index]);
        };
    }

    public void Dispose()
    {
        Spheres.Create = index => GameMain.data.CreateDysonSphere(index);
        SpherePatches.SpheresComeFromHost = () => false;
        SpherePatches.AfterRefresh();
        _galaxy.Dispose();
    }

    [TestMethod]
    public void InitCreatesNoSunSphereWhenOneExists()
    {
        Local(_galaxy.Host);
        GameMain.data.dysonSpheres[1] = Empty(_galaxy.Plain);
        SpherePatches.BeforeReset();
        Check.AreEqual(0, _created.Count);
    }

    [TestMethod]
    public void InitCreatesStarZeroSphereWhenNoneExists()
    {
        Local(_galaxy.Host);
        SpherePatches.BeforeReset();
        CollectionAssert.AreEqual(new[] { 0 }, _created);
    }

    [TestMethod]
    public void OpeningCreatesTheLocalSystemsSuns()
    {
        Local(_galaxy.Host);
        SpherePatches.BeforeOpen();
        CollectionAssert.AreEqual(new[] { 2, 3 }, _created);
        _created.Clear();
        Local(_galaxy.Plain);
        SpherePatches.BeforeOpen();
        Check.AreEqual(0, _created.Count);
    }

    [TestMethod]
    public void OpeningOnAClientCreatesNoSunSphere()
    {
        SpherePatches.SpheresComeFromHost = () => true;
        GameMain.data.dysonSpheres[1] = Empty(_galaxy.Plain);
        Local(_galaxy.Host);
        SpherePatches.BeforeOpen();
        SpherePatches.BeforeRefresh(false);
        Check.AreEqual(0, _created.Count);
    }

    [TestMethod]
    public void TheStarZeroFallbackStillAppliesOnAClient()
    {
        SpherePatches.SpheresComeFromHost = () => true;
        Local(null);
        SpherePatches.BeforeRefresh(true);
        CollectionAssert.AreEqual(new[] { 2 }, _created);
    }

    [TestMethod]
    public void EmptyListAtAHostListsStarZerosPrimarySun()
    {
        GameMain.data.dysonSpheres[1] = Empty(_galaxy.Plain);
        Local(null);
        SpherePatches.BeforeRefresh(true);
        CollectionAssert.AreEqual(new[] { 2 }, _created);
        Check.IsFalse(SpherePatches.HiddenWhenEmpty(GameMain.data.dysonSpheres[2]));
        SpherePatches.AfterRefresh();
        Check.IsTrue(SpherePatches.HiddenWhenEmpty(GameMain.data.dysonSpheres[2]));
    }

    [TestMethod]
    public void EmptyListWithAnOrdinaryLocalStarListsStarZerosPrimarySun()
    {
        Local(_galaxy.Plain);
        SpherePatches.BeforeRefresh(true);
        CollectionAssert.AreEqual(new[] { 2 }, _created);
    }

    [TestMethod]
    public void NonEmptyListNeedsNoFallback()
    {
        GameMain.data.dysonSpheres[1] = Empty(_galaxy.Plain);
        Local(_galaxy.Plain);
        SpherePatches.BeforeRefresh(true);
        _created.Clear();
        SpherePatches.AfterRefresh();
        SpherePatches.ListStarZeroFallback(false);
        Check.AreEqual(0, _created.Count);
    }

    [TestMethod]
    public void NoFallbackWhenStarZeroIsNotAHost()
    {
        SunRegistry.Reset(_galaxy.Galaxy);
        SpherePatches.BeforeRefresh(true);
        Check.AreEqual(0, _created.Count);
    }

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
