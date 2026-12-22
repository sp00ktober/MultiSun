using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace MultiSun.Dyson;

// Ejectors: the sun is in the orbit fields (OrbitCode). The game's update reads them as swarm orbits and flies to the
// host's astro slot, so around it they are decoded for the sun's own swarm and slot and encoded again.
[HarmonyPatch]
internal static class EjectorPatches
{
    [ThreadStatic] private static int _sunAstroId; // the sun the running update flies to, 0 for none

    // The astro slot the update measures its target from: the sun's, else the planet's star's.
    internal static int TargetAstroId(int starAstroId) => _sunAstroId != 0 ? _sunAstroId : starAstroId;

    [HarmonyPatch(typeof(EjectorComponent), nameof(EjectorComponent.InternalUpdate))]
    [HarmonyPrefix]
    internal static void DecodeOrbits(ref EjectorComponent __instance, ref DysonSwarm swarm, out OrbitState __state)
    {
        __state = OrbitState.None;
        _sunAstroId = 0;
        var slot = OrbitCode.Slot(__instance.orbitId);
        var system = Spheres.SystemOf(GameMain.galaxy, __instance.planetId);
        if (system == null && slot == 0)
            return;
        var sun = system == null ? null : Spheres.SunAt(system, slot);
        if (sun == null) // no sun can ever have this slot (ordinary star, pasted settings): the plain orbit, the game's own check runs
        {
            OrbitCode.Decode(ref __instance);
            return;
        }
        var sphere = Spheres.Of(sun);
        if (sphere == null) // the sun's sphere has not arrived yet: no orbit for this update, the codes kept
        {
            __state = new OrbitState(-1, OrbitCode.Fields.Of(__instance));
            __instance.orbitId = __instance.runtimeOrbitId = __instance.findingOrbitId = 0;
            return;
        }
        __state = new OrbitState(slot, null);
        _sunAstroId = sun.astroId;
        swarm = sphere.swarm;
        OrbitCode.Decode(ref __instance);
    }

    [HarmonyPatch(typeof(EjectorComponent), nameof(EjectorComponent.InternalUpdate))]
    [HarmonyFinalizer]
    internal static void EncodeOrbits(ref EjectorComponent __instance, OrbitState __state)
    {
        _sunAstroId = 0;
        var state = __state;
        if (state.Kept is { } kept)
            kept.WriteTo(ref __instance);
        else if (state.Slot >= 0)
            OrbitCode.Encode(ref __instance, state.Slot);
    }

    // What the prefix hands the finalizer: the slot decoded (-1: nothing done), or the codes to write back unchanged.
    internal readonly struct OrbitState
    {
        public static readonly OrbitState None = new(-1, null);

        public OrbitState(int slot, OrbitCode.Fields? kept) => (Slot, Kept) = (slot, kept);

        public int Slot { get; }

        public OrbitCode.Fields? Kept { get; }
    }

    // `uPos = astroPoses[starAstro].uPos`, where starAstro = planetId / 100 * 100, reads the sun's slot instead.
    [HarmonyPatch(typeof(EjectorComponent), nameof(EjectorComponent.InternalUpdate))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> AimAtSun(IEnumerable<CodeInstruction> code)
    {
        var instructions = new List<CodeInstruction>(code);
        var planetId = AccessTools.Field(typeof(EjectorComponent), nameof(EjectorComponent.planetId));
        var uPos = AccessTools.Field(typeof(AstroData), nameof(AstroData.uPos));
        var starAstroLocal = -1;
        for (var i = 0; i + 5 < instructions.Count; i++)
        {
            if (instructions[i].LoadsField(planetId) && instructions[i + 1].LoadsConstant(100) && instructions[i + 2].opcode == OpCodes.Div &&
                instructions[i + 3].LoadsConstant(100) && instructions[i + 4].opcode == OpCodes.Mul && instructions[i + 5].IsStloc())
            {
                starAstroLocal = TranspilerHelpers.StoredLocal(instructions[i + 5]);
                break;
            }
        }
        TranspilerHelpers.RequireFound(starAstroLocal >= 0, "EjectorComponent.InternalUpdate planetId / 100 * 100");
        var found = 0;
        for (var i = 1; i + 2 < instructions.Count; i++)
        {
            if (TranspilerHelpers.LoadedLocal(instructions[i]) == starAstroLocal && instructions[i + 1].opcode == OpCodes.Ldelema && instructions[i + 2].LoadsField(uPos))
            {
                instructions.Insert(i + 1, new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EjectorPatches), nameof(TargetAstroId))));
                found++;
                i++;
            }
        }
        TranspilerHelpers.RequireCount(found, 1, "EjectorComponent.InternalUpdate star position reads");
        return instructions;
    }

    // The hover panel of an ejector shows its orbit number, not the code.
    [HarmonyPatch(typeof(EntityBriefInfo), nameof(EntityBriefInfo.SetBriefInfo))]
    [HarmonyPostfix]
    private static void BriefInfo(EntityBriefInfo __instance, PlanetFactory _factory, int _entityId)
    {
        if (_entityId > 0 && _factory.entityPool[_entityId].ejectorId > 0)
            __instance.parameter0 = OrbitCode.Orbit(__instance.parameter0);
    }
}
