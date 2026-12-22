using System.Collections.Generic;

namespace MultiSun.Stars;

// Which galaxy index each sun gets: a pure function of the generated star count and the systems' member counts.
internal static class SunIndices
{
    public const int Revision = 1; // raise when FirstIndices or the member order changes
    public const int MaxStars = 255; // the game's pose buffers hold astro ids below 25600 (SunIndicesTests)

    // First galaxy index of each system's suns, systems in the given order; fitting = leading systems that stay within
    // MaxStars.
    public static int[] FirstIndices(int generated, IReadOnlyList<int> memberCounts, out int fitting)
    {
        var firstIndices = new int[memberCounts.Count];
        var nextIndex = generated;
        fitting = 0;
        for (var systemIndex = 0; systemIndex < memberCounts.Count; systemIndex++)
        {
            firstIndices[systemIndex] = nextIndex;
            if (nextIndex + memberCounts[systemIndex] > MaxStars)
                return firstIndices;
            nextIndex += memberCounts[systemIndex];
            fitting = systemIndex + 1;
        }
        return firstIndices;
    }
}
