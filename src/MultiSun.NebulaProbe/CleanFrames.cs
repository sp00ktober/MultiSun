using HarmonyLib;

namespace MultiSun.NebulaProbe;

// Once the probe is in use, no milestone or achievement popups cover the screenshots.
[HarmonyPatch]
internal static class CleanFrames
{
    internal static bool Quiet; // set by the probe's first command on this peer

    [HarmonyPatch(typeof(UIVariousPopupGroup), nameof(UIVariousPopupGroup.Determine))]
    [HarmonyPrefix]
    private static bool Popups() => !Quiet;
}
