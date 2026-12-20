using HarmonyLib;
using UnityEngine;

namespace MultiSun.Dyson;

// The silo window gets a button that sets which sun the silo shoots at.
[HarmonyPatch]
internal static class SiloWindowPatches
{
    private static readonly Vector2 ButtonPosition = new(50, -250); // from the window's top left; the game's prefab lays the window out

    private static SunPicker _picker;

    [HarmonyPatch(typeof(UISiloWindow), "OnSiloIdChange")]
    [HarmonyPostfix]
    private static void SiloChanged(UISiloWindow __instance) => SyncSilo(__instance);

    [HarmonyPatch(typeof(UISiloWindow), "_OnUpdate")]
    [HarmonyPostfix]
    private static void SiloUpdated(UISiloWindow __instance) => SyncSilo(__instance);

    [HarmonyPatch(typeof(UISiloWindow), "_OnClose")]
    [HarmonyPostfix]
    private static void SiloClosed() => _picker?.Show(false);

    private static void SyncSilo(UISiloWindow window)
    {
        if (!window.active || window.factory == null || window.siloId == 0)
            return;
        var system = Spheres.SystemOf(window.factory);
        if (system == null)
        {
            _picker?.Show(false);
            return;
        }
        if (_picker == null || !_picker.IsAlive)
            _picker = SunPicker.Create(window.windowTrans, window.titleText.font, ButtonPosition, SunPicker.ButtonSize, () => CycleSilo(window));
        _picker.Show(true);
        var stored = SiloTargets.Get(window.factory.planetId, window.siloId);
        var slot = Spheres.SlotOrPrimary(stored, system.Suns.Count);
        window.dysonSphere = Spheres.Of(system.Suns[slot]) ?? window.dysonSphere;
        _picker.SetLabel(slot == stored
            ? $"Target sun {slot + 1} of {system.Suns.Count}: {system.Suns[slot].displayName}"
            : $"Target sun {stored + 1} of {system.Suns.Count}: - (shoots at sun 1)");
    }

    private static void CycleSilo(UISiloWindow window)
    {
        var system = Spheres.SystemOf(window.factory);
        if (system == null || window.siloId == 0)
            return;
        var slot = Spheres.SlotOrPrimary(SiloTargets.Get(window.factory.planetId, window.siloId), system.Suns.Count);
        SiloTargets.Set(window.factory.planetId, window.siloId, (slot + 1) % system.Suns.Count);
        SyncSilo(window);
    }

    [HarmonyPatch(typeof(UISiloWindow), "OnEditNodeClick")]
    [HarmonyPrefix]
    private static void EditNodes(UISiloWindow __instance)
    {
        var system = Spheres.SystemOf(__instance.factory);
        if (system != null && __instance.siloId != 0)
            EditorTarget.Set(Spheres.SunAt(system, Spheres.SlotOrPrimary(SiloTargets.Get(__instance.factory.planetId, __instance.siloId), system.Suns.Count)));
    }
}
