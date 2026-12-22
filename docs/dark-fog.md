# Dark Fog

Every sun has its own hives. The game assumes that a star is a system: the hives of a star are the hives of the system, the
planets they attack are the star's, a player's local star is the star of the hives near them. In a system with suns the hive's
star is a sun, which has no planets, while the player's star and the planets' star are the host. This page lists what
MultiSun does about it and which places of the game it leaves alone, as a checklist after a game update.

## What MultiSun does
- **Planning** (`HivePlanning`, `HiveOrbitPlanner`, `HiveTraits`, `NativeTraits`): once per generated galaxy, when the
  registry is filled and before the game spawns hives, every sun gets its hive traits, counts and orbits. The primary takes
  the host's own traits, recorded before Titan Worlds zeroes a wide host's counts (`NativeTraits`); the other suns keep
  theirs. Counts stay within the eight orbit slots. The orbits are drawn from the sun's seed, between the sun's largest
  possible sphere and the room Titan Worlds leaves it, from the game's radii table when it offers eight of them, else evenly
  spaced; a sun without room gets no hives and the log says so. Planning that fails gives no sun any hive.
- **Orbits around a moving sun** (`OrbitMotion`, `OrbitPatches`): the game assumes a fixed centre, so the pose of a hive
  (`AstroOrbitData.PredictPose`) and the velocity of what a hive orbit carries (relays, carriers, tinders) add the sun's
  step.
- **Reads of "the hive's star"** (`SystemHives`, `SystemHivePatches`, `HiveReadRewriter`): the methods below are transpiled.
  The table `SystemHivePatches.Methods` says for each how many reads of which kind it rewrites, and the patch fails when the
  game's method has another number.

## Edit kinds
walk = `dfHives[star]` and the sibling loop follow the system's suns; planets = the host's planets; star = the hive's star
read as the system's host; id = the hive's star id is the system's id.

## Handled

- ACH_HiveNearPlanet.OnGameTick, ACH_SpaceAttackInTime.OnGameTick, ADV_DFEliminated.OnGameTick: achievements on the hives of the player's planet, the birth star and the local star. Walk.
- BGMController.DeterminePlayList, UpdateCombatLogic: combat music near the local star's hives. Walk.
- GD_SpaceHiveCheck.Determine, GoalTools.GetLocalStarSpaceHiveThreat, GuideMissionStandardMode.OnPlanetFactoryLoad: goals and the guide mission on the local system's hives. Walk.
- UIDarkFogMonitor.OrganizeTargetList (two walks), UrgentValue (five reads): the monitor lists the whole system's hives, and a sun's hive ranks as local. Walk, star.
- Kill statistics (CombatStat.HandleZeroHp): a sun's kills count under its system (mapped by the kill-statistics patch).
- UIDarkFogAssaultTip.Determine, UIStarmap.UpdateCursorView: a sun's assault is a local one, and sailing to its hive is in the local system. Star.
- SpaceSector.SetForNewGame (`SeedPatches`): the first 100 stars get initial hives; a sun counts by its host's index, so suns of a big galaxy are seeded as planned.
- PlayerAction_Combat.ActivateNearbyEnemyHive: wakes the local system's hives. Walk.
- PlayerAction_Combat.SearchTarget, SearchTargetManually: skip enemies of other stars than the local one. Star.
- CombatModuleComponent.DiscoverSpaceEnemy: same test for combat modules. Star.
- PlayerMove_Sail.get_targetAtten: sail slowdown near the local system's hives. Walk.
- DFCarrierRenderer.Update, DFCarrierUIRenderer.Update: carriers and their markers of the local system. Walk.
- SectorModel.UpdateHiveRenderers, EnemyFormDetermineInsts, UpdateEnemyFormationHives (space and starmap): hive models and formations of the local or viewed system. Walk.
- SpaceColliderLogic.RaycastAllEnemyUnitsAndForms: ray tests against the local system's hives (the all-stars loop stays). Walk.
- UIMarkerDesc.Refresh, UISpaceGuide._OnLateUpdate, UIZS_RadarMap._OnLateUpdate, UIZS_HUD.RefreshInfo (the two local-star loops), UIStarmap.SetViewStar (and its hive count, which sizes the UIs it fills from the walk), SetHivePreviewInStar, MouseHoverCheck (the two view-star loops): markers, radar, HUD, starmap of the viewed system. Walk.
- FleetComponent.ActiveEnemyUnits_Space: craft wake the hives around them, by the craft's astro parent (a sun or the host). Walk.
- SkillSystem.MissileSearchSpaceTarget: missiles search the hives of the target's star. Walk.
- GeneralShieldBurst.DoRangeDamage, Recalculate; GeneralCannonade.TickSkillLogic: area skills on the local or target star's hives. Walk.
- DefenseSystem.UpdateMatchSpaceEnemies: planet defense matches hives of its planet's system. Walk, id.
- DFSDynamicHashSystem.GameTick, SetDataCapacity: space-defense hash of the planet's system. Walk, id.
- Bomb_EMCapsule, Bomb_Explosive, Bomb_Liquid.TickSkillLogic: bombs hit the hives of the nearest star's system. Walk, id.
- EnemyDFGroundSystem.KeyTickLogic, NotifyBaseRemoving: ground bases and the hives of their planet's system. Walk.
- EnemyDFHiveSystem.get_firstSibling, get_siblingCount, CheckRelayCoLandingCondition (both): siblings are the hives that share planets, so the system's. Walk.
- DFTinderComponent.TinderSailLogic: warning and realize check on the target hive's planets (the host's), sibling realize check. Planets, walk.
- EnemyDFHiveSystem.CreateNativeRelays: relays and bases on the host's planets at generation; birth system by host id. Planets, id.
- EnemyDFHiveSystem.DetermineRelayDemand: relay demand from the host's planets and markers. Planets, walk.
- EnemyDFHiveSystem.DecisionAI (planet part): threat from the host's planets. Planets.
- DFRelayComponent.SearchTargetPlaceProcess: relay picks a landing planet among the host's. Planets.
- DFRelayComponent.ValidateTargetedMarker: marker planet must be in the hive's system. Star.
- EnemyDFHiveSystem.get_isLocal, get_isViewingInStarmap, AssaultingWavesDetermineAI: the hive is local, viewed or assaulting when its system is. Star.
- SkillSystem.DeterminePlanetATFieldRaytestInStar (both): a sun's astro id maps to the host's, so planet shields of the host are tested.
- AstroOrbitData.PredictPose at EnemyDFHiveSystem.SetForNewCreate and GameTickLogic: next position measured from the sun's next position.
- AstroOrbitData.GetVelocityAtPoint at DFRelayComponent.RelaySailLogic, CarrierSailLogic and DFTinderComponent.TinderSailLogic: adds the sun's step for things in universe coordinates.

## Deliberately unchanged

- EnemyDFHiveSystem.Init, SetForNewCreate (other than the pose), SetupTRandom, Import, GameTickLogic: the hive's own sun is the right star.
- EnemyDFHiveSystem.SensorLogic, UpdateHatred, UnderAttack, ActivateUnit, HatredAstroSanityCheck, KeyTickLogic, InterLearningExp, DetermineRealizeCondition: shell maths, seeds and astro frames around the hive's own sun.
- DFSTurretComponent.SearchTarget, Shoot_Laser, TargetIsInRange; EnemyUnitComponent shell maths (SensorLogic_Space part, SeekToHive_Space, Engage and Orbit behaviours): around the hive's sun, which is where the shell is.
- DysonSphere.get_energyDFHivesDebuffCoef, ADV_DysonSphereEnergy.OnGameTick, EnemyDFHiveSystem.DecisionAI (sphere part): the sphere of a sun and the hives of that sun, which is native.
- SpaceSector.GameTick, Export, Import, Free, BeginSave, EndSave, QueryHiveCountInStar, QueryNewHiveOrbit, TryCreateNewHive, RemoveHive, OnDFTruce, OnDFAggressivenessChanged, AddHiveThreat: loops over all stars and per-star hive creation; each sun is a star with its own slots, so new hives and saves work per sun.
- SpaceSector.AddHivePlanetHatred: called by the silo; the hatred target is the silo's.
- EnemyDFHiveSystem.InterLearningFromOtherSystem, InterLearningFromLocalSystem: learning between stars and siblings; the suns of one system count as stars at distance zero.
- DFTinderComponent.GenerateSortedStarIndices, PrepareDispatchLogic, DFSCoreComponent.GetTargetTinderYieldRatio: loops over all stars; a sun is a candidate star for a new hive.
- EnemyUnitComponent and DFRelayComponent planet avoidance loops (`astroId .. astroId + planetCount` with the hive's sun): a sun has no planets, so the host's planets are not avoided by Dark Fog craft on the way.
- UnitComponent.SensorLogic_Space, UnitComponent.DetermineCraftAstroId, FleetComponent.DetermineCraftAstroId: craft near a sun take the sun as astro parent and sense only enemies parented to the same star.
- UIEnemyBriefInfo, EnemyBriefInfo, UIDarkFogMonitorEntry, Test* and CSE_* debug and cutscene code: names and seeds of the hive's own sun.
- ACH_RelayKilledOnTheWay, BeaconComponent, PlayerNavigation, UISailIndicator, UISpaceGuideEntry, SpaceLaserOneShot, TurretComponent, UnitComponent engage behaviours: reach hives by astro id, not by star.

## Nebula

Nebula's copies and uses of the same reads, rewritten by `src/MultiSun.Nebula/NebulaSites.cs` through the same installer (`SystemHivePatches.Install(harmony, sites)`) and checked against Nebula's IL in `tests/MultiSun.Tests/Nebula`. Nebula keeps each player's local star id (a host) in `Combat.Players[].starId`, `ActivedStars` and the server's `LocalStarId`, so "the hive's star id" must be the system's id. Edit kinds as above.

### Handled

- PlayerAction_Combat_Patch.ActivateNearbyEnemyHive: a client wakes the hives near it in the local system's hives. Walk.
- FactoryLoadRequestProcessor.OnPlanetFactoryLoad: the host realizes the planet bases of every hive of the planet's system before sending the factory. Walk.
- PlayerUpdateLocalStarIdProcessor.ProcessPacket: the host realizes the hives of the system a player arrives in. Walk.
- DFRelayLeaveBaseProcessor.ProcessPacket: relays of all hives of the system drop the left base (the first hive from the game's `firstSibling`). Walk (next).
- EnemyDFHiveSystem_Patch.SensorLogic_Prefix: hatred towards the players of the hive's system. Id.
- DFSTurretComponent_Patch.TargetIsInRange_Prefix, SearchTarget: turrets target the players of the hive's system. Id.
- EnemyUnitComponent_Patch.PlayerSearchLogic: units find the players in space in the hive's system. Id.
- EnemyDFHiveSystem_Transpiler.LaunchCondition: a lancer assault goes for a player on a planet of the hive's system. Id.
- EnemyManager.BroadcastHiveStatusPackets: hive status goes to the players of the hive's system. Id.
- DFTinderComponent_Patch.DispatchFromHive_Prefix: "seed sent out" message when the target hive's system has a factory. Planets.

### Deliberately unchanged

- The shell maths in EnemyDFHiveSystem_Patch.SensorLogic_Prefix, DFSTurretComponent_Patch, EnemyUnitComponent_Patch (`hive.starData.uPosition`, `.astroId`): around the hive's own sun, where the shell is.
- EnemyDFHiveSystem_Patch.UnderAttack_Prefix, AssaultingWavesDetermineAI_Prefix, ActiveAllUnit_Prefix, DFSActivateUnitProcessor (`starData.seed`): the hive's own sun.
- DFSKillEnemyProcessor (`RegisterStarKillStat(hive.starData.id)`): kill statistics are per star, each sun an entry as in the game.
- DFHiveCreateNewHiveProcessor: creates the hive at the star the host names, a sun.
- EnemyDFGroundSystem_Patch, DFGBaseComponent_Patch, DFGRemoveBasePitProcessor, DFGActivateBaseProcessor and the other `planet.star.id` senders: a planet's star is the host, the id players carry.
- MechaBombProcessor (`SendPacketToStarExclude(packet, NearStarId)`): sends an astro id where a star id is meant, with or without suns; not touched.
