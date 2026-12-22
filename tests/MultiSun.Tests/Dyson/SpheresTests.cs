using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Dyson;
using MultiSun.Suns;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Dyson;

[TestClass]
public sealed class SpheresTests : IDisposable
{
    private readonly TestGalaxy _galaxy = new();
    private readonly DysonSphere[] _spheres = new DysonSphere[4];

    public SpheresTests() => GameMain.data = new GameData { dysonSpheres = _spheres };

    public void Dispose() => _galaxy.Dispose();

    [TestMethod]
    public void OnlyAHostsPlanetsHaveASystem()
    {
        Check.AreSame(SunRegistry.Systems.Single(), Spheres.SystemOf(_galaxy.Galaxy, 101));
        Check.AreSame(SunRegistry.Systems.Single(), Spheres.SystemOf(_galaxy.Galaxy, 105));
        Check.IsNull(Spheres.SystemOf(_galaxy.Galaxy, 201));
        Check.IsNull(Spheres.SystemOf(_galaxy.Galaxy, 301));
        Check.IsNull(Spheres.SystemOf(_galaxy.Galaxy, 99));
        Check.IsNull(Spheres.SystemOf(_galaxy.Galaxy, 9901));
    }

    [TestMethod]
    public void SlotsNameTheSunsInOrder()
    {
        var system = SunRegistry.Systems.Single();
        Check.AreSame(_galaxy.SunA, Spheres.SunAt(system, 0));
        Check.AreSame(_galaxy.SunB, Spheres.SunAt(system, 1));
        Check.IsNull(Spheres.SunAt(system, 2));
        Check.IsNull(Spheres.SunAt(system, -1));
    }

    [TestMethod]
    public void TheHostsSphereIsThePrimarySunsAndTheHostHoldsNone()
    {
        var system = SunRegistry.Systems.Single();
        Check.IsNull(Spheres.Primary(system));
        _spheres[_galaxy.SunA.index] = new DysonSphere { starData = _galaxy.SunA };
        _spheres[_galaxy.SunB.index] = new DysonSphere { starData = _galaxy.SunB };
        Check.AreSame(_spheres[2], Spheres.Primary(system));
        Check.AreSame(_spheres[3], Spheres.At(system, 1));
        Check.IsNull(Spheres.At(system, 2));
        Check.IsNull(_spheres[_galaxy.Host.index]);
    }

    [TestMethod]
    public void AStarIndexReadsAHostsPrimarySunAndOtherStarsOwn()
    {
        _spheres[_galaxy.SunA.index] = new DysonSphere { starData = _galaxy.SunA };
        _spheres[_galaxy.SunB.index] = new DysonSphere { starData = _galaxy.SunB };
        _spheres[_galaxy.Plain.index] = new DysonSphere { starData = _galaxy.Plain };
        Check.AreSame(_spheres[2], Spheres.AtStar(_spheres, _galaxy.Host.index));
        Check.AreSame(_spheres[2], Spheres.AtStar(_spheres, _galaxy.SunA.index));
        Check.AreSame(_spheres[3], Spheres.AtStar(_spheres, _galaxy.SunB.index));
        Check.AreSame(_spheres[1], Spheres.AtStar(_spheres, _galaxy.Plain.index));
        Check.IsNull(Spheres.AtStar(_spheres, 4));
        Check.IsNull(Spheres.AtStar(_spheres, -1));
        Check.IsNull(Spheres.AtStar(null, 0));
    }

    [TestMethod]
    public void AMissingSlotFallsBackToThePrimary()
    {
        Check.AreEqual(1, Spheres.SlotOrPrimary(1, 2));
        Check.AreEqual(0, Spheres.SlotOrPrimary(2, 2));
        Check.AreEqual(0, Spheres.SlotOrPrimary(-1, 2));
    }
}
