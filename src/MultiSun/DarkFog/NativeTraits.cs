using System.Runtime.CompilerServices;
using HarmonyLib;

namespace MultiSun.DarkFog;

// The hive traits StarGen gives each star, kept before TitanWorlds zeroes a wide host's counts: the primary member of a
// system is a copy of the host without them.
[HarmonyPatch]
internal static class NativeTraits
{
    private static readonly ConditionalWeakTable<StarData, object> Recorded = new();

    internal static void Record(StarData star)
    {
        if (star != null)
            Recorded.GetValue(star, _ => HiveTraits.Of(star));
    }

    internal static bool TryGet(StarData star, out HiveTraits traits)
    {
        var found = Recorded.TryGetValue(star, out var boxed);
        traits = found ? (HiveTraits)boxed : default;
        return found;
    }

    [HarmonyPatch(typeof(StarGen), nameof(StarGen.CreateStar))]
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void AfterCreateStar(StarData __result) => Record(__result);

    [HarmonyPatch(typeof(StarGen), nameof(StarGen.CreateBirthStar))]
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void AfterCreateBirthStar(StarData __result) => Record(__result);
}
