using HarmonyLib;
using MultiSun.Suns;

namespace MultiSun.DarkFog;

// Dark Fog per sun: each sun plans its own hives (HivePlanning), orbits follow the moving sun (OrbitMotion), and the game's
// "the hive's star is the system" reads go through SystemHives (SystemHivePatches).
internal static class DarkFogFeature
{
    internal static void Subscribe()
    {
        SunRegistry.Filled -= OnFilled;
        SunRegistry.Released -= OrbitMotion.Reset;
        SunRegistry.Filled += OnFilled;
        SunRegistry.Released += OrbitMotion.Reset; // a world without wide hosts gets no Filled
    }

    internal static void Unsubscribe()
    {
        SunRegistry.Filled -= OnFilled;
        SunRegistry.Released -= OrbitMotion.Reset;
    }

    private static void OnFilled(GalaxyData _) => HivePlanning.OnFilled();

    internal static void Install(Harmony harmony)
    {
        Subscribe();
        PatchInstaller.Install(harmony, Plugin.Log, typeof(NativeTraits), typeof(OrbitPatches), typeof(SeedPatches));
        SystemHivePatches.Install(harmony);
    }
}
