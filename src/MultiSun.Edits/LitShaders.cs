using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ShaderLoader.Edits;

namespace MultiSun.Edits;

// What the edit sets of the lit shaders share.
internal static class LitShaders
{
    // The sun the extra light comes from, found once per pixel program.
    private const string Prelude = @"
static int sunOfLight;
";

    // The ambient colors the extra light's pass leaves out.
    public static readonly string[] AmbientColors = { "_Global_AmbientColor0", "_Global_AmbientColor1", "_Global_AmbientColor2" };

    // The set of a lit shader: editBase edits the base pass (null: the game's own), editExtraLight the extra directional light's,
    // which also gets a variant with that light's shadows unless shadow is false (the shader takes none). before: see SunPrelude.Hlsl.
    public static EditSet Lit(this EditSet set, Action<Program> editBase, Action<Program> editExtraLight, string before = "", bool shadow = true)
    {
        set = set.Prelude(SunPrelude.Hlsl(before) + Prelude).Declare();
        if (shadow)
        {
            set = set.Texture("Texture2D<float4>", "_ShadowMapTexture");
        }
        if (editBase != null)
        {
            set = set.Edit(p => p.Is(Stage.Pixel, "FORWARDBASE"), editBase);
        }
        set = set.Edit(p => p.Is(Stage.Pixel, "FORWARDADD", "DIRECTIONAL"), editExtraLight);
        return shadow ? set.Variant(p => p.Is(Stage.Pixel, "FORWARDADD", "DIRECTIONAL"), new[] { "SHADOWS_SCREEN" }, Shadow) : set;
    }

    // The dots with the up vector: a stage input, else the one stage input that the pixel stage normalises (a semantic: no
    // property name starts with an upper-case letter).
    public static Found<DotMatch> UpDots(Found<DotMatch> dots)
    {
        var stageInputs = dots.Where(d => d.Other.IsStageInput);
        return stageInputs.Count > 0 ? stageInputs : dots.Where(d => d.Other.Leaves.Count == 1 && char.IsUpper(d.Other.Leaves[0][0]));
    }

    // The sun's elevation (its dots with the up vector) takes the highest sun's of suns, a direction array, where it picks day
    // or night: every use that is not the light's own (by default one that scales the light's color: the sunset tint and
    // shadow softening), and the mecha lamp's gate, the negated dot as a whole (none in a shader without the lamp: lamp is
    // false). expectedUses: how many the game has (the number of the shader's states).
    public static void DayOfHighestSun(Found<DotMatch> elevation, string suns, int expectedUses = -1, bool lamp = true, Func<Use, bool> isOwnLight = null)
    {
        isOwnLight ??= use => use.Scales("_LightColor0");
        var elevationDot = elevation.Where(d => d.Sign > 0).One();
        var stateUses = elevationDot.Result.Uses.Where(use => !isOwnLight(use));
        if (expectedUses >= 0)
        {
            stateUses.Exactly(expectedUses);
        }
        elevationDot.Result.Replace(stateUses, $"StateUp({{1}}, {suns})", elevationDot.Other);
        foreach (var gate in elevation.Where(d => d.Sign < 0).Exactly(lamp ? 1 : 0))
        {
            gate.Replace($"StateUp({{1}}, {suns})", gate.Other);
        }
    }

    // The elevation of _Global_SunDir, the sun the game lights the world by, takes the highest sun's.
    public static void GateByHighestSun(Program program)
    {
        var gate = program.Dots("_Global_SunDir").One();
        gate.Replace("StateUp({1}, _Global_SunDirs)", gate.Other);
    }

    // The extra light's pass of a PBR-style shader: no ambient, lamp or probe again (alsoZero: what else the game adds again),
    // the sunset colors of the light's own sun.
    public static void ExtraLight(Program program, params string[] alsoZero)
    {
        program.Zero(AmbientColors.Concat(new[] { "_Global_PointLightPos", "_Global_PGI" }).Concat(alsoZero).ToArray());
        SunsetOfLight(program);
    }

    // The values an edit expects to find, or an EditException that says what was missing.
    public static List<Value> Found(IEnumerable<Value> values, int count, Program program, string what)
    {
        var found = values.ToList();
        if (found.Count != count)
        {
            throw program.Fail($"{what} found {found.Count}, expected {count}");
        }
        return found;
    }

    public static void ReplaceAll(IEnumerable<Value> values, string hlsl)
    {
        foreach (var value in values)
        {
            value.Replace(hlsl);
        }
    }

    // The sunset colors are those of the light's own sun; colorFormat wraps each.
    public static void SunsetOfLight(Program program, string colorFormat = "{0}")
    {
        program.Entry("sunOfLight = SunOf(_WorldSpaceLightPos0.xyz); run();");
        for (int i = 0; i < 3; i++)
        {
            program.ReplaceInput($"_Global_SunsetColor{i}",
                $"float4({string.Format(CultureInfo.InvariantCulture, colorFormat, $"_Global_SunsetColors{i}[sunOfLight].rgb")}, 0)");
        }
    }

    // The screen-space shadow at the pixel scales the occlusion value, the game's own shadow term.
    private static void Shadow(Program program)
    {
        var position = program.StageInput("SV_POSITION");
        program.Dots("unity_OcclusionMaskSelector").One().Result
            .Replace("{0} * _ShadowMapTexture.Load(int3(int2({1}, {2}), 0)).x", position[0], position[1]);
    }
}
