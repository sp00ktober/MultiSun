using System.Collections.Generic;
using System.Linq;
using ShaderLoader.Edits;

namespace MultiSun.Edits;

// What the sun-loop edit sets share: the prelude runs the game's code once per sun slot, collecting each per-sun term, and
// once more with the combined values. Three rules combine the suns (docs/shader-edits.md): SUM and SUM3 add, LERP lerps toward
// their mean color, HIGH takes the highest state (StateDot of Suns.cginc).
internal static class SunLoop
{
    // Collectors: one macro invocation per term, replacing the game's value x of that term. While gathering, a collector
    // takes the sun's share of x and gives x back; the last run gives the combined value.
    //   SUM: the weighted sum; last is its combined value (e.g. clamped).  SUM3: the same for a color component i.
    //   LERP: a sum that also weights the color col, for a lerp toward the suns' mean color; n##Color(i) is component i.
    //   HIGH: the highest StateDot of the suns.
    private const string Collectors = @"
static bool gather;
static float weight;
static float4 sunDir, sunset0, sunset1, sunset2;
#define SUM(n, last) static float s##n; float n(float x) { if (gather) { s##n += weight * x; return x; } return last; }
#define SUM3(n) static float3 s##n; float n(int i, float x) { if (gather) { s##n[i] += weight * x; return x; } return s##n[i]; }
#define LERP(n, col) static float s##n; static float3 s##n##Col; \
    float n(float x) { if (gather) { s##n += weight * x; s##n##Col += weight * x * col.rgb; return x; } return min(s##n, 1); } \
    float n##Color(int i) { return gather ? col[i] : s##n##Col[i] / max(s##n, 1e-6); }
#define HIGH(n) static float s##n = -1; float n(float x) { if (gather) { s##n = max(s##n, StateDot(x, weight)); return x; } return s##n; }
";

    // The set's prelude: Suns.cginc, the collectors, the set's own HLSL (its collector invocations and statics), and Suns(),
    // which runs the game's code for each of directionArray's slots (a float4 array, weight in .w; a slot past the count weighs
    // 0). setup sets the set's per-sun statics from slot k; with sunset the sunset colors too.
    public static EditSet Loop(this EditSet set, string directionArray, string hlsl, string setup = "", bool sunset = false) => set
        .Prelude(SunPrelude.Hlsl() + Collectors + hlsl + $@"
void Suns() {{
    gather = true;
    [unroll] for (int k = 0; k < MAX_SUNS; k++) {{
        weight = k < SunCount() ? {directionArray}[k].w : 0;
        sunDir = float4({directionArray}[k].xyz, 0);
        {(sunset ? "sunset0 = _Global_SunsetColors0[k]; sunset1 = _Global_SunsetColors1[k]; sunset2 = _Global_SunsetColors2[k];" : "")}
        {setup}
        run();
    }}
    gather = false;
    run();
}}")
        .Declare();

    // The game's three sunset colors read those of the slot (Loop with sunset).
    public static void ReadSunset(Program program)
    {
        for (int component = 0; component < 3; component++)
        {
            program.ReplaceInput($"_Global_SunsetColor{component}", $"sunset{component}");
        }
    }

    // The loop is the entry; inputs: the game's sun inputs, which the last run may not depend on.
    public static void Finish(Program program, params string[] inputs)
    {
        program.Entry("Suns();");
        program.RequireCovered(inputs);
    }

    public static DotMatch DotOf(Program program, string sun, params string[] leaves) =>
        program.Dots(sun).Where(d => d.Other.Leaves.SequenceEqual(leaves)).One();

    public static bool ScalesOrFalse(Use use, string input)
    {
        try
        {
            return use.Scales(input);
        }
        catch (EditException)
        {
            return false;
        }
    }

    // lit and dawn are where the perpendicular dot and the camera's elevation first meet; dawn colors the sky (it meets skyColor).
    public static (Value Lit, Value DawnPart, Value Dawn) LitAndDawn(DotMatch perpendicular, DotMatch camera, string skyColor)
    {
        var meetings = perpendicular.Result.Joins(camera.Result).Exactly(2);
        Value dawnPart = meetings.Where(j => j.Value.Meets(skyColor)).One().Value;
        Value lit = meetings.Where(j => !j.Value.Meets(skyColor)).One().Value;
        return (lit, dawnPart, dawnPart.Chain());
    }

    // The sun's direction and color are the loop's, and the lit, dawn and halo terms (and the halo's three colors) take their
    // share of the sun at hand; the atmospheres do this first.
    public static void ReplaceSunTerms(Program program, Value lit, Value dawn, Value halo, List<Use> haloColors)
    {
        program.ReplaceInput("_SunDir", "sunDir");
        program.ReplaceInput("_Color4", "sunColor");
        lit.Replace("Lit({0})");
        dawn.Replace("Dawn({0})");
        halo.Replace("Halo({0})");
        for (int i = 0; i < 3; i++)
        {
            haloColors[i].User.Replace($"HaloColor({i}, {{0}})");
        }
    }

    // The uses of the members of a color input outside the products with the halo, with their component.
    public static List<(Value, Use, int)> ColorUses(Program program, string input, IEnumerable<int> except)
    {
        var result = new List<(Value, Use, int)>();
        var skip = new HashSet<int>(except);
        var members = program.Values(ValueKind.Input).Where(v => v.Leaves.Count == 1 && v.Leaves[0] == input).OrderBy(v => v.Order).ToList();
        for (int component = 0; component < members.Count; component++)
        {
            foreach (var use in members[component].Uses.Where(u => u.User != null && !skip.Contains(u.User.Order)))
            {
                result.Add((members[component], use, component));
            }
        }
        return result;
    }
}
