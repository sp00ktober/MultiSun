using System;
using HarmonyLib;
using TitanWorlds.Api;

namespace MultiSun.Tests.Support;

// Titan Worlds' star limit during an action, as a capacity mod raises it; it has no public way back.
internal static class StarLimit
{
    public static void During(int maxStars, Action action)
    {
        var setter = AccessTools.PropertySetter(typeof(StarCapacity), nameof(StarCapacity.MaxStars));
        var before = StarCapacity.MaxStars;
        setter.Invoke(null, new object[] { maxStars });
        try { action(); }
        finally { setter.Invoke(null, new object[] { before }); }
    }
}
