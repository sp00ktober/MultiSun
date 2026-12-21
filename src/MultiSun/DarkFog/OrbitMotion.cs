using System.Collections.Generic;
using MultiSun.Suns;

namespace MultiSun.DarkFog;

// Hive orbits around a moving sun: the game assumes a fixed centre, so the pose and velocity helpers add the sun's step.
internal static class OrbitMotion
{
    private static readonly Dictionary<AstroOrbitData, StarData> Owners = new();

    internal static void Reset() => Owners.Clear();

    internal static int Count => Owners.Count;

    internal static void Register(StarData sun)
    {
        foreach (var orbit in sun.hiveAstroOrbits)
            Owners[orbit] = sun;
    }

    // The sun's astro slot (Stars writes uPos for the tick and uPosNext for tick + 1).
    private static bool TryGetSunAstro(AstroOrbitData orbit, out AstroData sunAstro)
    {
        sunAstro = default;
        if (!Owners.TryGetValue(orbit, out var sun) || SunRegistry.Galaxy == null || !SunRegistry.IsSun(sun))
            return false;
        sunAstro = SunRegistry.Galaxy.astrosData[sun.astroId];
        return true;
    }

    // AstroOrbitData.PredictPose, with uPosNext measured from the sun's next position.
    internal static void PredictPose(AstroOrbitData orbit, long time, VectorLF3 center, ref AstroData data)
    {
        orbit.PredictPose(time, center, ref data);
        if (TryGetSunAstro(orbit, out var sunAstro))
            data.uPosNext += sunAstro.uPosNext - center;
    }

    // AstroOrbitData.GetVelocityAtPoint for a point in universe coordinates: the sun carries the orbit along.
    internal static VectorLF3 VelocityAt(AstroOrbitData orbit, VectorLF3 center, VectorLF3 position)
    {
        var velocity = orbit.GetVelocityAtPoint(center, position);
        return TryGetSunAstro(orbit, out var sunAstro) ? velocity + (sunAstro.uPosNext - sunAstro.uPos) : velocity;
    }
}
