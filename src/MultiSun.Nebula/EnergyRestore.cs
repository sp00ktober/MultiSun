using System.Collections.Generic;
using HarmonyLib;
using MultiSun.Suns;
using NebulaWorld;

namespace MultiSun.Nebula;

// A client does not own its spheres' energy request: Nebula records energyReqCurrentTick of the local star's sphere before
// the power step and puts it back after the parallel part (GameLogic_Patch). Ray receivers add to every sun of the
// system (ReceiverPatches), so every sphere of the system is recorded and restored.
[HarmonyPatch(typeof(GameLogic))]
internal static class EnergyRestore
{
    private static readonly long[] Recorded = new long[SunRegistry.MaxSuns];

    [HarmonyPatch("OnFactoryFrameBegin")]
    [HarmonyPostfix]
    private static void Record()
    {
        foreach (var (index, sphere) in ClientSystemSpheres())
            Recorded[index] = sphere?.energyReqCurrentTick ?? 0;
    }

    [HarmonyPatch("FactoryBeforePowerGameTick_Parallel")]
    [HarmonyPostfix]
    private static void Restore()
    {
        foreach (var (index, sphere) in ClientSystemSpheres())
        {
            if (sphere != null)
                sphere.energyReqCurrentTick = Recorded[index];
        }
    }

    // On a client, the spheres of the local system, each with its slot in Recorded.
    private static IEnumerable<(int Index, DysonSphere Sphere)> ClientSystemSpheres()
    {
        if (!Multiplayer.IsActive || !Multiplayer.Session.IsClient || GameMain.localStar == null)
            yield break;
        var spheres = SystemSpheres.StarIndices(GameMain.localStar);
        for (var i = 0; i < spheres.Count && i < Recorded.Length; i++)
            yield return (i, GameMain.data.dysonSpheres[spheres[i]]);
    }
}
