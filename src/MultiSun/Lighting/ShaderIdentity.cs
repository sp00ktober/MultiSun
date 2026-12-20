using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace MultiSun.Lighting;

// What "the same shader" means for the version guard: a hash of the shader's interface as the game reads it, i.e. its
// name, render queue and LOD, every property (name, type, flags, default), each pass's light mode and the keywords it
// declares. A game update that renames or retypes an input or reshapes the passes changes it, and our rebuild then
// stays out. A change inside a program that leaves all of this alone does not show (Unity gives no access to the
// compiled code); that only loses the update's visual change, it cannot break the inputs we write.
internal static class ShaderIdentity
{
    private static readonly ShaderTagId LightMode = new("LightMode");

    public static string Of(Shader shader) => Hash(Parts(shader));

    // Whether an extra (pixel) light draws the shader at all: a pass with light mode ForwardAdd.
    public static bool HasForwardAdd(Shader shader)
    {
        for (var i = 0; i < shader.passCount; i++)
        {
            if (string.Equals(shader.FindPassTagValue(i, LightMode).name, "ForwardAdd", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    // The first 16 hex digits of the SHA-256 of the parts, each ended by a line feed.
    public static string Hash(IEnumerable<string> parts)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(string.Join("\n", parts)));
        var hex = new StringBuilder();
        for (var i = 0; i < 8; i++)
            hex.Append(bytes[i].ToString("x2", CultureInfo.InvariantCulture));
        return hex.ToString();
    }

    // The parts, readable for a log.
    private static IEnumerable<string> Parts(Shader shader)
    {
        yield return $"name {shader.name}";
        yield return $"queue {shader.renderQueue} lod {shader.maximumLOD}";
        for (var i = 0; i < shader.GetPropertyCount(); i++)
        {
            var type = shader.GetPropertyType(i);
            var value = type is ShaderPropertyType.Float or ShaderPropertyType.Range
                ? shader.GetPropertyDefaultFloatValue(i).ToString("R", CultureInfo.InvariantCulture)
                : type is ShaderPropertyType.Vector or ShaderPropertyType.Color ? shader.GetPropertyDefaultVectorValue(i).ToString("R", CultureInfo.InvariantCulture) : "";
            yield return $"prop {shader.GetPropertyName(i)} {type} {shader.GetPropertyFlags(i)} {value}";
        }
        for (var i = 0; i < shader.passCount; i++)
            yield return $"pass {i} {shader.FindPassTagValue(i, LightMode).name}";
        foreach (var keyword in shader.keywordSpace.keywords)
            yield return $"keyword {keyword.name}";
    }
}
