using System.Collections.Generic;
using HarmonyLib;
using MultiSun.Dyson;
using MultiSun.Stars;
using MultiSun.Suns;
using NebulaModel.Packets.Universe;
using NebulaWorld;
using NebulaWorld.Universe;

namespace MultiSun.Nebula;

// A client holds the spheres of its local system: one per sun. Nebula asks the host for the sphere of the local star
// (a host star has none) and unloads every other; here a request for a host becomes requests for its suns, one at a time
// (Nebula has one request in flight), and the unload keeps every sun of the local system.
[HarmonyPatch(typeof(DysonSphereManager))]
internal static class SphereLoading
{
    private static readonly HashSet<int> Loaded = new();   // sphere data received from the host
    private static readonly Queue<int> Pending = new();
    private static readonly Dictionary<int, long> ExportTicks = new(); // star index -> the host's tick of the sphere it is sending

    internal static void Reset()
    {
        Loaded.Clear();
        Pending.Clear();
        ExportTicks.Clear();
    }

    // The host's tick for the sphere of starIndex, which arrives next (SphereTickPacket).
    internal static void ExpectTick(int starIndex, long tick) => ExportTicks[starIndex] = tick;

    [HarmonyPatch(nameof(DysonSphereManager.RequestDysonSphere))]
    [HarmonyPrefix]
    private static bool Request(DysonSphereManager __instance, int starIndex)
    {
        var star = StarLookup.StarAt(GameMain.galaxy, starIndex);
        if (!SunRegistry.IsHost(star))
            return true;
        QueueMissing(star);
        RequestNext(__instance);
        return false;
    }

    [HarmonyPatch(nameof(DysonSphereManager.UnloadRemoteDysonSpheres))]
    [HarmonyPrefix]
    private static bool Unload(DysonSphereManager __instance)
    {
        var viewedStar = GameMain.localStar ?? UIRoot.instance.uiGame.dysonEditor.selection.viewStar;
        var keep = new HashSet<int>(SystemSpheres.StarIndices(viewedStar));
        var spheres = GameMain.data.dysonSpheres;
        for (var i = 0; i < spheres.Length; i++)
        {
            if (spheres[i] == null || keep.Contains(i))
                continue;
            Multiplayer.Session.Network.SendPacket(new DysonSphereLoadRequest(i, DysonSphereRequestEvent.Unload));
            spheres[i] = null;
            Loaded.Remove(i);
        }
        __instance.IsNormal = true;
        return false;
    }

    // NebulaModAPI.OnDysonSphereLoadFinished: the system's other suns follow.
    internal static void OnSphereLoaded(int starIndex)
    {
        Loaded.Add(starIndex);
        var sun = StarLookup.StarAt(GameMain.galaxy, starIndex);
        if (SunRegistry.IsSun(sun))
        {
            if (ExportTicks.TryGetValue(starIndex, out var tick))
            {
                ExportTicks.Remove(starIndex);
                BulletPatches.Reanchor(sun, StarsFeature.Source, tick);
            }
            QueueMissing(sun);
        }
        RequestNext(Multiplayer.Session.DysonSpheres);
    }

    private static void QueueMissing(StarData star)
    {
        foreach (var index in SystemSpheres.StarIndices(star))
            if (!Loaded.Contains(index) && !Pending.Contains(index))
                Pending.Enqueue(index);
    }

    private static void RequestNext(DysonSphereManager manager)
    {
        if (manager.RequestingIndex != -1)
            return;
        while (Pending.Count > 0)
        {
            var index = Pending.Dequeue();
            if (Loaded.Contains(index))
                continue;
            manager.RequestDysonSphere(index, false); // a sun: Nebula's own request
            return;
        }
    }
}
