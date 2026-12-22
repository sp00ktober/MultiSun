using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Dyson;
using MultiSun.Suns;
using UnityEngine;

namespace MultiSun.Tests.Dyson;

// ReceiverPatches.Req against the game's own PowerGeneratorComponent.EnergyCap_Gamma_Req, on a made-up two-sun system.
[TestClass]
public class ReceiverPatchesTests
{
    private const double AU = GalaxyData.AU;
    private StarData _host, _near, _far;
    private PlanetFactory _factory;
    private DysonSphere[] _spheres;

    private static StarData Star(int index, double x, double z, float luminosity, GalaxyData galaxy) =>
        new() { index = index, id = index + 1, galaxy = galaxy, luminosity = luminosity, uPosition = new VectorLF3(x * AU, 0, z * AU), planets = Array.Empty<PlanetData>() };

    // A factory that only knows its planet: the engine builds the real one.
    private static PlanetFactory FactoryOf(PlanetData planet)
    {
        var factory = (PlanetFactory)RuntimeHelpers.GetUninitializedObject(typeof(PlanetFactory));
        typeof(PlanetFactory).GetField("<planet>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(factory, planet);
        return factory;
    }

    [TestInitialize]
    public void Init()
    {
        ItemProto.catalystAbilityById = new float[16];
        var galaxy = new GalaxyData();
        _host = Star(0, 0, 0, 0, galaxy);
        _near = Star(1, 2, 0, 1f, galaxy);   // 2 AU along +x
        _far = Star(2, 0, 4, 1f, galaxy);    // 4 AU along +z: a quarter of the flux
        galaxy.stars = new[] { _host, _near, _far };
        galaxy.starCount = 3;
        var planet = new PlanetData { id = 101, star = _host, galaxy = galaxy, uPosition = VectorLF3.zero, runtimeRotation = Quaternion.identity };
        _host.planets = new[] { planet };
        _factory = FactoryOf(planet);
        SunRegistry.Reset(galaxy);
        SunRegistry.Add(new SunSystem(_host, new[] { _near, _far }));
        _spheres = new[] { null, new DysonSphere { starData = _near, grossRadius = 4000f }, new DysonSphere { starData = _far, grossRadius = 4000f } };
        GameMain.data = new GameData { dysonSpheres = _spheres };
        GameMain.gameTick = 1000;
        ReceiverSnapshots.Reset();
    }

    [TestCleanup]
    public void Cleanup()
    {
        SunRegistry.Reset(null);
        GameMain.data = null;
    }

    private static PowerGeneratorComponent Receiver(Vector3 normal) =>
        new() { id = 1, gamma = true, x = normal.x, y = normal.y, z = normal.z, genEnergyPerTick = 1000000, productId = 0 };

    private static long Alone(PowerGeneratorComponent receiver, Vector3 sun, float increase, out PowerGeneratorComponent result)
    {
        result = receiver;
        return result.EnergyCap_Gamma_Req(sun.x, sun.y, sun.z, increase, 0.9f);
    }

    // The game's own evaluation with the near sun (2 AU along +x) or the far one (4 AU along +z) alone.
    private static long NearAlone(Vector3 normal, out PowerGeneratorComponent alone) =>
        Alone(Receiver(normal), Vector3.right, 4000f / (float)(2 * AU), out alone);

    private static long FarAlone(Vector3 normal, out PowerGeneratorComponent alone) =>
        Alone(Receiver(normal), Vector3.forward, 4000f / (float)(4 * AU), out alone);

    private long RequestFromSuns(ref PowerGeneratorComponent receiver) =>
        ReceiverPatches.RequestFromAllSuns(ref receiver, 0, 0, 0, 0, 0.9f, _factory);

    private static long Part(double fraction, long value) => (long)Math.Round(fraction * value);

    private void Output(long near, long far)
    {
        _spheres[1].energyGenCurrentTick = near;
        _spheres[2].energyGenCurrentTick = far;
    }

    [TestMethod]
    public void FacingBothSplitsTheRatingByOutput()
    {
        Output(300, 100);
        var normal = new Vector3(1, 0, 1).normalized;
        var receiver = Receiver(normal);
        var request = RequestFromSuns(ref receiver);

        var requestNear = NearAlone(normal, out var nearAlone);
        var requestFar = FarAlone(normal, out var farAlone);
        Check.AreEqual(1f, nearAlone.currentStrength, "each sun alone gives a full strength");
        Check.AreEqual(1f, farAlone.currentStrength);
        // The near sun is the primary (slot 0): its share is returned; the far one's goes to its sphere.
        Check.AreEqual(Part(0.75, requestNear), request);
        Check.AreEqual(Part(0.25, requestFar), _spheres[2].energyReqCurrentTick);
        Check.AreEqual(0L, _spheres[1].energyReqCurrentTick);
        Check.AreEqual(Part(0.75, nearAlone.capacityCurrentTick) + Part(0.25, farAlone.capacityCurrentTick), receiver.capacityCurrentTick);
        Check.AreEqual(1f, receiver.currentStrength, 1e-6, "capped at the rating");
    }

    [TestMethod]
    public void AnEmptySphereLeavesTheRatingToTheOther()
    {
        Output(100, 0);
        var normal = new Vector3(1, 0, 1).normalized;
        var receiver = Receiver(normal);
        var request = RequestFromSuns(ref receiver);
        var requestNear = NearAlone(normal, out var nearAlone);
        Check.AreEqual(requestNear, request);
        Check.AreEqual(nearAlone.capacityCurrentTick, receiver.capacityCurrentTick);
        Check.AreEqual(nearAlone.currentStrength, receiver.currentStrength);
        Check.AreEqual(nearAlone.warmupSpeed, receiver.warmupSpeed);
        Check.AreEqual(0L, _spheres[2].energyReqCurrentTick);
    }

    [TestMethod]
    public void FacingAwayFromASunRequestsNothingFromIt()
    {
        Output(100, 100);
        var away = Receiver(-Vector3.right);
        var behind = RequestFromSuns(ref away);
        // The far sun is seen side on, under the rating: its own evaluation in full.
        var requestFar = FarAlone(-Vector3.right, out var farAlone);
        Check.AreEqual(0L, behind, "a receiver facing away from the primary sun requests nothing from it");
        Check.AreEqual(requestFar, _spheres[2].energyReqCurrentTick);
        Check.AreEqual(farAlone.currentStrength, away.currentStrength);
    }

    [TestMethod]
    public void ResponseMixesTheSpheresByCapacity()
    {
        Output(100, 100);
        var receiver = Receiver(new Vector3(1, 0, 1).normalized);
        RequestFromSuns(ref receiver);
        // Near sphere delivers everything, far one nothing: the mix is the near share of the capacity.
        _spheres[1].energyReqCurrentTick = 100;
        _spheres[2].energyGenCurrentTick = 0;
        _spheres[2].energyReqCurrentTick = 100;
        var frame = ReceiverSnapshots.Latest(_factory);
        Check.IsNotNull(frame);
        var total = frame.Capacities[0] + frame.Capacities[1];
        var mix = ReceiverMix.Response(2, frame.Capacities, new[] { _spheres[1].energyRespCoef, _spheres[2].energyRespCoef }, 0f);
        Check.AreEqual((float)frame.Capacities[0] / total, mix, 1e-5);
        Check.AreEqual(0.5f, mix, 1e-5);
    }

    [TestMethod]
    public void TheDashboardGetsTheMixFromTheNewestFrameOfTheFactory()
    {
        Output(100, 100);
        var receiver = Receiver(new Vector3(1, 0, 1).normalized);
        RequestFromSuns(ref receiver);
        _spheres[1].energyReqCurrentTick = 100;
        _spheres[2].energyGenCurrentTick = 0;
        _spheres[2].energyReqCurrentTick = 100;
        ReceiverSnapshots.Latest(_factory).Tick = -1; // the frame of an earlier tick
        Check.AreEqual(0.5f, ReceiverPatches.ResponseOf(_spheres[1], _factory), 1e-5, "the frame of the tick before still counts");
        Check.AreEqual(_spheres[1].energyRespCoef, ReceiverPatches.ResponseOf(_spheres[1], null), 1e-5);
        Check.AreEqual(0f, ReceiverPatches.ResponseOf(null, null));
    }

    [TestMethod]
    public void AnOrdinaryStarKeepsTheGamesFormula()
    {
        var plain = new StarData { index = 3, id = 4, galaxy = _host.galaxy, luminosity = 1f, uPosition = new VectorLF3(AU, 0, 0) };
        var planet = new PlanetData { id = 401, star = plain, galaxy = _host.galaxy, runtimeRotation = Quaternion.identity };
        var factory = FactoryOf(planet);
        var receiver = Receiver(Vector3.right);
        var expected = Alone(Receiver(Vector3.right), Vector3.right, 0.1f, out var alone);
        Check.AreEqual(expected, ReceiverPatches.RequestFromAllSuns(ref receiver, 1, 0, 0, 0.1f, 0.9f, factory));
        Check.AreEqual(alone.capacityCurrentTick, receiver.capacityCurrentTick);
        Check.AreEqual(alone.warmupSpeed, receiver.warmupSpeed);
        Check.IsNull(ReceiverSnapshots.GetOrBuild(factory));
    }
}
