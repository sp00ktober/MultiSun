using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace MultiSun;

// Helpers of the transpilers. Each rewrite checks how many sites it found, so a changed game fails at patch time.
internal static class TranspilerHelpers
{
    // Replaces each load of field (instance on the stack) by a static call taking that instance.
    internal static IEnumerable<CodeInstruction> ReplaceFieldLoads(IEnumerable<CodeInstruction> code, FieldInfo field, MethodInfo replacement, int expected, string where = null)
    {
        var found = 0;
        foreach (var instruction in code)
        {
            if (instruction.LoadsField(field))
            {
                found++;
                instruction.opcode = OpCodes.Call;
                instruction.operand = replacement;
            }
            yield return instruction;
        }
        RequireCount(found, expected, $"{(where == null ? "" : where + " ")}{field.DeclaringType.Name}.{field.Name} loads");
    }

    // Replaces each call of a method by a static one that takes the same arguments, the instance first.
    internal static IEnumerable<CodeInstruction> ReplaceCalls(IEnumerable<CodeInstruction> code, MethodInfo method, MethodInfo replacement, int expected, string where)
    {
        var found = 0;
        foreach (var instruction in code)
        {
            if (instruction.Calls(method))
            {
                found++;
                instruction.opcode = OpCodes.Call;
                instruction.operand = replacement;
            }
            yield return instruction;
        }
        RequireCount(found, expected, $"{where} {method.DeclaringType.Name}.{method.Name} calls");
    }

    internal static void RequireFound(bool found, string what)
    {
        if (!found)
            throw new InvalidOperationException($"{what} not found");
    }

    internal static void RequireCount(int found, int expected, string what)
    {
        if (found != expected)
            throw new InvalidOperationException($"{what}: found {found}, expected {expected}");
    }

    // The local a ldloc names, or -1.
    internal static int LoadedLocal(CodeInstruction instruction) => LocalIndex(instruction, store: false);

    // The local a stloc names, or -1.
    internal static int StoredLocal(CodeInstruction instruction) => LocalIndex(instruction, store: true);

    private static int LocalIndex(CodeInstruction instruction, bool store)
    {
        var opcode = instruction.opcode;
        if (store)
        {
            if (opcode == OpCodes.Stloc_0) return 0;
            if (opcode == OpCodes.Stloc_1) return 1;
            if (opcode == OpCodes.Stloc_2) return 2;
            if (opcode == OpCodes.Stloc_3) return 3;
            if (opcode != OpCodes.Stloc && opcode != OpCodes.Stloc_S) return -1;
        }
        else
        {
            if (opcode == OpCodes.Ldloc_0) return 0;
            if (opcode == OpCodes.Ldloc_1) return 1;
            if (opcode == OpCodes.Ldloc_2) return 2;
            if (opcode == OpCodes.Ldloc_3) return 3;
            if (opcode != OpCodes.Ldloc && opcode != OpCodes.Ldloc_S) return -1;
        }
        return instruction.operand switch
        {
            LocalVariableInfo variable => variable.LocalIndex,
            byte index => index,
            sbyte index => index,
            short index => index,
            ushort index => index,
            int index => index,
            _ => -1
        };
    }

    // A copy of the instruction without its labels, to load the same value again.
    internal static CodeInstruction WithoutLabels(CodeInstruction instruction) => new(instruction.opcode, instruction.operand);
}
