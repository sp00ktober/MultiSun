using HarmonyLib;
using UnityEngine;

namespace MultiSun.Dyson;

// The ejector window gets a button that cycles through the suns of the system; the window then lists the orbits of that
// sun (the orbit picker shows its swarm).
[HarmonyPatch]
internal static class EjectorWindowPatches
{
    private static readonly Vector2 ButtonPosition = new(50, -178); // from the window's top left; the game's prefab lays the window out

    private static SunPicker _picker;
    private static int _viewedSlot; // the sun slot the window lists

    internal static int ViewedSlot => _viewedSlot;

    [HarmonyPatch(typeof(UIEjectorWindow), "OnEjectorIdChange")]
    [HarmonyPostfix]
    private static void EjectorChanged(UIEjectorWindow __instance) => SyncEjector(__instance, true);

    [HarmonyPatch(typeof(UIEjectorWindow), "_OnUpdate")]
    [HarmonyPostfix]
    private static void EjectorUpdated(UIEjectorWindow __instance) => SyncEjector(__instance, false);

    [HarmonyPatch(typeof(UIEjectorWindow), "_OnClose")]
    [HarmonyPostfix]
    private static void EjectorClosed() => _picker?.Show(false);

    private static void SyncEjector(UIEjectorWindow window, bool reset)
    {
        if (!window.active || window.factory == null || window.ejectorId == 0)
            return;
        var system = Spheres.SystemOf(window.factory);
        if (system == null)
        {
            _picker?.Show(false);
            return;
        }
        ref var ejector = ref window.factorySystem.ejectorPool[window.ejectorId];
        if (ejector.id != window.ejectorId)
            return;
        if (reset)
            _viewedSlot = Spheres.SlotOrPrimary(OrbitCode.Slot(ejector.orbitId), system.Suns.Count);
        if (_picker == null || !_picker.IsAlive)
            _picker = SunPicker.Create(window.windowTrans, window.titleText.font, ButtonPosition, SunPicker.ButtonSize, () => CycleEjector(window));
        _picker.Show(true);
        var sun = system.Suns[_viewedSlot];
        window.dysonSwarm = Spheres.Of(sun)?.swarm;
        window.orbitPicker.orbitId = OrbitCode.Slot(ejector.orbitId) == _viewedSlot ? OrbitCode.Orbit(ejector.orbitId) : 0;
        window.orbitPicker.runtimeOrbitId = OrbitCode.Slot(ejector.runtimeOrbitId) == _viewedSlot ? OrbitCode.Orbit(ejector.runtimeOrbitId) : 0;
        window.orbitPicker.UpdateEnables(window.dysonSwarm?.orbits, window.dysonSwarm?.orbitCursor ?? 0);
        _picker.SetLabel($"Orbits of sun {_viewedSlot + 1} of {system.Suns.Count}: {sun.displayName}");
    }

    internal static void CycleEjector(UIEjectorWindow window)
    {
        var system = Spheres.SystemOf(window.factory);
        if (system == null)
            return;
        _viewedSlot = (_viewedSlot + 1) % system.Suns.Count;
        SyncEjector(window, false);
    }

    // The orbit button of the viewed sun: the code carries the sun. Orbit 0 keeps the sun only for an auto orbit.
    [HarmonyPatch(typeof(UIEjectorWindow), "OnSetOrbit")]
    [HarmonyPrefix]
    private static bool SetOrbit(UIEjectorWindow __instance, int orbitId)
    {
        var window = __instance;
        if (Spheres.SystemOf(window.factory) == null)
            return true;
        if (window.ejectorId == 0 || window.factorySystem.ejectorPool[window.ejectorId].id != window.ejectorId || window.dysonSwarm == null)
            return false;
        ref var ejector = ref window.factorySystem.ejectorPool[window.ejectorId];
        var swarm = window.dysonSwarm;
        if (orbitId <= 0)
            ejector.SetOrbit(ejector.autoOrbit ? OrbitCode.Encode(_viewedSlot, 0) : 0);
        else if (orbitId < swarm.orbitCursor && orbitId == swarm.orbits[orbitId].id && swarm.orbits[orbitId].enabled)
            ejector.SetOrbit(OrbitCode.Encode(_viewedSlot, orbitId));
        return false;
    }

    [HarmonyPatch(typeof(UIEjectorWindow), "OnEditOrbitClick")]
    [HarmonyPrefix]
    private static void EditOrbits(UIEjectorWindow __instance)
    {
        var system = Spheres.SystemOf(__instance.factory);
        if (system != null)
            EditorTarget.Set(Spheres.SunAt(system, _viewedSlot));
    }
}
