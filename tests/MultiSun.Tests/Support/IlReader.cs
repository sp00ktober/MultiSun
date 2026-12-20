using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace MultiSun.Tests.Support;

// A method's IL as Harmony transpiler input; Harmony's own reader needs the Mono runtime.
internal static class IlReader
{
    private static readonly Dictionary<short, OpCode> Codes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(field => (OpCode)field.GetValue(null)).ToDictionary(opCode => opCode.Value);

    internal static List<CodeInstruction> Read(MethodBase method)
    {
        var il = method.GetMethodBody().GetILAsByteArray();
        var module = method.Module;
        var args = method.DeclaringType.IsGenericType ? method.DeclaringType.GetGenericArguments() : null;
        var list = new List<CodeInstruction>();
        for (var position = 0; position < il.Length;)
        {
            var code = il[position] == 0xFE ? Codes[(short)(0xFE00 | il[position + 1])] : Codes[il[position]];
            position += code.Size;
            object operand = null;
            switch (code.OperandType)
            {
                case OperandType.InlineNone: break;
                case OperandType.ShortInlineBrTarget: operand = (int)(sbyte)il[position]; position += 1; break;
                case OperandType.ShortInlineI: operand = (sbyte)il[position]; position += 1; break;
                case OperandType.ShortInlineVar: operand = (int)il[position]; position += 1; break;
                case OperandType.InlineVar: operand = (int)BitConverter.ToUInt16(il, position); position += 2; break;
                case OperandType.InlineI: operand = BitConverter.ToInt32(il, position); position += 4; break;
                case OperandType.InlineI8: operand = BitConverter.ToInt64(il, position); position += 8; break;
                case OperandType.ShortInlineR: operand = BitConverter.ToSingle(il, position); position += 4; break;
                case OperandType.InlineR: operand = BitConverter.ToDouble(il, position); position += 8; break;
                case OperandType.InlineSwitch: var count = BitConverter.ToInt32(il, position); position += 4 + 4 * count; break;
                case OperandType.InlineField:
                case OperandType.InlineMethod:
                case OperandType.InlineTok:
                case OperandType.InlineType:
                    operand = module.ResolveMember(BitConverter.ToInt32(il, position), args, null); position += 4; break;
                default: position += 4; break;
            }
            list.Add(new CodeInstruction(code, operand));
        }
        return list;
    }
}
