namespace MultiSun.Edits;

// The game shaders of the opaque lit edit sets, grouped by how the sets edit them.
internal static class OpaqueShaders
{
    // The lit PBR shaders that need nothing beyond the standard edit.
    public static readonly string[] Standard =
    {
        "VF Shaders/Batching/Cargo Instancing",
        "VF Shaders/Batching/Path Model Instancing",
        "VF Shaders/Batching/Trash Instancing",
        "VF Shaders/Forward/Construction Drone",
        "VF Shaders/Forward/DF Truck Instancing",
        "VF Shaders/Forward/Fusion Reactor",
        "VF Shaders/Forward/Inserter Body",
        "VF Shaders/Forward/Inserter Body AlphaClip",
        "VF Shaders/Forward/Logistic Courier Instancing",
        "VF Shaders/Forward/Logistic Drone Instancing",
        "VF Shaders/Forward/Logistic Ship Instancing",
        "VF Shaders/Forward/PBR EM Ejector",
        "VF Shaders/Forward/PBR Energy Exchanger",
        "VF Shaders/Forward/PBR FieldGenerator",
        "VF Shaders/Forward/PBR Ray Receiver",
        "VF Shaders/Forward/PBR SolarPanel",
        "VF Shaders/Forward/PBR Standard",
        "VF Shaders/Forward/PBR Standard Accumulator",
        "VF Shaders/Forward/PBR Standard Battle Base",
        "VF Shaders/Forward/PBR Standard Biomo",
        "VF Shaders/Forward/PBR Standard Biomo Deco",
        "VF Shaders/Forward/PBR Standard Biomo Lotus",
        "VF Shaders/Forward/PBR Standard Black Vertex Rotate",
        "VF Shaders/Forward/PBR Standard DFBase Pit",
        "VF Shaders/Forward/PBR Standard DFGround",
        "VF Shaders/Forward/PBR Standard DFGround Formation",
        "VF Shaders/Forward/PBR Standard DFGround Tower1",
        "VF Shaders/Forward/PBR Standard DFGuardian",
        "VF Shaders/Forward/PBR Standard DFGuardian Formation",
        "VF Shaders/Forward/PBR Standard DFRaider",
        "VF Shaders/Forward/PBR Standard DFRaider Formation",
        "VF Shaders/Forward/PBR Standard DFRail",
        "VF Shaders/Forward/PBR Standard Dispenser",
        "VF Shaders/Forward/PBR Standard Emission Color By State",
        "VF Shaders/Forward/PBR Standard Fighter Ground",
        "VF Shaders/Forward/PBR Standard Fleet",
        "VF Shaders/Forward/PBR Standard Geothermal",
        "VF Shaders/Forward/PBR Standard Glass Mining Drill Mk2",
        "VF Shaders/Forward/PBR Standard Lava Biomo",
        "VF Shaders/Forward/PBR Standard Mining Drill Mk2",
        "VF Shaders/Forward/PBR Standard Monitor",
        "VF Shaders/Forward/PBR Standard Orbit Collector",
        "VF Shaders/Forward/PBR Standard Override AnimLength",
        "VF Shaders/Forward/PBR Standard Piler",
        "VF Shaders/Forward/PBR Standard Power Motor",
        "VF Shaders/Forward/PBR Standard Ruins",
        "VF Shaders/Forward/PBR Standard Storage",
        "VF Shaders/Forward/PBR Standard Strange Cube",
        "VF Shaders/Forward/PBR Standard Substation",
        "VF Shaders/Forward/PBR Standard UV Rotate",
        "VF Shaders/Forward/PBR Standard VLSilo",
        "VF Shaders/Forward/PBR Standard Vein Crystal",
        "VF Shaders/Forward/PBR Standard Vein Metal",
        "VF Shaders/Forward/PBR Standard Vein Stone",
        "VF Shaders/Forward/PBR Standard Vertex Rotate Mining Drill",
        "VF Shaders/Forward/PBR Standard Vertex Toggle",
        "VF Shaders/Forward/PBR Standard Vertex Toggle Lab",
        "VF Shaders/Forward/PBR Standard Vertex Toggle Spraycoater",
        "VF Shaders/Forward/PBR Turret",
        "VF Shaders/Forward/PBR Turret Cannon",
        "VF Shaders/Forward/PBR Turret Ground Plasma",
        "VF Shaders/Forward/PBR Turret Plasma",
        "VF Shaders/Forward/PBR Turret Signal",
        "VF Shaders/Forward/Paper Airplane",
        "VF Shaders/Forward/Peace Statue",
        "VF Shaders/Forward/Rocket Instancing",
        "VF Shaders/Forward/Standard Biomo Particle",
    };

    // Piler Effect, Grass Unlit (2) and Tree leaves: they sample no reflection probe.
    public static readonly string[] WithoutReflection =
    {
        "VF Shaders/Forward/PBR Standard Piler Effect",
        "VF Shaders/Forward/Grass Unlit",
        "VF Shaders/Forward/Grass Unlit Emission",
        "VF Shaders/Forward/Tree leaves",
    };

    // The mecha's shaders: Icarus, Voxel Solid, Capsule.
    public static readonly string[] Mecha =
    {
        "VF Shaders/Forward/PBR Standard Capsule",
        "VF Shaders/Forward/PBR Standard Icarus",
        "VF Shaders/Forward/PBR Voxel Solid",
    };

    // Belt and Biomo Ice.
    public static readonly string[] BeltAndIce =
    {
        "VF Shaders/Batching/Belt Instancing",
        "VF Shaders/Forward/PBR Standard Biomo Ice",
    };

    // The three Lambert Biomo shaders.
    public static readonly string[] LambertBiomo =
    {
        "VF Shaders/Forward/Lambert Biomo",
        "VF Shaders/Forward/Lambert Biomo Heightmap",
        "VF Shaders/Forward/Lambert Biomo Particle",
    };
}
