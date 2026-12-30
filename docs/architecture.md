# Architecture

## Words
| Word | Means | Not |
|---|---|---|
| star | any `StarData` | |
| host | the generated star that owns the planets: the empty barycentre | the Nebula server |
| sun | a star appended to the galaxy, with its own light, sphere and hives | "member" (only at the Titan Worlds border) |
| system | a `SunSystem`: a host and its suns | |
| primary | `system.Suns[0]` | "main", "first" |
| slot | a sun's position in `system.Suns` | an `AstroData`, a light, a hive orbit |
| astro | an `AstroData` entry | "slot" |
| view | a `SunView`: a sun as seen from a point; views are sorted by brightness, so their index is not a slot | |
| flux, weight | luminosity / distance^2 (distance in AU); flux relative to the brightest sun at that point | |
| edited shader, kept shader | built by ShaderLoader from our edit set; the game's own, pinned by identity | |
| extra light, extra sun | any sun past the brightest, and its light | |
| orbit code | `slot * 32 + orbit` in an ejector's orbit fields | |
| server | the Nebula peer that simulates | |

## The projects
| Project | Holds |
|---|---|
| `src/MultiSun` | The plugin (`dsp.multisun`): the features below. Hard-depends on Titan Worlds and ShaderLoader, softly on Nebula. |
| `src/MultiSun.Edits` | The edit sets of the game's shaders and `Suns.cginc`. No UnityEngine: ShaderLoader's tools can run it outside the game. |
| `src/MultiSun.Nebula` | A plugin of its own (`dsp.multisun.nebula`) that depends on Nebula, so the core loads without it. |
| `src/MultiSun.NebulaProbe` | Test only, not in the package: what the Nebula scenarios ask of a peer. |

Folders of `src/MultiSun`:
| Folder | Does |
|---|---|
| `Suns` | The registry (`SunRegistry`), `SunSystem`, `SunViews` (the one function from a point to the suns as seen from it), `ISunSource` (where the suns come from), `HostReads` (what a sun lacks and its host has). |
| `Stars` | Appends the suns to `galaxy.stars` after Titan Worlds' generation, moves them every tick, and fixes what treats a star as a system: starmap, nearest star, statistics pools, the star simulators. `TitanSunSource` is the `ISunSource` over Titan Worlds' wide systems. |
| `Lighting` | One light per sun, the shader inputs, which models the extra suns light. See [lighting.md](lighting.md). |
| `Dyson` | A sphere per sun; ejectors, silos, ray receivers, bullets and the windows. |
| `DarkFog` | Hives per sun and the game's "the hive's star is the system" reads. See [dark-fog.md](dark-fog.md). |

## The registry
`SunRegistry` is the one place that knows which suns form a system. `Stars` fills it on the main thread while a galaxy is
generated or loaded (Titan Worlds calls `TitanSunProvider` at the end of its `CreateGalaxy`); everything else only reads it, worker threads
included. `SunRegistry.Filled` is raised once the suns are in `galaxy.stars`, still inside `CreateGalaxy`: features that
plan per sun (the hives) do it there, before the game builds anything from the stars. The registry holds a galaxy only
until `GalaxyData.Free`, and only for the galaxy it was filled for: the new-game preview galaxy gets no suns and the star
ids of preview and menu galaxies repeat. `SunRegistry.Released` is raised when the registry drops its galaxy (the game ends),
after it is emptied and never for another galaxy; what keeps game objects of the galaxy forgets them there (the lighting does).

A system has two to four suns (`SunRegistry.MaxSuns`, the same number as Titan Worlds' `MasterDesign.MaxStars`). The suns
get the galaxy indices after the generated stars, systems in the order of their host ids, the same on every run and every
peer. The astro table is grown to match. At most Titan Worlds' `StarCapacity.MaxStars` stars fit: 255 (the game's pose
buffers end at astro id 25599) unless another mod raises it. Titan Worlds makes the systems of a new galaxy smaller until
they fit; an append that needs more all the same fails the generation, as does any other append failure.

A sun is a star with no planets. Where the game reads the planets, the planet count or the id of "the star" of a hive or a
sphere, the read goes to the host (`HostReads`, `SunRegistry.HostOf`). Where it reads a star's position, the sun's own is
right.

## Positions and the order within a tick
`ISunSource.Positions(host, tick, positions)` is a pure function of the tick, so every peer agrees and nothing about the
suns is saved or sent. Within `GalaxyData.GameTick` of the game's logic frame:
1. `SunMotion.Update` (`Stars`) writes each sun's position for the tick and for tick + 1 into `uPosition` and the astro
   slot (the game's velocity is the difference).
2. `BulletPatches.Tick` (`Dyson`, low priority, so after step 1) moves the in-flight sail bullets' end points and the
   rockets near a sphere by what their sun moved.
3. The game's other per-tick code reads the new positions. `SunViews.Get` is a pure function of them.

Each frame, `LightingUpdate` writes the shader inputs and the lights just before the main camera culls
(`Camera.onPreCull`).

## Patching
Patches are Harmony patches, grouped in classes by what they patch. `PatchInstaller` applies the classes one by one: a class
that a changed game breaks is logged and the others keep working. Each transpiler counts the sites it rewrote
(`TranspilerHelpers.RequireCount`), so a changed game fails at patch time and not as wrong behaviour. The Dark Fog and
Nebula sites are a table of game methods with the number of reads rewritten in each (`SystemHivePatches.Methods`,
`NebulaSites.Methods`); the tests check every entry against the game's and Nebula's IL.

`TestOverrides` holds the few hooks that test plugins with friend access set; nothing sets them in a normal game.

## Nebula
`MultiSun.Nebula` registers its packets with Nebula and adds only what Nebula does not carry:
- `SphereLoading`: a client asks for the spheres of every sun of its system, one at a time (Nebula has one request in
  flight), and keeps them when it unloads other spheres.
- `SphereTick`: the host sends its tick ahead of each sun's sphere, so that the client can move the imported bullet ends
  and rockets by what the sun moved since (`BulletPatches.Reanchor`).
- `LaunchPatches`, `LaunchIds`: Nebula keys a launched projectile by its planet id, whose star is the sphere's star. A sun's
  launches carry the sun's id with the host planet's number, and the receiving peer maps it back to the host planet.
- `SiloSync`: silo targets, a store of the core that is not in the data Nebula sends a joining client, travel as
  `SiloTargetPacket` (a client asks the host for all of them when its star loads).
- `OrbitSync`: the ejector's orbit packet carries the orbit code, which holds the sun.
- `EnergyRestore`: Nebula restores the energy request of the local star's sphere on a client; here every sphere of the
  system is recorded and restored.
- `NebulaSites`: Nebula's own copies of the Dark Fog reads, see [dark-fog.md](dark-fog.md).
- `Versions`: host and client must have the same MultiSun version and the same protocol revision (raise
  `Versions.Protocol` when a packet or a rule changes).

Nebula's types are looked up by name, so that a rename fails loudly at start.
