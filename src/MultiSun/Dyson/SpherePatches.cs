using System;
using System.Collections.Generic;
using HarmonyLib;
using MultiSun.Suns;

namespace MultiSun.Dyson;

// A sun has its own sphere; the host has none and every "the star's sphere" lookup of a host
// names its primary sun's.
[HarmonyPatch]
internal static class SpherePatches
{
    [HarmonyPatch(typeof(DysonSphere), nameof(DysonSphere.Init))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> PlanetsForInit(IEnumerable<CodeInstruction> code) =>
        TranspilerHelpers.ReplaceFieldLoads(code, AccessTools.Field(typeof(StarData), nameof(StarData.planets)), AccessTools.Method(typeof(HostReads), nameof(HostReads.PlanetsOf)), 1);

    [HarmonyPatch(typeof(DysonSphere), nameof(DysonSphere.productRegister), MethodType.Getter)]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> ProductRegister(IEnumerable<CodeInstruction> code) => ReadSystemId(code, 1);

    [HarmonyPatch(typeof(DysonSphere), nameof(DysonSphere.consumeRegister), MethodType.Getter)]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> ConsumeRegister(IEnumerable<CodeInstruction> code) => ReadSystemId(code, 1);

    [HarmonyPatch(typeof(DysonSphereStatPlan), nameof(DysonSphereStatPlan.CalculateStatDetail))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> StatDetail(IEnumerable<CodeInstruction> code) => ReadSystemId(code, 1);

    [HarmonyPatch(typeof(DysonSphereStatPlan), nameof(DysonSphereStatPlan.CalculateStatSpeed))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> StatSpeed(IEnumerable<CodeInstruction> code) => ReadSystemId(code, 1);

    private static IEnumerable<CodeInstruction> ReadSystemId(IEnumerable<CodeInstruction> code, int expected) =>
        TranspilerHelpers.ReplaceFieldLoads(code, AccessTools.Field(typeof(StarData), nameof(StarData.id)), AccessTools.Method(typeof(HostReads), nameof(HostReads.SystemIdOf)), expected);

    // The host never gets a sphere: a request for it creates and returns its primary sun's. First, so that Nebula's client
    // prefix on the same method (a dummy sphere and a request to the host) sees the sun's index.
    [HarmonyPatch(typeof(GameData), nameof(GameData.CreateDysonSphere))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void RedirectHostToPrimary(GameData __instance, ref int starIndex)
    {
        if (SunRegistry.TryGetHosted(StarLookup.StarAt(__instance.galaxy, starIndex), out var system))
            starIndex = system.Suns[0].index;
    }

    [HarmonyPatch(typeof(PlanetFactory), nameof(PlanetFactory.dysonSphere), MethodType.Getter)]
    [HarmonyPrefix]
    private static bool FactorySphere(PlanetFactory __instance, ref DysonSphere __result)
    {
        var system = Spheres.SystemOf(__instance);
        if (system == null)
            return true;
        __result = Spheres.Primary(system);
        return false;
    }

    // A building of the system may name any sun, so all of them get their sphere.
    [HarmonyPatch(typeof(PlanetFactory), nameof(PlanetFactory.CheckOrCreateDysonSphere))]
    [HarmonyPrefix]
    private static bool CheckOrCreate(PlanetFactory __instance, ref DysonSphere __result)
    {
        var system = Spheres.SystemOf(__instance);
        if (system == null)
            return true;
        Spheres.CreateAll(system);
        __result = Spheres.Primary(system);
        return false;
    }

    // The editor views a sun, never the host; EditorTarget names the sun a window asked for.
    // First, so that Nebula's client prefix on the same method (which closes the editor when "the local star's sphere" is
    // missing, and the host has none) sees the sun.
    [HarmonyPatch(typeof(DESelection), nameof(DESelection.SetViewStar))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void ViewSunInsteadOfHost(ref StarData starData)
    {
        if (!SunRegistry.TryGetHosted(starData, out var system))
            return;
        starData = EditorTarget.Take(system) ?? system.Suns[0];
    }

    // Whether the spheres of this system's suns come from the host (a Nebula client): the editor then creates none of them.
    internal static Func<bool> SpheresComeFromHost = () => false;

    // The sun whose empty sphere the current refresh keeps listed (see ListStarZeroFallback).
    private static StarData _fallbackSun;

    // The editor's sphere list creates star 0's sphere when none exists; for a host star 0 has none to read back. Init also
    // runs this, so only that guard happens here and the suns' spheres wait for the editor to open.
    [HarmonyPatch(typeof(UIDETopFunction), nameof(UIDETopFunction.ResetDysonComboBox))]
    [HarmonyPrefix]
    internal static void BeforeReset()
    {
        var data = GameMain.data;
        if (data?.dysonSpheres == null)
            return;
        foreach (var sphere in data.dysonSpheres)
            if (sphere != null)
                return;
        Spheres.Create(0);
    }

    // Opening creates the local system's suns' spheres, as the local star has its own; before the list's own Reset and Refresh.
    [HarmonyPatch(typeof(UIDETopFunction), "_OnOpen")]
    [HarmonyPrefix]
    internal static void BeforeOpen() => CreateLocalSuns();

    // Refresh runs from opening and from the filter button only.
    [HarmonyPatch(typeof(UIDETopFunction), nameof(UIDETopFunction.RefreshDysonComboBox))]
    [HarmonyPrefix]
    internal static void BeforeRefresh(bool ___hideEmptyDSInBox)
    {
        CreateLocalSuns();
        ListStarZeroFallback(___hideEmptyDSInBox);
    }

    [HarmonyPatch(typeof(UIDETopFunction), nameof(UIDETopFunction.RefreshDysonComboBox))]
    [HarmonyFinalizer]
    internal static void AfterRefresh() => _fallbackSun = null;

    private static void CreateLocalSuns()
    {
        var data = GameMain.data;
        if (data?.dysonSpheres == null || SpheresComeFromHost())
            return;
        if (SunRegistry.TryGetHosted(data.localStar, out var system))
            Spheres.CreateAll(system);
    }

    // When the list would be empty the game creates star 0's sphere and reads it back; at a host that slot is empty. Star 0's
    // primary sun's sphere is created and listed instead, which is the sphere the game shows then.
    internal static void ListStarZeroFallback(bool hideEmpty)
    {
        _fallbackSun = null;
        var data = GameMain.data;
        if (data?.dysonSpheres == null || !SunRegistry.TryGetHosted(StarLookup.StarAt(data.galaxy, 0), out var system))
            return;
        for (var i = 0; i < data.dysonSpheres.Length; i++)
            if (Listed(data, i, hideEmpty))
                return;
        var sun = system.Suns[0];
        Spheres.Create(sun.index);
        _fallbackSun = sun;
    }

    // The test the list's loop makes per sphere, with the same two replacements the transpiler makes in it.
    internal static bool Listed(GameData data, int index, bool hideEmpty)
    {
        var sphere = data.dysonSpheres[index];
        return sphere != null && (!hideEmpty || !HiddenWhenEmpty(sphere) || index == (ListedLocalStar(data)?.index ?? -1));
    }

    // The list hides empty spheres but the local star's, which a host does not have: its primary sun stands for it, and no sun
    // of the local system is hidden.
    [HarmonyPatch(typeof(UIDETopFunction), nameof(UIDETopFunction.RefreshDysonComboBox))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> RefreshListsSuns(IEnumerable<CodeInstruction> code) => ListSuns(code, "RefreshDysonComboBox");

    // The same rule decides whether the list's "show all" button has anything to show.
    [HarmonyPatch(typeof(UIDETopFunction), "_OnUpdate")]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> UpdateListsSuns(IEnumerable<CodeInstruction> code) => ListSuns(code, "_OnUpdate");

    private static IEnumerable<CodeInstruction> ListSuns(IEnumerable<CodeInstruction> code, string where)
    {
        var local = TranspilerHelpers.ReplaceCalls(code, AccessTools.PropertyGetter(typeof(GameData), nameof(GameData.localStar)), AccessTools.Method(typeof(SpherePatches), nameof(ListedLocalStar)), 2, where);
        return TranspilerHelpers.ReplaceCalls(local, AccessTools.PropertyGetter(typeof(DysonSphere), nameof(DysonSphere.isEmpty)), AccessTools.Method(typeof(SpherePatches), nameof(HiddenWhenEmpty)), 1, where);
    }

    // The local star as the list knows it: a host's primary sun.
    internal static StarData ListedLocalStar(GameData data)
    {
        var star = data.localStar;
        return SunRegistry.TryGetHosted(star, out var system) ? system.Suns[0] : star;
    }

    // Whether the list may hide an empty sphere: never one of the local system's suns, nor the fallback's.
    internal static bool HiddenWhenEmpty(DysonSphere sphere) =>
        sphere.starData != _fallbackSun && !(SunRegistry.TryGetSystem(sphere.starData, out var system) && system.Host == GameMain.data?.localStar) && sphere.isEmpty;
}
