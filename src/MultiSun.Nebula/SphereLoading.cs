using System.Collections.Generic;
using System.Linq;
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
    private static readonly HashSet<int> Queried = new();  // asked for by the starmap (StarmapQuery), not yet unloaded
    private static readonly Dictionary<int, long> ExportTicks = new(); // star index -> the host's tick of the sphere it is sending

    internal static void Reset()
    {
        Loaded.Clear();
        Pending.Clear();
        Queried.Clear();
        ExportTicks.Clear();
    }

    internal static bool Holds(int starIndex) => Loaded.Contains(starIndex);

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
        foreach (var index in DropOutside(GameMain.data.dysonSpheres, SystemSpheres.StarIndices(ViewedStar())))
            Multiplayer.Session.Network.SendPacket(new DysonSphereLoadRequest(index, DysonSphereRequestEvent.Unload));
        __instance.IsNormal = true;
        return false;
    }

    // The suns of a focused host whose spheres the starmap still has to ask for; marks them asked.
    internal static List<int> TakeUnqueried(StarData focus, DysonSphere[] spheres)
    {
        var indices = new List<int>();
        if (SunRegistry.IsHost(focus))
            foreach (var index in SystemSpheres.StarIndices(focus))
                if (spheres[index] == null && Queried.Add(index))
                    indices.Add(index);
        return indices;
    }

    private static StarData ViewedStar() => GameMain.localStar ?? UIRoot.instance.uiGame.dysonEditor.selection.viewStar;

    // Drops the spheres outside the system and the requests still queued (they may be of the system just left).
    internal static List<int> DropOutside(DysonSphere[] spheres, IReadOnlyCollection<int> keep)
    {
        Pending.Clear();
        var dropped = new List<int>();
        for (var i = 0; i < spheres.Length; i++)
        {
            if (spheres[i] == null || keep.Contains(i))
                continue;
            spheres[i] = null;
            Loaded.Remove(i);
            Queried.Remove(i);
            dropped.Add(i);
        }
        return dropped;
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

    internal static void QueueMissing(StarData star)
    {
        foreach (var index in SystemSpheres.StarIndices(star))
            if (!Loaded.Contains(index) && !Pending.Contains(index))
                Pending.Enqueue(index);
    }

    private static void RequestNext(DysonSphereManager manager)
    {
        if (manager.RequestingIndex != -1)
            return;
        var index = NextPending(SystemSpheres.StarIndices(ViewedStar()));
        if (index >= 0)
            manager.RequestDysonSphere(index, false); // a sun: Nebula's own request
    }

    // The next queued sphere of the viewed system that is not loaded (-1 when none); others are dropped.
    internal static int NextPending(IReadOnlyCollection<int> system)
    {
        while (Pending.Count > 0)
        {
            var index = Pending.Dequeue();
            if (!Loaded.Contains(index) && system.Contains(index))
                return index;
        }
        return -1;
    }
}
