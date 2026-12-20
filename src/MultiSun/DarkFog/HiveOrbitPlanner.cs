using System;
using System.Collections.Generic;
using System.Linq;

namespace MultiSun.DarkFog;

// One hive orbit as StarGen.CreateStarPlanets makes it (angles in degrees, radius in AU, period in seconds).
internal readonly struct HiveOrbit
{
    public HiveOrbit(float radius, float inclination, float longitude, float phase, double period)
    {
        Radius = radius;
        Inclination = inclination;
        Longitude = longitude;
        Phase = phase;
        Period = period;
    }

    public float Radius { get; }
    public float Inclination { get; }
    public float Longitude { get; }
    public float Phase { get; }
    public double Period { get; }
}

// What the planner needs of a sun; radii and room in AU.
internal readonly struct HiveSun
{
    public HiveSun(int seed, float orbitScaler, double hiveScale, double roomAu, double sphereMaxAu, double mass)
    {
        Seed = seed;
        OrbitScaler = orbitScaler;
        HiveScale = hiveScale;
        RoomAu = roomAu;
        SphereMaxAu = sphereMaxAu;
        Mass = mass;
    }

    public int Seed { get; }
    public float OrbitScaler { get; }
    public double HiveScale { get; }
    public double RoomAu { get; }
    public double SphereMaxAu { get; }
    public double Mass { get; }
}

// The hive-orbit part of StarGen.CreateStarPlanets for a sun without planets: its table, radii times orbitScaler times
// HiveScale, every orbit between the sun's maximum sphere and its room, drawn from the sun's seed.
internal static class HiveOrbitPlanner
{
    private const double SphereStep = 100.0 / GalaxyData.AU; // the game rounds sphere radii to 100 units
    private const double FourPiSquared = 39.47841760435743;
    private const double GameGravity = 5.415420796208153E-06;
    private const int SeedSalt = 0x48495645; // "HIVE"

    // Largest sphere radius the game allows for a star with this dysonRadius (DysonSphere's own rounding).
    public static double SphereMaxAu(float dysonRadius) => Math.Round(2.0 * dysonRadius / SphereStep) * SphereStep;

    // Radii in AU, ascending, that fit: the game's table when it offers kMaxDFHiveOrbit of them, else evenly spaced.
    public static IReadOnlyList<float> Candidates(HiveSun sun)
    {
        if (!(sun.RoomAu > sun.SphereMaxAu) || !(sun.OrbitScaler > 0))
            return Array.Empty<float>();
        var scale = sun.OrbitScaler * sun.HiveScale;
        var table = StarGen.hiveOrbitRadius
            .Select(radius => (float)(radius * scale))
            .Where(radius => radius > sun.SphereMaxAu && radius < sun.RoomAu)
            .ToList();
        if (table.Count >= StarData.kMaxDFHiveOrbit)
            return table;
        var step = (sun.RoomAu - sun.SphereMaxAu) / (StarData.kMaxDFHiveOrbit + 1);
        return Enumerable.Range(1, StarData.kMaxDFHiveOrbit).Select(i => (float)(sun.SphereMaxAu + step * i)).ToList();
    }

    // kMaxDFHiveOrbit orbits, or null when the sun has no room. The same sun always gives the same orbits.
    public static HiveOrbit[] Plan(HiveSun sun)
    {
        var freeRadii = Candidates(sun).ToList();
        if (freeRadii.Count < StarData.kMaxDFHiveOrbit)
            return null;
        var random = new DotNet35Random(sun.Seed ^ SeedSalt);
        var orbits = new HiveOrbit[StarData.kMaxDFHiveOrbit];
        for (var i = 0; i < StarData.kMaxDFHiveOrbit; i++)
        {
            var inclination = random.NextDouble() * 2.0 - 1.0;
            var longitude = random.NextDouble() * 360.0;
            var phase = random.NextDouble() * 360.0;
            inclination = Math.Sign(inclination) * Math.Pow(Math.Abs(inclination), 0.7) * 90.0;
            var window = Math.Min(5, freeRadii.Count) * 100; // as the game: a pick skewed to the inner free orbits
            var draw = random.Next(window);
            var pick = draw * draw / (window * 100);
            var radius = freeRadii[pick];
            freeRadii.RemoveAt(pick);
            var period = Math.Sqrt(FourPiSquared * radius * (double)radius * radius / (GameGravity * sun.Mass));
            orbits[i] = new HiveOrbit(radius, (float)inclination, (float)longitude, (float)phase, period);
        }
        return orbits;
    }
}
