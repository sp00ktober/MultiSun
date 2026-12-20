using System;
using MultiSun.Suns;

namespace MultiSun.Dyson;

// The ray receiver over several suns (a capped split). Per sun k the receiver is evaluated by the game's formula as
// if that sun were the only one (strength s_k); the receiver takes at most its rating (total strength 1), split over the
// spheres by strength x output.
internal static class ReceiverMix
{
    [ThreadStatic] private static double[] _shares;
    [ThreadStatic] private static bool[] _unsaturated;

    // The fraction of each sun's own evaluation the receiver takes, into fraction[]; returns the total strength. Suns
    // whose sphere has no output this tick take nothing (all suns count when none has output, as any split then gives 0).
    // Each sun's share is at most its own strength; past the rating the shares follow strength x output (water-filling).
    public static float Split(int count, float[] strengths, long[] outputs, float[] fractions)
    {
        var anyOutput = false;
        for (var i = 0; i < count; i++)
            anyOutput |= outputs[i] > 0;
        var shares = _shares ??= new double[SunRegistry.MaxSuns];
        var unsaturated = _unsaturated ??= new bool[SunRegistry.MaxSuns];
        double wanted = 0;
        for (var i = 0; i < count; i++)
        {
            unsaturated[i] = !anyOutput || outputs[i] > 0;
            shares[i] = unsaturated[i] ? strengths[i] : 0;
            wanted += shares[i];
        }
        if (wanted > 1)
            Saturate(count, strengths, outputs, anyOutput, shares, unsaturated);
        double total = 0;
        for (var i = 0; i < count; i++)
        {
            fractions[i] = strengths[i] > 0 ? (float)(shares[i] / strengths[i]) : 0f;
            total += shares[i];
        }
        return (float)total;
    }

    // Past the rating: suns whose pull covers their own strength take it; the rest share what remains by strength x output.
    private static void Saturate(int count, float[] strengths, long[] outputs, bool anyOutput, double[] shares, bool[] unsaturated)
    {
        var remaining = 1.0;
        while (true)
        {
            double totalPull = 0;
            for (var i = 0; i < count; i++)
                if (unsaturated[i])
                    totalPull += strengths[i] * Weight(anyOutput, outputs[i]);
            if (totalPull <= 0)
                break;
            var anySaturated = false;
            for (var i = 0; i < count; i++)
            {
                if (unsaturated[i] && remaining * Weight(anyOutput, outputs[i]) >= totalPull)
                {
                    shares[i] = strengths[i]; // saturated: its own strength
                    remaining -= strengths[i];
                    unsaturated[i] = false;
                    anySaturated = true;
                }
            }
            if (anySaturated)
                continue;
            for (var i = 0; i < count; i++)
                if (unsaturated[i])
                    shares[i] = remaining * strengths[i] * Weight(anyOutput, outputs[i]) / totalPull;
            break;
        }
    }

    private static double Weight(bool anyOutput, long output) => anyOutput ? output : 1.0;

    public static long Scale(float fraction, long value) => fraction == 1f ? value : (long)Math.Round(fraction * (double)value);

    // As PowerGeneratorComponent.EnergyCap_Gamma_Req computes it, in the same float order.
    public static float WarmupSpeed(float totalStrength) => (totalStrength - 0.75f) * 4f * 1.3888889E-05f;

    // The share of a planet's receiver capacity its spheres deliver: sum(capacity_k * response_k) / sum(capacity_k), the
    // single response the game applies to every receiver of the planet. fallback when no sun gave capacity.
    public static float Response(int count, long[] capacities, float[] responses, float fallback)
    {
        double total = 0, delivered = 0;
        for (var i = 0; i < count; i++)
        {
            total += capacities[i];
            delivered += capacities[i] * (double)responses[i];
        }
        return total > 0 ? (float)(delivered / total) : fallback;
    }
}
