using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using MultiSun.Dyson;
using NebulaAPI;
using NebulaAPI.Interfaces;

namespace MultiSun.Nebula;

// MultiSun in a Nebula session: host and clients must run the same MultiSun, a client
// holds the spheres of every sun of its system, and the choices the core keeps itself (silo targets) travel as packets.
[BepInPlugin(Guid, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency(NebulaModAPI.API_GUID)]
[BepInDependency(NebulaModAPI.NEBULA_MODID)]
[BepInDependency(MultiSun.Plugin.Guid)]
public class NebulaPlugin : BaseUnityPlugin, IMultiplayerMod
{
    public const string Guid = MyPluginInfo.PLUGIN_GUID;

    public string Version => Versions.Compose(Chainloader.PluginInfos[MultiSun.Plugin.Guid].Metadata.Version.ToString());

    public bool CheckVersion(string hostVersion, string clientVersion) => Versions.Same(hostVersion, clientVersion);

    internal void Awake() // called by Unity
    {
        NebulaModAPI.RegisterPackets(Assembly.GetExecutingAssembly());
        var harmony = new Harmony(Guid);
        PatchInstaller.Install(harmony, Logger, typeof(SphereLoading), typeof(StarmapQuery), typeof(SphereTick), typeof(LaunchPatches), typeof(EnergyRestore), typeof(OrbitSync));
        SiloSync.Install();
        NebulaModAPI.OnDysonSphereLoadFinished += SphereLoading.OnSphereLoaded;
        NebulaModAPI.OnMultiplayerGameEnded += SphereLoading.Reset;
        SpherePatches.SpheresComeFromHost = () => NebulaModAPI.IsMultiplayerActive && NebulaModAPI.MultiplayerSession.IsClient;
        NebulaSites.Install(harmony);
        Logger.LogInfo("MultiSun.Nebula loaded");
    }
}
