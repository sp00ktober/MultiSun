using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.DarkFog;
using MultiSun.Dyson;
using MultiSun.Nebula;
using MultiSun.Tests.Support;

namespace MultiSun.Tests;

// Runs every transpiler of the plugin over the IL of the game method it patches; a changed game fails here, not at start.
[TestClass]
public class TranspilerTests
{
    private static readonly string[] OwnAssemblies = { "MultiSun", "MultiSun.Nebula" };

    // Transpilers that cannot run outside the game, with the reason. None today.
    private static readonly Dictionary<string, string> NeedsEngine = new();

    [TestMethod]
    public void EveryTranspilerRunsOverTheGamesIl()
    {
        var failures = new List<string>();
        var count = 0;
        var results = new List<(string Name, List<string> Lines)>();
        foreach (var (name, transpiler, target) in Transpilers())
        {
            if (NeedsEngine.ContainsKey(name))
                continue;
            count++;
            try
            {
                Check.IsNotNull(target, "target not found");
                results.Add(($"{target.DeclaringType.FullName}.{target.Name}({string.Join(",", target.GetParameters().Select(parameter => parameter.ParameterType.Name))})", Run(transpiler, target)));
            }
            catch (Exception exception)
            {
                failures.Add($"{name}: {(exception as TargetInvocationException)?.InnerException?.Message ?? exception.Message}");
            }
        }
        // Named by the patched game method, so that renames of the plugin do not show; several transpilers of one method by
        // their output.
        foreach (var group in results.GroupBy(result => result.Name))
        {
            var sorted = group.OrderBy(result => string.Join("\n", result.Lines), StringComparer.Ordinal).ToList();
            for (var i = 0; i < sorted.Count; i++)
                Output(sorted.Count == 1 ? group.Key : $"{group.Key}.{i + 1}", sorted[i].Lines);
        }
        Check.AreEqual(0, failures.Count, string.Join("\n", failures));
        Check.IsTrue(count >= 29, $"only {count} transpilers found");
    }

    [TestMethod]
    public void TheAutosaveRotationIsMirroredAtEveryFileOperation()
    {
        var target = AccessTools.Method(typeof(GameSave), nameof(GameSave.AutoSave));
        var transpiler = AccessTools.Method(typeof(SiloPatches), "MirrorRotation");
        var result = ((IEnumerable<CodeInstruction>)transpiler.Invoke(null, new object[] { IlReader.Read(target) })).ToList();
        var original = IlReader.Read(target).ToList();
        var move = AccessTools.Method(typeof(File), nameof(File.Move), new[] { typeof(string), typeof(string) });
        var delete = AccessTools.Method(typeof(File), nameof(File.Delete), new[] { typeof(string) });
        var mirrors = new[] { nameof(SiloPatches.MirrorMove), nameof(SiloPatches.MirrorDelete) };
        Check.AreEqual(SiloPatches.MovesInAutoSave, result.Count(instruction => instruction.Calls(AccessTools.Method(typeof(SiloPatches), mirrors[0]))));
        Check.AreEqual(SiloPatches.DeletesInAutoSave, result.Count(instruction => instruction.Calls(AccessTools.Method(typeof(SiloPatches), mirrors[1]))));
        // Titan Worlds anchors on the original calls: each stays right after its unchanged local loads.
        foreach (var (call, loads) in new[] { (move, 2), (delete, 1) })
        {
            var before = original.Select((instruction, index) => (instruction, index)).Where(pair => pair.instruction.Calls(call)).ToList();
            var after = result.Select((instruction, index) => (instruction, index)).Where(pair => pair.instruction.Calls(call)).ToList();
            Check.AreEqual(before.Count, after.Count);
            for (var n = 0; n < before.Count; n++)
                for (var k = 1; k <= loads; k++)
                {
                    var was = original[before[n].index - k];
                    var now = result[after[n].index - k];
                    Check.AreEqual(was.opcode, now.opcode);
                    Check.AreEqual(was.operand, now.operand);
                }
        }
    }

    [TestMethod]
    public void EveryHiveSiteRunsOverTheGamesIl()
    {
        var failures = new List<string>();
        foreach (var site in SystemHivePatches.Methods.Concat(NebulaSites.Methods))
        {
            var name = $"site.{site.Type.FullName}.{site.Method}({string.Join(",", (site.ArgumentTypes ?? Type.EmptyTypes).Select(type => type.Name))})";
            try
            {
                var method = site.Resolve();
                Check.IsNotNull(method, "target not found");
                Output(name, Format(HiveReadRewriter.Apply(IlReader.Read(method), method, site.Reads).ToList()));
            }
            catch (Exception exception)
            {
                failures.Add($"{name}: {exception.Message}");
            }
        }
        Check.AreEqual(0, failures.Count, string.Join("\n", failures));
    }

    internal static IEnumerable<(string Name, MethodInfo Transpiler, MethodBase Target)> Transpilers()
    {
        var types = OwnAssemblies.SelectMany(name => Assembly.Load(name).GetTypes()).OrderBy(type => type.FullName, StringComparer.Ordinal);
        foreach (var type in types)
        {
            var methods = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(method => method.GetCustomAttributes<HarmonyTranspiler>().Any());
            foreach (var transpiler in methods.OrderBy(method => method.Name, StringComparer.Ordinal))
            {
                var attributes = HarmonyMethodExtensions.GetFromType(type).Concat(HarmonyMethodExtensions.GetFromMethod(transpiler)).ToList();
                var merged = HarmonyMethod.Merge(attributes);
                var name = $"{type.FullName.Replace('+', '.')}.{transpiler.Name}";
                if (merged.methodName != null || merged.methodType != null)
                {
                    yield return (name, transpiler, Original(merged));
                    continue;
                }
                foreach (var target in Targets(type))
                    yield return ($"{name}.{target.DeclaringType.Name}.{target.Name}", transpiler, target);
            }
        }
    }

    private static MethodBase Original(HarmonyMethod attribute) => attribute.methodType switch
    {
        MethodType.Getter => AccessTools.PropertyGetter(attribute.declaringType, attribute.methodName),
        MethodType.Setter => AccessTools.PropertySetter(attribute.declaringType, attribute.methodName),
        MethodType.Constructor => AccessTools.Constructor(attribute.declaringType, attribute.argumentTypes),
        _ => AccessTools.Method(attribute.declaringType, attribute.methodName, attribute.argumentTypes)
    };

    private static IEnumerable<MethodBase> Targets(Type type)
    {
        const BindingFlags all = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var many = type.GetMethod("TargetMethods", all);
        if (many != null)
            return (IEnumerable<MethodBase>)many.Invoke(null, null);
        return new[] { (MethodBase)type.GetMethod("TargetMethod", all).Invoke(null, null) };
    }

    private static List<string> Run(MethodInfo transpiler, MethodBase target)
    {
        var arguments = transpiler.GetParameters().Select<ParameterInfo, object>(parameter =>
        {
            if (parameter.ParameterType == typeof(IEnumerable<CodeInstruction>))
                return IlReader.Read(target);
            if (parameter.ParameterType == typeof(MethodBase))
                return target;
            if (parameter.ParameterType == typeof(ILGenerator))
                return new DynamicMethod("t", typeof(void), Type.EmptyTypes).GetILGenerator();
            throw new NotSupportedException($"parameter {parameter.Name}: {parameter.ParameterType.Name}");
        }).ToArray();
        var result = (IEnumerable<CodeInstruction>)transpiler.Invoke(null, arguments);
        return Format(result.ToList());
    }

    private static List<string> Format(List<CodeInstruction> instructions) =>
        instructions.Select(instruction => $"{instruction.opcode} {Operand(instruction)}".TrimEnd()).ToList();

    private static string Operand(CodeInstruction instruction)
    {
        var operand = instruction.operand;
        switch (instruction.opcode.OperandType)
        {
            case OperandType.InlineBrTarget:
            case OperandType.ShortInlineBrTarget:
            case OperandType.InlineSwitch:
                return "branch";
        }
        return operand switch
        {
            null => "",
            MethodBase method => OwnOrName(method, method.GetParameters().Select(parameter => parameter.ParameterType)),
            FieldInfo field => OwnOrName(field, new[] { field.FieldType }),
            Type type => IsOwn(type) ? "own" : type.FullName,
            string text => "\"" + text + "\"",
            double number => number.ToString("R", CultureInfo.InvariantCulture),
            float number => number.ToString("R", CultureInfo.InvariantCulture),
            LocalBuilder local => "local " + TypeName(local.LocalType),
            _ => Convert.ToString(operand, CultureInfo.InvariantCulture)
        };
    }

    // A member of the plugin is shown by its parameter types only, so that renames stay out of the snapshot.
    private static string OwnOrName(MemberInfo member, IEnumerable<Type> parameters) =>
        IsOwn(member.DeclaringType)
            ? $"own({string.Join(",", parameters.Select(TypeName))})"
            : $"{member.DeclaringType.FullName}::{member.Name}({string.Join(",", parameters.Select(TypeName))})";

    private static bool IsOwn(Type type) =>
        type != null && (OwnAssemblies.Contains(type.Assembly.GetName().Name) || type.HasElementType && IsOwn(type.GetElementType())
            || type.IsGenericType && type.GetGenericArguments().Any(IsOwn));

    private static string TypeName(Type type) => IsOwn(type) ? "own" : type.FullName ?? type.Name;

    // MULTISUN_IL_DIR names a folder to write the IL of every site to, for comparing two builds; without it nothing is written.
    private static void Output(string name, List<string> lines)
    {
        var folder = Environment.GetEnvironmentVariable("MULTISUN_IL_DIR");
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
            File.WriteAllLines(Path.Combine(folder, name + ".txt"), lines);
        }
    }
}
