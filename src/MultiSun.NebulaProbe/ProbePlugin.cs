using BepInEx;
using HarmonyLib;
using MultiSun.Nebula;

namespace MultiSun.NebulaProbe;

// Loads the probe next to MultiSun.Nebula and gives its power switch and popup filter their patches.
[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency(NebulaPlugin.Guid)]
public class ProbePlugin : BaseUnityPlugin
{
    internal void Awake() // called by Unity
    {
        var harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
        PatchInstaller.Install(harmony, Logger, typeof(PowerSwitch), typeof(CleanFrames));
        Logger.LogInfo("MultiSun probe ready");
    }
}
