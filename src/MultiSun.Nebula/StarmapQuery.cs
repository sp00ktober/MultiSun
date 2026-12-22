using HarmonyLib;
using NebulaAPI;
using NebulaModel.Packets.Universe;
using NebulaWorld;

namespace MultiSun.Nebula;

// Nebula's starmap click queries the focused star's sphere; a remote host has none, and the host ignores the query (and
// Nebula does not retry). So the same click queries every sun of a focused host; the starmap draws them (DrawPatches).
[HarmonyPatch(typeof(UIStarmap), nameof(UIStarmap.OnCursorFunction2Click))]
internal static class StarmapQuery
{
    [HarmonyPrefix]
    [HarmonyAfter(NebulaModAPI.NEBULA_MODID)]
    private static void QuerySuns(UIStarmap __instance)
    {
        if (!Multiplayer.IsActive || Multiplayer.Session.LocalPlayer.IsHost || Multiplayer.Session.IsInLobby || __instance.focusStar == null)
            return;
        foreach (var index in SphereLoading.TakeUnqueried(__instance.focusStar.star, GameMain.data.dysonSpheres))
            Multiplayer.Session.Network.SendPacket(new DysonSphereLoadRequest(index, DysonSphereRequestEvent.Query));
    }
}
