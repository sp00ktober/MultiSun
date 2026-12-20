using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Dyson;
using MultiSun.Suns;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Dyson;

[TestClass]
public sealed class BulletPatchesTests : IDisposable
{
    // Sun k sits at (k + 1) * 1000 + tick in x, 10 * tick in y.
    private static readonly FakeSunSource Source = new(1000, 10);

    private readonly TestGalaxy _galaxy = new();
    private readonly DysonSphere[] _spheres = new DysonSphere[4];

    public BulletPatchesTests()
    {
        foreach (var star in new[] { _galaxy.Plain, _galaxy.SunA, _galaxy.SunB })
            _spheres[star.index] = Sphere(star);
        GameMain.data = new GameData { dysonSpheres = _spheres };
        BulletPatches.Reset();
    }

    public void Dispose() => _galaxy.Dispose();

    private static DysonSphere Sphere(StarData star)
    {
        var sphere = new DysonSphere { starData = star, maxOrbitRadius = 5000f };
        sphere.swarm = new DysonSwarm(sphere) { bulletPool = new SailBullet[3], bulletCursor = 3 };
        sphere.rocketPool = new DysonRocket[3];
        sphere.rocketCursor = 3;
        sphere.swarm.bulletPool[1] = new SailBullet { id = 1, uEnd = new VectorLF3(8000, 0, 0) };
        sphere.swarm.bulletPool[2] = new SailBullet { id = 2, uEnd = new VectorLF3(0, 9000, 0) };
        sphere.rocketPool[1] = new DysonRocket { id = 1, uPos = new VectorLF3(100, 0, 0) };      // near the sun
        sphere.rocketPool[2] = new DysonRocket { id = 2, uPos = new VectorLF3(1e9, 0, 0) };      // far away
        return sphere;
    }

    [TestMethod]
    public void ReanchorMovesEndsAndNearRocketsByThePositionDifference()
    {
        _galaxy.SunB.uPosition = new VectorLF3(2000 + 500, 10.0 * 500, 0); // now: tick 500
        var moved = new VectorLF3(500 - 200, 10.0 * (500 - 200), 0); // pos(500) - pos(200)
        var sphere = _spheres[_galaxy.SunB.index];
        BulletPatches.Reanchor(_galaxy.SunB, Source, 200);
        Check.AreEqual(new VectorLF3(8000, 0, 0) + moved, sphere.swarm.bulletPool[1].uEnd);
        Check.AreEqual(new VectorLF3(0, 9000, 0) + moved, sphere.swarm.bulletPool[2].uEnd);
        Check.AreEqual(new VectorLF3(100, 0, 0) + moved, sphere.rocketPool[1].uPos);
        Check.AreEqual(new VectorLF3(1e9, 0, 0), sphere.rocketPool[2].uPos);
    }

    [TestMethod]
    public void ReanchorLeavesAStarThatIsNotASunAlone()
    {
        _galaxy.Plain.uPosition = new VectorLF3(5, 5, 5);
        BulletPatches.Reanchor(_galaxy.Plain, Source, 200);
        BulletPatches.Reanchor(_galaxy.Host, Source, 200);
        Check.AreEqual(new VectorLF3(8000, 0, 0), _spheres[_galaxy.Plain.index].swarm.bulletPool[1].uEnd);
        Check.AreEqual(new VectorLF3(100, 0, 0), _spheres[_galaxy.Plain.index].rocketPool[1].uPos);
    }

    [TestMethod]
    public void ReanchorSetsLastSoTheNextTickMovesNothingTwice()
    {
        _galaxy.SunA.uPosition = new VectorLF3(1000 + 500, 5000, 0);
        BulletPatches.Reanchor(_galaxy.SunA, Source, 200);
        var end = _spheres[_galaxy.SunA.index].swarm.bulletPool[1].uEnd;
        // A tick with the sun where it is: Last equals its position, so Follow has nothing to add.
        BulletPatches.Tick(SunRegistry.Galaxy);
        Check.AreEqual(end, _spheres[_galaxy.SunA.index].swarm.bulletPool[1].uEnd);
    }
}
