using System;
using MultiSun.Suns;

namespace MultiSun;

// Set by test plugins with friend access; untouched in a normal game.
internal static class TestOverrides
{
    // Replaces SunViews.Get, e.g. with made-up suns.
    internal static Func<StarData, VectorLF3, SunView[], int> SunViews;

    // Whether White Mode counts as on; null: the game's.
    internal static Func<bool> WhiteMode;

    // The per-frame lighting does not run.
    internal static bool LightingOff;

    // Later hosts' suns first: the guard's mismatch check.
    internal static bool ReverseSystemOrder;

    // The pseudo-sun does not move the host's position out of range.
    internal static bool PseudoSunOff;
}
