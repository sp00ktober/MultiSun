using HarmonyLib;
using MultiSun.Suns;

namespace MultiSun.Dyson;

// Spheres per sun and the buildings that feed and use them.
internal static class DysonFeature
{
    // A world's suns going away or coming in starts the per-world state clean; Titan Worlds makes no Filled for a world without wide hosts.
    internal static void Subscribe()
    {
        SunRegistry.Filled -= OnFilled;
        SunRegistry.Released -= Forget;
        SunRegistry.Filled += OnFilled;
        SunRegistry.Released += Forget;
    }

    internal static void Unsubscribe()
    {
        SunRegistry.Filled -= OnFilled;
        SunRegistry.Released -= Forget;
    }

    private static void OnFilled(GalaxyData _) => Forget();

    private static void Forget()
    {
        ReceiverSnapshots.Reset();
        BulletPatches.Reset();
    }

    internal static void Install(Harmony harmony)
    {
        Subscribe();
        PatchInstaller.Install(harmony, Plugin.Log, typeof(SpherePatches), typeof(EjectorPatches), typeof(SiloPatches), typeof(ReceiverPatches), typeof(DrawPatches), typeof(ShellSunPatches),
            typeof(EjectorWindowPatches), typeof(SiloWindowPatches), typeof(BulletPatches), typeof(StatisticsPatches));
    }
}
