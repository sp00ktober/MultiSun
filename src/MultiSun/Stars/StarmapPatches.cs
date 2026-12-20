using HarmonyLib;
using MultiSun.Suns;
using UnityEngine;

namespace MultiSun.Stars;

// In the starmap a sun redirects to its host and the host's own dot is hidden.
[HarmonyPatch]
internal static class StarmapPatches
{
    // Hover, click, route and fast travel all read mouseHoverStar.
    [HarmonyPatch(typeof(UIStarmap), "MouseHoverCheck")]
    [HarmonyPostfix]
    private static void Hover(UIStarmap __instance)
    {
        var hover = __instance.mouseHoverStar;
        if (hover == null || !SunRegistry.IsSun(hover.star))
            return;
        var host = SunRegistry.HostOf(hover.star);
        if (host.index >= 0 && host.index < __instance.starUIs.Length)
            __instance.mouseHoverStar = __instance.starUIs[host.index];
    }

    // A sun's body is drawn but not hit by the starmap's ray, so it neither hides the host's label nor catches a click.
    [HarmonyPatch(typeof(UIStarmapStarObject), "_OnInit")]
    [HarmonyPostfix]
    private static void SunInit(UIStarmapStarObject __instance)
    {
        if (!SunRegistry.IsSun(__instance.star))
            return;
        foreach (var collider in __instance.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;
    }

    // The host is the empty barycentre: no body, halo or dot; its collider and label stay for hover and clicks.
    [HarmonyPatch(typeof(UIStarmapStarObject), "_OnLateUpdate")]
    [HarmonyPostfix]
    private static void HideHost(UIStarmapStarObject __instance)
    {
        if (!SunRegistry.IsHost(__instance.star))
            return;
        __instance.spotObj.enabled = false;
        if (__instance.massObj != null)
            __instance.massObj.enabled = false;
        if (__instance.blackObj != null)
            __instance.blackObj.enabled = false;
    }

    [HarmonyPatch(typeof(UIStarmapStar), "_OnLateUpdate")]
    [HarmonyPostfix]
    private static void SunLabel(UIStarmapStar __instance)
    {
        if (!SunRegistry.IsSun(__instance.star))
            return;
        __instance.nameText.gameObject.SetActive(false);
        __instance.bubbleBtn.gameObject.SetActive(false);
        __instance.markerIcons._Close();
    }

    // The sector view leaves suns out.
    [HarmonyPatch(typeof(UISV_FilterResult), nameof(UISV_FilterResult.GetStarState))]
    [HarmonyPostfix]
    private static void SectorView(StarData star, ref int __result)
    {
        if (SunRegistry.IsSun(star))
            __result = 0;
    }
}
