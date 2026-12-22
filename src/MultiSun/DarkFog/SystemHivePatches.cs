using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace MultiSun.DarkFog;

// "The hive's star is the system it attacks" -> "the system": the listed game methods read the star of a hive,
// a planet or the player through SystemHives.
internal static class SystemHivePatches
{
    private static readonly Dictionary<MethodBase, HiveReads> ReadsByMethod = new();

    internal readonly struct PatchedMethod
    {
        public PatchedMethod(Type type, string method, HiveReads reads, Type[] argumentTypes = null)
        {
            Type = type;
            Method = method;
            Reads = reads;
            ArgumentTypes = argumentTypes;
        }

        public Type Type { get; }
        public string Method { get; }
        public HiveReads Reads { get; }
        public Type[] ArgumentTypes { get; }
        public MethodBase Resolve() => (MethodBase)(ArgumentTypes == null ? AccessTools.Method(Type, Method) : AccessTools.Method(Type, Method, ArgumentTypes));
    }

    // One entry per patched game method: what is rewritten and how often.
    internal static readonly PatchedMethod[] Methods =
    {
        // The hives of the player's, a planet's or a viewed star's system: dfHives[star] -> the system's hives.
        WalksHives(typeof(ACH_HiveNearPlanet), "OnGameTick"),
        WalksHives(typeof(ACH_SpaceAttackInTime), "OnGameTick"),
        WalksHives(typeof(ADV_DFEliminated), "OnGameTick"),
        WalksHives(typeof(BGMController), "DeterminePlayList"),
        WalksHives(typeof(BGMController), "UpdateCombatLogic"),
        WalksHives(typeof(GD_SpaceHiveCheck), "Determine"),
        WalksHives(typeof(GoalTools), "GetLocalStarSpaceHiveThreat"),
        WalksHives(typeof(GuideMissionStandardMode), "OnPlanetFactoryLoad"),
        WalksHives(typeof(PlayerAction_Combat), "ActivateNearbyEnemyHive"),
        WalksHives(typeof(DFCarrierRenderer), "Update"),
        WalksHives(typeof(DFCarrierUIRenderer), "Update"),
        WalksHives(typeof(FleetComponent), "ActiveEnemyUnits_Space"),
        WalksHives(typeof(SkillSystem), "MissileSearchSpaceTarget"),
        WalksHives(typeof(UIMarkerDesc), "Refresh"),
        WalksHives(typeof(UISpaceGuide), "_OnLateUpdate"),
        WalksHives(typeof(UIZS_RadarMap), "_OnLateUpdate"),
        WalksHives(typeof(UIStarmap), "SetHivePreviewInStar"),
        new PatchedMethod(typeof(UIStarmap), "SetViewStar", new HiveReads { FirstOf = 1, Next = 1, HiveCount = 1 }), // sizes its UIs by the count
        WalksHives(typeof(EnemyDFGroundSystem), "KeyTickLogic"),
        WalksHives(typeof(EnemyDFGroundSystem), "NotifyBaseRemoving"),
        WalksHives(typeof(SectorModel), "EnemyFormDetermineInsts", next: 2),
        WalksHives(typeof(SectorModel), "EnemyFormStarmapDetermineInsts", next: 2),
        WalksHives(typeof(SectorModel), "UpdateEnemyFormationHives", next: 2),
        WalksHives(typeof(SectorModel), "UpdateHiveRenderers", next: 2),
        WalksHives(typeof(SectorModel), "UpdateStarmapEnemyFormationHives", next: 2),
        WalksHives(typeof(UIStarmap), "MouseHoverCheck", firstOfReads: new[] { 0, 1 }, next: 2),
        WalksHives(typeof(UIZS_HUD), "RefreshInfo", firstOfReads: new[] { 0, 1 }, next: 2),
        WalksHives(typeof(SpaceColliderLogic), "RaycastAllEnemyUnitsAndForms", firstOfReads: new[] { 0 }),
        WalksHives(typeof(PlayerMove_Sail), "get_targetAtten"),
        WalksHives(typeof(GeneralShieldBurst), "DoRangeDamage", firstOfReads: new[] { 0 }),
        WalksHives(typeof(GeneralShieldBurst), "Recalculate", firstOfReads: new[] { 0 }),
        WalksHives(typeof(GeneralCannonade), "TickSkillLogic", firstOfReads: new[] { 0 }),
        // Hives of the nearest star's system: the hive's star id is the system's id.
        WalksHives(typeof(DefenseSystem), "UpdateMatchSpaceEnemies", systemId: 2),
        WalksHives(typeof(DFSDynamicHashSystem), "GameTick", systemId: 2),
        WalksHives(typeof(DFSDynamicHashSystem), "SetDataCapacity", systemId: 2),
        WalksHives(typeof(Bomb_EMCapsule), "TickSkillLogic", firstOfReads: new[] { 0, 1 }, next: 2, systemId: 2),
        WalksHives(typeof(Bomb_Explosive), "TickSkillLogic", firstOfReads: new[] { 0, 1, 2 }, next: 3, systemId: 3),
        WalksHives(typeof(Bomb_Liquid), "TickSkillLogic", firstOfReads: new[] { 0, 1 }, next: 2, systemId: 2),
        // The monitor lists the hives of the local, factory and focused stars (hosts), and ranks a hive as local by its star.
        WalksHives(typeof(UIDarkFogMonitor), "OrganizeTargetList", firstOfReads: new[] { 0, 1 }, next: 2),
        new PatchedMethod(typeof(UIDarkFogMonitor), "UrgentValue", new HiveReads { HiveStar = 5 }),
        new PatchedMethod(typeof(UIDarkFogAssaultTip), "Determine", new HiveReads { HiveStar = 1 }), // "local assault" voice line
        new PatchedMethod(typeof(UIStarmap), "UpdateCursorView", new HiveReads { HiveStar = 5 }), // travel time to a hive (sail in the local system); its origin texts name the system
        // The hive's siblings are the hives that share its planets.
        new PatchedMethod(typeof(EnemyDFHiveSystem), "get_firstSibling", new HiveReads { FirstOf = 1 }),
        new PatchedMethod(typeof(EnemyDFHiveSystem), "get_siblingCount", new HiveReads { Next = 1 }),
        new PatchedMethod(typeof(EnemyDFHiveSystem), "CheckRelayCoLandingCondition", new HiveReads { Next = 1 }, new[] { typeof(int), typeof(double), typeof(double), typeof(double) }),
        new PatchedMethod(typeof(EnemyDFHiveSystem), "CheckRelayCoLandingCondition", new HiveReads { Next = 1 }, new[] { typeof(int), typeof(DFRelayComponent), typeof(bool) }),
        // The planets a hive's relays and bases go for are the host's.
        new PatchedMethod(typeof(EnemyDFHiveSystem), "CreateNativeRelays", new HiveReads { Planets = 1, PlanetCount = 2, SystemId = 1 }),
        new PatchedMethod(typeof(EnemyDFHiveSystem), "DetermineRelayDemand", new HiveReads { Planets = 3, PlanetCount = 3, Next = 1 }),
        new PatchedMethod(typeof(EnemyDFHiveSystem), "DecisionAI", new HiveReads { Planets = 1, PlanetCount = 1 }),
        new PatchedMethod(typeof(DFRelayComponent), "SearchTargetPlaceProcess", new HiveReads { Planets = 3, PlanetCount = 1 }),
        new PatchedMethod(typeof(DFRelayComponent), "ValidateTargetedMarker", new HiveReads { HiveStar = 1 }),
        new PatchedMethod(typeof(DFTinderComponent), "TinderSailLogic", new HiveReads { Planets = 2, Next = 1 }),
        // "The hive is where the player is" and the like compare the hive's star with a host.
        new PatchedMethod(typeof(EnemyDFHiveSystem), "get_isLocal", new HiveReads { HiveStar = 1 }),
        new PatchedMethod(typeof(EnemyDFHiveSystem), "get_isViewingInStarmap", new HiveReads { HiveStar = 1 }),
        new PatchedMethod(typeof(EnemyDFHiveSystem), "AssaultingWavesDetermineAI", new HiveReads { HiveStar = 1 }),
        new PatchedMethod(typeof(CombatModuleComponent), "DiscoverSpaceEnemy", new HiveReads { HiveStar = 1 }),
        new PatchedMethod(typeof(PlayerAction_Combat), "SearchTarget", new HiveReads { HiveStar = 1 }),
        new PatchedMethod(typeof(PlayerAction_Combat), "SearchTargetManually", new HiveReads { HiveStar = 2 }),
    };

    internal static PatchedMethod WalksHives(Type type, string method, int[] firstOfReads = null, int next = 1, int systemId = 0) =>
        new(type, method, new HiveReads { FirstOf = firstOfReads?.Length ?? 1, FirstOfReads = firstOfReads, Next = next, SystemId = systemId });

    internal static void Install(Harmony harmony)
    {
        try
        {
            InstallShieldRaytests(harmony);
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError($"MultiSun: Dark Fog planet shield raytests not patched: {exception.Message}");
        }
        Install(harmony, Methods);
    }

    // Also the entry of other assemblies with sites of their own (MultiSun.Nebula): the same rewrite, the same failure log.
    internal static void Install(Harmony harmony, IEnumerable<PatchedMethod> sites)
    {
        var transpiler = new HarmonyMethod(typeof(SystemHivePatches), nameof(Transpile));
        foreach (var site in sites)
        {
            try
            {
                var method = site.Resolve() ?? throw new MissingMethodException(site.Type.Name, site.Method);
                ReadsByMethod[method] = site.Reads;
                harmony.Patch(method, transpiler: transpiler);
            }
            catch (Exception exception)
            {
                Plugin.Log.LogError($"MultiSun: Dark Fog site {site.Type.Name}.{site.Method} not patched: {exception.Message}");
            }
        }
    }

    // Planet shields are found from the star's astro id (SkillSystem.DeterminePlanetATFieldRaytestInStar): a sun's hives look
    // at the host's planets.
    private static void InstallShieldRaytests(Harmony harmony)
    {
        var prefix = new HarmonyMethod(typeof(SystemHivePatches), nameof(MapStarAstro));
        foreach (var method in AccessTools.GetDeclaredMethods(typeof(SkillSystem)).Where(m => m.Name == nameof(SkillSystem.DeterminePlanetATFieldRaytestInStar)))
            harmony.Patch(method, prefix: prefix);
    }

    private static void MapStarAstro(ref int starAstroId) => starAstroId = SystemHives.SystemAstroId(starAstroId);

    private static IEnumerable<CodeInstruction> Transpile(IEnumerable<CodeInstruction> code, MethodBase __originalMethod) =>
        HiveReadRewriter.Apply(code, __originalMethod, ReadsByMethod[__originalMethod]);
}
