using System;

namespace MultiSun.DarkFog;

// A sun's native hive traits: how dangerous it is and how many hives it holds.
internal readonly struct HiveTraits
{
    public HiveTraits(float safetyFactor, int patternLevel, int initialCount, int maxCount)
    {
        SafetyFactor = safetyFactor;
        PatternLevel = patternLevel;
        InitialCount = initialCount;
        MaxCount = maxCount;
    }

    public float SafetyFactor { get; }
    public int PatternLevel { get; }
    public int InitialCount { get; }
    public int MaxCount { get; }

    public static HiveTraits Of(StarData star) => new(star.safetyFactor, star.hivePatternLevel, star.initialHiveCount, star.maxHiveCount);

    // No hives: what a sun without room or after a failure gets.
    public HiveTraits WithoutHives() => new(SafetyFactor, PatternLevel, 0, 0);

    // The primary member is a copy of the host's physical fields only, so it takes the host's native traits; a companion
    // made by StarGen.CreateStar keeps its own. Counts stay within the eight orbit slots.
    public static HiveTraits For(bool isPrimary, HiveTraits own, HiveTraits hostNative)
    {
        var traits = isPrimary ? hostNative : own;
        var max = Math.Max(0, Math.Min(traits.MaxCount, StarData.kMaxDFHiveOrbit));
        var initial = Math.Max(0, Math.Min(traits.InitialCount, max));
        return new HiveTraits(traits.SafetyFactor, traits.PatternLevel, initial, max);
    }

    public void ApplyTo(StarData star)
    {
        star.safetyFactor = SafetyFactor;
        star.hivePatternLevel = PatternLevel;
        star.initialHiveCount = InitialCount;
        star.maxHiveCount = MaxCount;
    }
}
