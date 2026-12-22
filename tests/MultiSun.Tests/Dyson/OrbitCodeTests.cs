using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Dyson;

namespace MultiSun.Tests.Dyson;

[TestClass]
public class OrbitCodeTests
{
    [TestMethod]
    public void SlotZeroIsVanillasValue()
    {
        for (var orbit = 0; orbit <= 20; orbit++)
        {
            Check.AreEqual(orbit, OrbitCode.Encode(0, orbit));
            Check.AreEqual(0, OrbitCode.Slot(orbit));
            Check.AreEqual(orbit, OrbitCode.Orbit(orbit));
        }
    }

    [TestMethod]
    public void EncodeRoundTripsEverySlotAndOrbit()
    {
        for (var slot = 0; slot < 4; slot++)
            for (var orbit = 0; orbit <= 20; orbit++)
            {
                var code = OrbitCode.Encode(slot, orbit);
                Check.AreEqual(slot, OrbitCode.Slot(code));
                Check.AreEqual(orbit, OrbitCode.Orbit(code));
            }
    }

    [TestMethod]
    public void NegativeCodesKeepNoSlot()
    {
        Check.AreEqual(0, OrbitCode.Slot(-1));
        Check.AreEqual(-1, OrbitCode.Orbit(-1));
        Check.AreEqual(-1, OrbitCode.Encode(2, -1));
    }

    [TestMethod]
    public void KeepDropsTheSlotOfOrbitZeroUnlessAuto()
    {
        Check.AreEqual(0, OrbitCode.EncodeKept(2, 0, false));
        Check.AreEqual(OrbitCode.Stride * 2, OrbitCode.EncodeKept(2, 0, true));
        Check.AreEqual(OrbitCode.Stride * 2 + 3, OrbitCode.EncodeKept(2, 3, false));
    }

    [TestMethod]
    public void StripAndRestoreAreInverse()
    {
        var ejector = new EjectorComponent { orbitId = 35, runtimeOrbitId = 35, findingOrbitId = 36, autoOrbit = false };
        OrbitCode.Decode(ref ejector);
        Check.AreEqual(3, ejector.orbitId);
        Check.AreEqual(3, ejector.runtimeOrbitId);
        Check.AreEqual(4, ejector.findingOrbitId);
        OrbitCode.Encode(ref ejector, 1);
        Check.AreEqual(35, ejector.orbitId);
        Check.AreEqual(35, ejector.runtimeOrbitId);
        Check.AreEqual(36, ejector.findingOrbitId);
    }

    [TestMethod]
    public void InvalidatedOrbitFallsBackToSlotZeroUnlessAuto()
    {
        var ejector = new EjectorComponent { orbitId = 0, runtimeOrbitId = 0, findingOrbitId = 0, autoOrbit = false };
        OrbitCode.Encode(ref ejector, 2);
        Check.AreEqual(0, ejector.orbitId);
        ejector.autoOrbit = true;
        OrbitCode.Encode(ref ejector, 2);
        Check.AreEqual(OrbitCode.Stride * 2, ejector.orbitId);
        Check.AreEqual(0, ejector.runtimeOrbitId);
    }

    [TestMethod]
    public void AnUpdateWithoutASphereKeepsTheCodes()
    {
        using var galaxy = new Support.TestGalaxy();
        GameMain.data = new GameData { dysonSpheres = new DysonSphere[4], galaxy = galaxy.Galaxy }; // the sphere of the sun in slot 1 has not arrived
        var ejector = new EjectorComponent
        {
            planetId = 101,
            orbitId = OrbitCode.Encode(1, 5),
            runtimeOrbitId = OrbitCode.Encode(1, 6),
            findingOrbitId = OrbitCode.Encode(1, 7),
        };
        var swarm = (DysonSwarm)null;
        EjectorPatches.DecodeOrbits(ref ejector, ref swarm, out var state);
        Check.AreEqual(0, ejector.orbitId);
        EjectorPatches.EncodeOrbits(ref ejector, state);

        Check.AreEqual(OrbitCode.Encode(1, 5), ejector.orbitId);
        Check.AreEqual(OrbitCode.Encode(1, 6), ejector.runtimeOrbitId);
        Check.AreEqual(OrbitCode.Encode(1, 7), ejector.findingOrbitId);
    }

    [TestMethod]
    public void AnOrdinaryStarsCodeBecomesThePlainOrbit() => CodeWithoutASunBecomesPlain(201, 1);

    [TestMethod]
    public void ASlotBeyondTheSystemsSunsBecomesThePlainOrbit() => CodeWithoutASunBecomesPlain(101, 2);

    private static void CodeWithoutASunBecomesPlain(int planetId, int slot)
    {
        using var galaxy = new Support.TestGalaxy();
        GameMain.data = new GameData { dysonSpheres = new DysonSphere[4], galaxy = galaxy.Galaxy };
        var ejector = new EjectorComponent
        {
            planetId = planetId,
            orbitId = OrbitCode.Encode(slot, 5),
            runtimeOrbitId = OrbitCode.Encode(slot, 6),
            findingOrbitId = OrbitCode.Encode(slot, 7),
        };
        var swarm = (DysonSwarm)null;
        EjectorPatches.DecodeOrbits(ref ejector, ref swarm, out var state);
        EjectorPatches.EncodeOrbits(ref ejector, state);

        Check.AreEqual(5, ejector.orbitId);
        Check.AreEqual(6, ejector.runtimeOrbitId);
        Check.AreEqual(7, ejector.findingOrbitId);
    }
}
