# Scenarios

Multiplayer scenarios of MultiSun, run on real game instances (a host and "client A") by Nebula's scenario runner. They are
Reqnroll features on MSTest in `tests/MultiSun.Scenarios`; the steps that start games, save, join and take screenshots
come from Nebula's `NebulaScenarios`, those that read MultiSun's state are in `Steps/`.

| Scenario | World | Checks |
|---|---|---|
| MS01 | The menu's default game | A client joins a default Titan Worlds game; the peers agree and none logged an error. A baseline without wide systems. |
| MS02 | `central-binary`: a compact two-star system (no wide systems), Dark Fog | The host plays, saves and hosts the save; a client joins; both open the starmap. Every peer generated the same Titan Worlds galaxy, the peers agree, no errors. |
| MS03 | `central-binary`, Dark Fog | The host starts the game from Titan Worlds' panel inside Nebula's lobby; the start succeeded and a client joins. Same galaxy on every peer. |
| MS04 | `wide-binary`: two suns, Dark Fog | Spheres, hives, launches, ejector orbits and silo targets of every sun on both peers (below). |
| MS05 | `triple-wide`: three suns, Dark Fog of density 3 | Spheres, launchers and hives of a three-sun system (below). |
| MS06 | `quad-wide`: four suns, a neutron star and a black hole among them, Dark Fog of density 3 | The long one: ten minutes with launchers for every sun, then the client leaves, the host saves and hosts that save, and the client comes back. Spheres, hives and targets agree before and after. |

MS01 to MS03 run with MultiSun and MultiSun.Nebula loaded in a game where MultiSun adds no suns, and check that joining a
Titan Worlds game still works. MS04 to MS06 are about the suns.

## MS04
The host plays a new game with two suns, rigs a sphere with sails for every sun of the birth system, builds a loaded ejector
and a loaded silo on two planets (the home planet and another one) with the test power on, aims them at sun 1, saves and
hosts the save. It launches a sail to sun 1 every few seconds, so that some are in flight whenever client A joins. The scenario
checks, on both peers:
- the host's sails to sun 1 that were in flight at the join end within 1 unit of the client's;
- every peer has two suns, each with a sphere, and hives on some; the peers' reports agree on spheres, hives, silos and
  ejectors; each sun is within 200 units of where the kinematics put it at the peer's tick;
- real ejector and silo ticks on a planet the client never loads reach it as launches: rockets in flight to sun 1 on
  both peers;
- sails the host launches after the join reach the client;
- sail bullets launched to sun 1 end on its orbit, within 12 percent of the orbit's radius (the game scatters each launch)
  and are drawn where they end; the sails of an ordinary star's sphere end on its orbit on the host;
- after the join, an ejector orbit and a silo target set through each peer's own window or button on the home planet reach
  the other peer: the host sees the client's ejector orbit (orbit code 2 for sun 0) and silo target (sun 1), and the client
  sees the host's later change (orbit code 34 for sun 1 orbit 2, and no silo entry for slot 0);
- no peer logged an error.

## MS05
The host plays a new game with three suns and Dark Fog of density 3 (every sun gets hives), designs the sphere of every sun,
builds a loaded ejector and silo for every sun, saves and hosts. After the join every peer opens the starmap and takes a
screenshot. Then every peer's spheres have the same shape (nodes, frames and shells), every sun has hives, and the peers'
reports agree.

## What they need
- Nebula's scenario runner with the `AskMod` command and `DSP_TEST_PLUGINS`: a Nebula pull request that is not merged yet
  (the section "Scenarios of other mods" of the README of its `NebulaScenarios`). A Nebula checkout with it, built, and its
  `launcher.json`, which starts the game instances.
- The game with BepInEx and Nebula, built Titan Worlds and ShaderLoader. The scenarios use the Titan Worlds version MultiSun
  needs (see the README).
- Real game instances: a scenario waits up to six minutes for a game to load. The runner starts them one at a time.

## Run
Set, as environment variables or in `Local.props` (the names are those of `Directory.Build.props`):

| Name | Is |
|---|---|
| `GameDir` | The game, with BepInEx and Nebula |
| `TitanWorldsDist`, `ShaderLoaderDist` | The plugin folders of Titan Worlds and ShaderLoader |
| `NebulaScenariosDir` | The `NebulaScenarios` folder of the Nebula checkout |
| `NebulaDir`, `NebulaApiDir` | Optional: Nebula's plugin folders, by default under `GameDir` |

```
scripts/scenarios.sh
scripts/scenarios.sh --filter "Name~MS04"
```
The script builds `MultiSun.NebulaProbe` (which builds MultiSun, its edits and its Nebula plugin), copies the four
assemblies into `runs/scenarios/MultiSun`, sets `DSP_TEST_PLUGINS` to Titan Worlds, ShaderLoader and that folder, and runs
`dotnet test tests/MultiSun.Scenarios`; its arguments go to `dotnet test`. It works on macOS and Linux. On Windows build the
probe, set `DSP_TEST_PLUGINS` with `;` between the folders and run `dotnet test` yourself.

`MultiSun.slnx` does not hold the scenarios project: it needs a Nebula checkout, which `scripts/build.sh` and `scripts/lint.sh`
do not have. Build and run it with `scripts/scenarios.sh`, or `dotnet test tests/MultiSun.Scenarios` with `NebulaScenariosDir` set.

`StepBindingTests` (every step of the features has exactly one definition) and `ReportTests` need no game.

## The probe
`MultiSun.NebulaProbe` is a plugin for tests; it is not in the package. The runner calls `Probe.Run(verb, args)` of it with
`AskMod`, and it does nothing unless called.

| Verb | Does |
|---|---|
| `report`, `shape`, `suns` | The birth system's suns, spheres, hives, silo targets and ejector orbits, one line per fact in a fixed order; the shape of the spheres; the number of suns |
| `rig`, `design SLOT` | Fills a sphere with sails for each sun; designs the sphere of a sun |
| `launch SLOT ORBIT COUNT`, `plain COUNT` | Launches sails from another planet to a sun's orbit; to an ordinary star's sphere |
| `power` | Switches the test power on: ejectors, silos, assemblers and inserters run at full power without a network |
| `build ejector\|silo EAST`, `silo PLANET SILO SLOT`, `ejector EJECTOR SLOT ORBIT` | Builds a loaded ejector or silo east of the player; sets a silo's sun or an ejector's sun and orbit |
| `start darkfog\|peace DENSITY PROFILE`, `lobby ...`, `generation` | Starts a Titan Worlds game from a profile as its new-game panel does (from the menu, or in Nebula's lobby); reports what Titan Worlds generated |

It also keeps the achievement and milestone popups off the screenshots once it is in use.
