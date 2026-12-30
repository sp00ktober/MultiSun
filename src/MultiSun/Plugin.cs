using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using MultiSun.DarkFog;
using MultiSun.Dyson;
using MultiSun.Lighting;
using MultiSun.Stars;

namespace MultiSun;

// Several suns per star system: each a real star with its own light, Dyson sphere and Dark Fog hives.
[BepInPlugin(Guid, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency(TitanWorldsGuid, "1.2.0")] // the first with StarCapacity
[BepInDependency(ShaderLoader.Plugin.Guid)]
[BepInDependency(NebulaGuid, BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BaseUnityPlugin
{
    public const string Guid = MyPluginInfo.PLUGIN_GUID;
    public const string TitanWorldsGuid = "net.titanworlds.plugin";
    private const string NebulaGuid = "dsp.nebula-multiplayer";

    internal static ManualLogSource Log { get; private set; }

    internal void Awake() // called by Unity
    {
        Log = Logger;
        var harmony = new Harmony(Guid);
        StarsFeature.Install(harmony);
        LightingFeature.Install(harmony, Config);
        DysonFeature.Install(harmony);
        DarkFogFeature.Install(harmony);
        Log.LogInfo("MultiSun loaded");
    }
}
