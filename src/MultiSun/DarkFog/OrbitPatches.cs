using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace MultiSun.DarkFog;

// Moving orbit centre: the game's hive poses and the velocity of things carried along by a hive orbit assume a fixed star.
[HarmonyPatch]
internal static class OrbitPatches
{
    private static readonly MethodInfo PredictPose = AccessTools.Method(typeof(AstroOrbitData), nameof(AstroOrbitData.PredictPose));
    private static readonly MethodInfo GetVelocityAtPoint = AccessTools.Method(typeof(AstroOrbitData), nameof(AstroOrbitData.GetVelocityAtPoint));

    // Hive poses at creation (and load) and every tick.
    [HarmonyPatch(typeof(EnemyDFHiveSystem), nameof(EnemyDFHiveSystem.SetForNewCreate))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> PoseOnCreate(IEnumerable<CodeInstruction> code) => TranspilerHelpers.ReplaceCalls(code, PredictPose, AccessTools.Method(typeof(OrbitMotion), nameof(OrbitMotion.PredictPose)), 1, "EnemyDFHiveSystem.SetForNewCreate");

    [HarmonyPatch(typeof(EnemyDFHiveSystem), nameof(EnemyDFHiveSystem.GameTickLogic))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> PoseOnTick(IEnumerable<CodeInstruction> code) => TranspilerHelpers.ReplaceCalls(code, PredictPose, AccessTools.Method(typeof(OrbitMotion), nameof(OrbitMotion.PredictPose)), 1, "EnemyDFHiveSystem.GameTickLogic");

    // Relays, carriers and tinders move in universe coordinates; units are stored relative to the star and need nothing.
    [HarmonyPatch(typeof(DFRelayComponent), nameof(DFRelayComponent.RelaySailLogic))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> RelayVelocity(IEnumerable<CodeInstruction> code) => TranspilerHelpers.ReplaceCalls(code, GetVelocityAtPoint, AccessTools.Method(typeof(OrbitMotion), nameof(OrbitMotion.VelocityAt)), 1, "DFRelayComponent.RelaySailLogic");

    [HarmonyPatch(typeof(DFRelayComponent), nameof(DFRelayComponent.CarrierSailLogic))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> CarrierVelocity(IEnumerable<CodeInstruction> code) => TranspilerHelpers.ReplaceCalls(code, GetVelocityAtPoint, AccessTools.Method(typeof(OrbitMotion), nameof(OrbitMotion.VelocityAt)), 1, "DFRelayComponent.CarrierSailLogic");

    [HarmonyPatch(typeof(DFTinderComponent), nameof(DFTinderComponent.TinderSailLogic))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> TinderVelocity(IEnumerable<CodeInstruction> code) => TranspilerHelpers.ReplaceCalls(code, GetVelocityAtPoint, AccessTools.Method(typeof(OrbitMotion), nameof(OrbitMotion.VelocityAt)), 1, "DFTinderComponent.TinderSailLogic");
}
