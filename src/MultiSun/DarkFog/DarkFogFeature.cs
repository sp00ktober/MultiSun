using HarmonyLib;
using MultiSun.Suns;

namespace MultiSun.DarkFog;

// Dark Fog per sun: each sun plans its own hives (HivePlanning), orbits follow the moving sun (OrbitMotion), and the game's
// "the hive's star is the system" reads go through SystemHives (SystemHivePatches).
internal static class DarkFogFeature
{
    internal static void Install(Harmony harmony)
    {
        SunRegistry.Filled += _ => HivePlanning.OnFilled();
        PatchInstaller.Install(harmony, Plugin.Log, typeof(NativeTraits), typeof(OrbitPatches));
        SystemHivePatches.Install(harmony);
    }
}
