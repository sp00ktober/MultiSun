using HarmonyLib;
using MultiSun.Suns;

namespace MultiSun.Dyson;

// Spheres per sun and the buildings that feed and use them.
internal static class DysonFeature
{
    internal static void Install(Harmony harmony)
    {
        SunRegistry.Filled += _ =>
        {
            ReceiverSnapshots.Reset();
            BulletPatches.Reset();
        };
        PatchInstaller.Install(harmony, Plugin.Log, typeof(SpherePatches), typeof(EjectorPatches), typeof(SiloPatches), typeof(ReceiverPatches), typeof(DrawPatches), typeof(ShellSunPatches),
            typeof(EjectorWindowPatches), typeof(SiloWindowPatches), typeof(BulletPatches));
    }
}
