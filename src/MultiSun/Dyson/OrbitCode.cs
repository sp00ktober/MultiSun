namespace MultiSun.Dyson;

// An ejector's orbit field as sunSlot * Stride + orbit. Slot 0 is vanilla's value, so ordinary stars and old saves read
// unchanged; the slot is the sun's index in its system's list. A code below 0 has no slot.
internal static class OrbitCode
{
    public const int Stride = 32; // DysonSwarm.kMaxOrbit is 20

    public static int Slot(int code) => code < 0 ? 0 : code / Stride;

    public static int Orbit(int code) => code < 0 ? code : code % Stride;

    public static int Encode(int slot, int orbit) => orbit < 0 ? orbit : slot * Stride + orbit;

    // The code an ejector keeps for an orbit it flies to; orbit 0 keeps the slot only for auto orbit (which picks within the sun).
    public static int EncodeKept(int slot, int orbit, bool keepSlotAtZero) => orbit == 0 && !keepSlotAtZero ? 0 : Encode(slot, orbit);

    // The three orbit fields of an ejector as the game's update left them to us; kept while the update runs without them.
    public readonly struct Fields
    {
        public Fields(int orbit, int runtime, int finding) => (Orbit, Runtime, Finding) = (orbit, runtime, finding);

        public int Orbit { get; }

        public int Runtime { get; }

        public int Finding { get; }

        public static Fields Of(EjectorComponent ejector) => new(ejector.orbitId, ejector.runtimeOrbitId, ejector.findingOrbitId);

        public void WriteTo(ref EjectorComponent ejector) => (ejector.orbitId, ejector.runtimeOrbitId, ejector.findingOrbitId) = (Orbit, Runtime, Finding);
    }

    // The three orbit fields of an ejector as the game's update reads them (plain swarm orbits), and back.
    public static void Decode(ref EjectorComponent ejector)
    {
        ejector.orbitId = Orbit(ejector.orbitId);
        ejector.runtimeOrbitId = Orbit(ejector.runtimeOrbitId);
        ejector.findingOrbitId = Orbit(ejector.findingOrbitId);
    }

    public static void Encode(ref EjectorComponent ejector, int slot)
    {
        ejector.orbitId = EncodeKept(slot, ejector.orbitId, ejector.autoOrbit);
        ejector.runtimeOrbitId = EncodeKept(slot, ejector.runtimeOrbitId, false);
        ejector.findingOrbitId = EncodeKept(slot, ejector.findingOrbitId, false);
    }
}
