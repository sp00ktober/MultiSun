using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace MultiSun.NebulaProbe;

// Ejectors, silos, assemblers and inserters of a test world have no power network: with the switch on they run at full power.
[HarmonyPatch]
internal static class PowerSwitch
{
    internal static bool On;

    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.DeclaredMethod(typeof(EjectorComponent), nameof(EjectorComponent.InternalUpdate));
        yield return AccessTools.DeclaredMethod(typeof(SiloComponent), nameof(SiloComponent.InternalUpdate));
        yield return AccessTools.DeclaredMethod(typeof(AssemblerComponent), nameof(AssemblerComponent.InternalUpdate));
        yield return AccessTools.DeclaredMethod(typeof(InserterComponent), nameof(InserterComponent.InternalUpdate));
    }

    [HarmonyPrefix]
    private static void Prefix(ref float power)
    {
        if (On)
        {
            power = 1f;
        }
    }
}
