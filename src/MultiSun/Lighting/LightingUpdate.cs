using System.Collections.Generic;
using MultiSun.Suns;
using UnityEngine;

namespace MultiSun.Lighting;

// Every frame, after the game's own updates and before the main camera culls: the suns' shader inputs of each planet
// (terrain, reform, atmosphere, clouds), the globals of the water and the lights, all from SunViews.
internal static class LightingUpdate
{
    private static readonly SunView[] Views = new SunView[SunRegistry.MaxSuns];
    private static readonly List<ShadedSun> PlanetSuns = new(SunRegistry.MaxSuns);
    private static readonly List<ShadedSun> LocalSuns = new(SunRegistry.MaxSuns);
    private static readonly HashSet<PlanetSimulator> CheckedSimulators = new();

    // The set that holds game objects, emptied when a game ends.
    internal static void Forget() => CheckedSimulators.Clear();

    internal static void OnPreCull(Camera camera)
    {
        var star = GameMain.localStar;
        var player = GameMain.mainPlayer;
        var universe = GameMain.universeSimulator;
        var hasLocalSystem = star != null && player != null && universe != null && universe.starSimulators != null;
        var step = LightPlan.StepFor(TestOverrides.LightingOff, camera == GameCamera.main, hasLocalSystem);
        if (step == LightingStep.Release)
            SunLights.Release();
        if (step != LightingStep.Update)
            return;

        var whiteMode = TestOverrides.WhiteMode?.Invoke() ?? FactoryModel.whiteMode0;
        var localPlanet = GameMain.localPlanet;
        var toWorld = Quaternion.Inverse(localPlanet?.runtimeRotation ?? Quaternion.identity);
        UpdateLocalSystem(star, player, universe, localPlanet, toWorld, whiteMode);
        UpdatePlanets(universe, localPlanet, toWorld, whiteMode);
    }

    // The globals of the water and the lights, for the local point: the local planet's centre, or the player in space.
    private static void UpdateLocalSystem(StarData star, Player player, UniverseSimulator universe, PlanetData localPlanet, Quaternion toWorld, bool whiteMode)
    {
        var count = SunViews.Get(star, localPlanet?.uPosition ?? player.uPosition, Views);
        CollectSuns(universe, count, toWorld, whiteMode, localPlanet != null, LocalSuns);
        SunInputs.SetGlobals(LocalSuns);
        SunLights.Update(universe.LocalStarSimulator(), LocalSuns, whiteMode, ShaderSwap.TerrainActive, LightingFeature.ExtraSunShadows);
    }

    // The shader inputs of every loaded planet.
    private static void UpdatePlanets(UniverseSimulator universe, PlanetData localPlanet, Quaternion toWorld, bool whiteMode)
    {
        var simulators = universe.planetSimulators;
        for (var i = 0; simulators != null && i < simulators.Length; i++)
        {
            var simulator = simulators[i];
            if (simulator == null || simulator.planetData == null || simulator.planetData.loading || simulator.planetData.factoryLoading)
                continue;
            var planet = simulator.planetData;
            var count = SunViews.Get(planet, Views);
            CollectSuns(universe, count, toWorld, whiteMode, planet == localPlanet, PlanetSuns);
            WritePlanetInputs(simulator, PlanetSuns);
        }
    }

    // Views as suns in the world frame (the local planet's): each with its star's colours. In White Mode the local planet
    // has the one sun the game gives it, the camera light.
    private static void CollectSuns(UniverseSimulator universe, int count, Quaternion toWorld, bool whiteMode, bool isLocalPlanet, List<ShadedSun> suns)
    {
        suns.Clear();
        if (whiteMode)
            count = 1;
        for (var i = 0; i < count; i++)
        {
            var view = Views[i];
            var simulator = view.Star.index < universe.starSimulators.Length ? universe.starSimulators[view.Star.index] : universe.LocalStarSimulator();
            var direction = toWorld * new Vector3((float)view.Direction.x, (float)view.Direction.y, (float)view.Direction.z);
            if (whiteMode && isLocalPlanet && FactoryModel.whiteMode0)
                direction = -GameCamera.instance.camLight.transform.forward;
            suns.Add(new ShadedSun(simulator, direction, view.Weight, whiteMode));
        }
    }

    // The inputs PlanetSimulator and CloudSimulator write: terrain, reform, atmosphere and cloud materials, which this
    // runs after, and the reform buffers a shader swap drops.
    private static void WritePlanetInputs(PlanetSimulator simulator, List<ShadedSun> suns)
    {
        if (CheckedSimulators.Add(simulator))
            SwapLateMaterials(simulator);
        var planet = simulator.planetData;
        if (simulator.surfaceRenderer is { Length: > 0 } && simulator.surfaceRenderer[0] != null)
            SunInputs.SetPlanet(simulator.surfaceRenderer[0].sharedMaterial, suns);
        if (simulator.reformMat0 != null)
            SunInputs.SetPlanet(simulator.reformMat0, suns);
        if (simulator.reformMat1 != null)
            SunInputs.SetPlanet(simulator.reformMat1, suns);
        BindReformBuffers(simulator);
        if (simulator.atmoMat != null)
            SunInputs.SetAtmosphere(simulator.atmoMat, suns);
        if (simulator.atmoMatLate != null)
            SunInputs.SetAtmosphere(simulator.atmoMatLate, suns);
        var clouds = simulator.cloudSimulator;
        if (clouds != null && planet.nephogramMaterial != null)
            SunInputs.SetClouds(planet.nephogramMaterial, simulator.transform.rotation, suns);
        if (clouds != null && clouds.cloudr != null && clouds.cloudr.material != null)
            SunInputs.SetClouds(clouds.cloudr.material, simulator.transform.rotation, suns);
    }

    // As PlanetSimulator.UpdateUniversalPosition binds them each tick (which a frozen or late-swapped material misses).
    private static void BindReformBuffers(PlanetSimulator simulator)
    {
        var platform = simulator.planetData.factory?.platformSystem;
        if (platform?.reformData == null || platform.reformDataBuffer == null || simulator.reformMat0 == null || simulator.reformMat1 == null)
            return;
        BindReformBuffers(simulator.reformMat0, platform);
        BindReformBuffers(simulator.reformMat1, platform);
    }

    private static void BindReformBuffers(Material material, PlatformSystem platform)
    {
        material.SetBuffer("_OffsetsBuffer", platform.reformOffsetsBuffer);
        material.SetBuffer("_DataBuffer", platform.reformDataBuffer);
    }

    // Materials of a planet that the preload hooks did not reach (a late proto): swap them now and say so.
    private static void SwapLateMaterials(PlanetSimulator simulator)
    {
        var swapped = 0;
        void Swap(Material material) => swapped += ShaderSwap.Apply(material) ? 1 : 0;
        if (simulator.surfaceRenderer is { Length: > 0 } && simulator.surfaceRenderer[0] != null)
            Swap(simulator.surfaceRenderer[0].sharedMaterial);
        Swap(simulator.reformMat0);
        Swap(simulator.reformMat1);
        Swap(simulator.atmoMat);
        Swap(simulator.atmoMatLate);
        Swap(simulator.oceanMat);
        Swap(simulator.planetData.nephogramMaterial);
        Swap(simulator.cloudSimulator?.cloudr?.material);
        if (swapped > 0)
            Plugin.Log.LogWarning($"{simulator.planetData.displayName}: {swapped} materials were still on the game's shaders and are swapped now");
    }
}
