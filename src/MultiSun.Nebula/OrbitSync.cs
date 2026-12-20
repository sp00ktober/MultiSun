using HarmonyLib;
using MultiSun.Dyson;
using NebulaAPI;

namespace MultiSun.Nebula;

// An ejector's orbit packet carries the orbit code, which holds the sun (OrbitCode). Nebula sends the picked orbit button
// (1 to 20) after the window set the code, so before its postfix runs the argument becomes the ejector's code. The packet
// and its processor are Nebula's: the code passes through them unchanged.
[HarmonyPatch(typeof(UIEjectorWindow), "OnSetOrbit")]
internal static class OrbitSync
{
    [HarmonyPostfix]
    [HarmonyPriority(Priority.First)]
    private static void SendOrbitCode(UIEjectorWindow __instance, ref int orbitId)
    {
        if (!NebulaModAPI.IsMultiplayerActive || __instance.ejectorId == 0 || Spheres.SystemOf(__instance.factory) == null)
            return;
        ref var ejector = ref __instance.factorySystem.ejectorPool[__instance.ejectorId];
        if (ejector.id == __instance.ejectorId)
            orbitId = ejector.orbitId;
    }
}
