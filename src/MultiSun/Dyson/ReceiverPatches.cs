using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Threading;
using HarmonyLib;
using MultiSun.Suns;

namespace MultiSun.Dyson;

// Ray receivers draw from every sphere of the system. The game asks one sphere and one sun direction per planet
// (PowerSystem.RequestDysonSpherePower and GameLogic's parallel copy); the request step becomes the sum over the suns and
// the response step applies the mix of the spheres' responses.
[HarmonyPatch]
internal static class ReceiverPatches
{
    [ThreadStatic] private static PlanetFactory _factory;  // the planet whose PowerSystem.GameTick runs on this thread
    [ThreadStatic] private static float[] _strengths, _fractions, _responses;
    [ThreadStatic] private static long[] _capacities, _requests;

    // Replaces PowerGeneratorComponent.EnergyCap_Gamma_Req (same arguments plus the planet). The sphere of the primary sun
    // gets the returned request, as the caller adds it to PlanetFactory.dysonSphere; the others are added here.
    internal static long RequestFromAllSuns(ref PowerGeneratorComponent generator, float sunX, float sunY, float sunZ, float sphereSize, float eta, PlanetFactory factory)
    {
        var snapshot = ReceiverSnapshots.GetOrBuild(factory);
        if (snapshot == null)
            return generator.EnergyCap_Gamma_Req(sunX, sunY, sunZ, sphereSize, eta);
        var count = snapshot.Count;
        var strengths = _strengths ??= new float[SunRegistry.MaxSuns];
        var fractions = _fractions ??= new float[SunRegistry.MaxSuns];
        var capacities = _capacities ??= new long[SunRegistry.MaxSuns];
        var requests = _requests ??= new long[SunRegistry.MaxSuns];
        for (var i = 0; i < count; i++)
        {
            var alone = generator; // a copy: the game's formula, as if sun k were the only one
            var direction = snapshot.Directions[i];
            requests[i] = alone.EnergyCap_Gamma_Req(direction.x, direction.y, direction.z, snapshot.SphereSizes[i], eta);
            strengths[i] = alone.currentStrength;
            capacities[i] = alone.capacityCurrentTick;
        }
        var totalStrength = ReceiverMix.Split(count, strengths, snapshot.Outputs, fractions);
        long totalCapacity = 0, primaryRequest = 0;
        for (var i = 0; i < count; i++)
        {
            var share = ReceiverMix.Scale(fractions[i], capacities[i]);
            var request = ReceiverMix.Scale(fractions[i], requests[i]);
            totalCapacity += share;
            Interlocked.Add(ref snapshot.Capacities[i], share);
            if (snapshot.Slots[i] == 0)
                primaryRequest = request;
            else if (snapshot.Spheres[i] != null && request != 0)
                Interlocked.Add(ref snapshot.Spheres[i].energyReqCurrentTick, request);
        }
        generator.currentStrength = totalStrength;
        generator.capacityCurrentTick = totalCapacity;
        generator.warmupSpeed = ReceiverMix.WarmupSpeed(totalStrength);
        return primaryRequest;
    }

    // The response of the planet's receivers: the game's own for the sphere it names, the capacity-weighted mix for a host.
    internal static float Response(DysonSphere sphere) => Mix(sphere, _factory == null ? null : ReceiverSnapshots.Latest(_factory));

    // The same for a reader outside the tick (the dashboard), from the planet's newest frame.
    internal static float ResponseOf(DysonSphere sphere, PlanetFactory factory) => Mix(sphere, factory == null ? null : ReceiverSnapshots.Last(factory));

    private static float Mix(DysonSphere sphere, ReceiverSnapshot snapshot)
    {
        if (snapshot == null)
            return sphere?.energyRespCoef ?? 0f;
        var response = _responses ??= new float[SunRegistry.MaxSuns];
        for (var i = 0; i < snapshot.Count; i++)
            response[i] = snapshot.Spheres[i]?.energyRespCoef ?? 0f;
        return ReceiverMix.Response(snapshot.Count, snapshot.Capacities, response, sphere?.energyRespCoef ?? 0f);
    }

    [HarmonyPatch(typeof(PowerSystem), nameof(PowerSystem.GameTick))]
    [HarmonyPrefix]
    private static void RememberFactory(PowerSystem __instance) => _factory = __instance.factory;

    [HarmonyPatch(typeof(PowerSystem), nameof(PowerSystem.GameTick))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> ResponseStep(IEnumerable<CodeInstruction> code)
    {
        var getter = AccessTools.PropertyGetter(typeof(DysonSphere), nameof(DysonSphere.energyRespCoef));
        return TranspilerHelpers.ReplaceCalls(code, getter, AccessTools.Method(typeof(ReceiverPatches), nameof(Response)), 1, "PowerSystem.GameTick");
    }

    [HarmonyPatch(typeof(PowerSystem), nameof(PowerSystem.RequestDysonSpherePower))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> RequestStep(IEnumerable<CodeInstruction> code) => ReplaceRequestCall(code);

    [HarmonyPatch(typeof(GameLogic), "_power_gen_gamma_parallel")]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> ParallelRequestStep(IEnumerable<CodeInstruction> code) => ReplaceRequestCall(code);

    // Turns `generator.EnergyCap_Gamma_Req(...)` into `RequestFromAllSuns(ref generator, ..., factory)`: the receiver is the
    // value loaded
    // for the method's own `factory.dysonSphere` read, which the planet's request already makes.
    private static IEnumerable<CodeInstruction> ReplaceRequestCall(IEnumerable<CodeInstruction> code)
    {
        var request = AccessTools.Method(typeof(PowerGeneratorComponent), nameof(PowerGeneratorComponent.EnergyCap_Gamma_Req));
        var instructions = new List<CodeInstruction>(code);
        var factoryLoad = FindFactoryLoad(instructions);
        var found = 0;
        for (var i = 0; i < instructions.Count; i++)
        {
            if (!instructions[i].Calls(request))
                continue;
            instructions.InsertRange(i, factoryLoad.ConvertAll(TranspilerHelpers.WithoutLabels));
            i += factoryLoad.Count;
            instructions[i].opcode = OpCodes.Call;
            instructions[i].operand = AccessTools.Method(typeof(ReceiverPatches), nameof(RequestFromAllSuns));
            found++;
        }
        TranspilerHelpers.RequireCount(found, 1, "EnergyCap_Gamma_Req calls");
        return instructions;
    }

    // The instructions that load the factory for the method's own `factory.dysonSphere` read: a local, or a field of this.
    private static List<CodeInstruction> FindFactoryLoad(List<CodeInstruction> instructions)
    {
        var sphereGetter = AccessTools.PropertyGetter(typeof(PlanetFactory), nameof(PlanetFactory.dysonSphere));
        var factoryLoad = new List<CodeInstruction>();
        for (var i = 1; i < instructions.Count && factoryLoad.Count == 0; i++)
        {
            if (!instructions[i].Calls(sphereGetter))
                continue;
            if (instructions[i - 1].IsLdloc())
                factoryLoad.Add(TranspilerHelpers.WithoutLabels(instructions[i - 1]));
            else if (instructions[i - 1].opcode == OpCodes.Ldfld && i > 1 && instructions[i - 2].opcode == OpCodes.Ldarg_0)
            {
                factoryLoad.Add(TranspilerHelpers.WithoutLabels(instructions[i - 2]));
                factoryLoad.Add(TranspilerHelpers.WithoutLabels(instructions[i - 1]));
            }
        }
        TranspilerHelpers.RequireFound(factoryLoad.Count > 0, "the `factory.dysonSphere` read to take the planet from");
        return factoryLoad;
    }
}
