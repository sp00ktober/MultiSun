using System;
using HarmonyLib;
using TitanWorlds.Api;

namespace MultiSun.Stars;

// Suns as galaxy stars: append after TitanWorlds' generation, move them per tick, and fix what treats a star as a system.
internal static class StarsFeature
{
    internal static readonly TitanSunSource Source = new();

    internal static void Install(Harmony harmony)
    {
        WideSystems.RegisterSunProvider(Plugin.Guid, SunIndices.Revision, new TitanSunProvider(Source, TitanSunSource.TakeOver, () => Math.Max(GameMain.gameTick, 0)));
        PatchInstaller.Install(harmony, Plugin.Log, typeof(GenerationPatches), typeof(MotionPatches), typeof(NearestStarPatches), typeof(GeneratedStarPatches),
            typeof(StarmapPatches), typeof(SimulatorPatches));
    }
}
