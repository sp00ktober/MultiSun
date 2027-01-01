# MultiSun

Gives a star system of Dyson Sphere Program several real suns.

Titan Worlds can generate central multi-star systems. With MultiSun, a "wide" one has a real star for each member (two to
four): each sun has its own position, light, Dyson sphere and Dark Fog hives. The planets orbit the barycentre, which is
the system's host star: it holds the planets but has no light, body or sphere of its own.

- **Light.** Every sun lights the planets, the water, the atmospheres, the clouds and the models in the system from its own
  direction, with its own colour and in proportion to its brightness at that point. The brightest sun is the first.
- **Dyson spheres.** Every sun has a sphere. The ejector and silo windows get a button that picks the sun to shoot at,
  and ray receivers draw from all spheres of the system.
- **Dark Fog.** Every sun plans and holds its own hives.
- **Movement.** The suns orbit each other; sail bullets and rockets in flight follow their sun.

## Needs
- Dyson Sphere Program 0.10.35.29659 and [BepInEx](https://thunderstore.io/c/dyson-sphere-program/p/xiaoye97/BepInEx/) 5.4.17
- [Titan Worlds](https://github.com/TomSunSoya/TitanWorlds) 1.2.0
- [ShaderLoader](https://github.com/sp00ktober/ShaderLoader) 0.2.0
- Optional: [Nebula](https://github.com/NebulaModTeam/nebula) 0.9.27, see Multiplayer

## Install
With a mod manager, or put the folders `TitanWorlds`, `ShaderLoader` and `MultiSun` into `BepInEx/plugins`. The edited
shaders are made on your machine from your game's files; no game code is in this mod. The first start after a game or mod
update takes about half a minute longer while ShaderLoader builds them.

Then start a game with suns: in Titan Worlds' galaxy setup (Master mode), turn on "Wide multi-star systems" for a central
multi-star system. Titan Worlds offers the option when a mod provides the suns. Systems that are not wide stay as Titan
Worlds makes them.

## Config
`BepInEx/config/dsp.multisun.cfg`:
- `Lighting/ExtraSunShadows` (default `true`): the lights of the suns past the first cast shadows. Costs a shadow map and a
  pass over the terrain per extra sun.

## Multiplayer
Nebula is optional. `MultiSun.Nebula` loads only with it (without Nebula, BepInEx logs that it could not load:
expected). The host and every client need the same MultiSun version, Titan Worlds and the same settings; MultiSun.Nebula
compares the MultiSun versions of host and client. A client loads the spheres of every sun of its system, and rocket and
sail launches, ejector orbits and silo targets reach the other peers. Nebula's own Dark Fog code is adapted where it
names a hive's star.

## Save games
MultiSun keeps which sun each silo shoots at in a file beside the save, `<save>.dsv.msdyson` (text, one line per silo).
The game does not know the file: copy or delete it with its save. Without it every silo shoots at the first sun. A save
with wide systems made with another sun provider, or none, is refused by the Titan Worlds version this mod needs.

A file the mod cannot read is kept as `<save>.dsv.msdyson.unreadable` (with a number added if that name is taken) when the
save is written. Loading a save made with MultiSun without the mod is untested: keep a copy of a save before you add or
remove the mod.

## Known limits
- Two to four suns per system, and at most 255 stars in the galaxy including the suns (the game's limit), or up to 2048 with a mod
  that raises Titan Worlds' `StarCapacity`. Where the suns would not fit, Titan Worlds makes the systems smaller, evenly.
- The galaxy preview of the new-game screen has no suns.
- Models whose shaders ShaderLoader could not build, and that are not among the game's shaders MultiSun keeps, are lit by
  the first sun only. The extra suns light the terrain only when all its shaders were built. Details in
  [docs/lighting.md].
- In White Mode (blueprint mode) the local planet has one sun, the camera light.
- A sun without room for its hive orbits gets no hives; the log says so.
- In the starmap a sun is not clickable: hovering it selects the host.

## For developers
Needs the .NET 10 SDK, `shellcheck` and Node.js (for the lint script). The plugins target .NET Framework 4.7.2 and take the
game's reference assemblies from NuGet.
- Clone and build [Titan Worlds](https://github.com/TomSunSoya/TitanWorlds) into `../TitanWorlds` and
  [ShaderLoader](https://github.com/sp00ktober/ShaderLoader) into `../shaderloader`, or pass
  `-p:TitanWorldsDist=<folder>` and `-p:ShaderLoaderDist=<folder>`. `GameDir` is the game with BepInEx and Nebula: the Nebula
  plugin and the tests read Nebula's and the game's assemblies there. Any of the properties can also go into `Local.props`
  (git-ignored).
- `scripts/build.sh` builds the plugins. The tests of `tests/MultiSun.Tests` read the game's and Nebula's assemblies, so
  they need `GameDir`; they check the patch sites against the game's and Nebula's IL, the edit sets, and the maths.
- `scripts/lint.sh` runs the checks CI runs. `scripts/package.sh` packs the mod for Thunderstore into `dist/package`.
- `scripts/scenarios.sh` runs the multiplayer scenarios on real game instances, see [docs/scenarios.md].

| Document | What it holds |
|---|---|
| [docs/architecture.md] | Words, folders, the registry, the order within a tick |
| [docs/lighting.md] | One light per sun, layers, kept shaders, how materials are reached |
| [docs/shader-edits.md] | The edit sets and the rules for combining suns in a shader |
| [docs/dark-fog.md] | The game's hive reads that MultiSun rewrites, and those it leaves |
| [docs/scenarios.md] | The multiplayer scenarios and what they need |

## Licence
GPL-3.0, as ShaderLoader and Nebula, which MultiSun links against.

## Credits
- [Titan Worlds](https://github.com/TomSunSoya/TitanWorlds) by TomSunSoya generates the systems and moves their stars; MIT.
- [ShaderLoader](https://github.com/sp00ktober/ShaderLoader) builds the edited shaders.
- [Nebula](https://github.com/NebulaModTeam/nebula) by the Nebula team is the multiplayer mod MultiSun.Nebula extends.

[docs/lighting.md]: https://github.com/sp00ktober/MultiSun/blob/main/docs/lighting.md
[docs/scenarios.md]: https://github.com/sp00ktober/MultiSun/blob/main/docs/scenarios.md
[docs/architecture.md]: https://github.com/sp00ktober/MultiSun/blob/main/docs/architecture.md
[docs/shader-edits.md]: https://github.com/sp00ktober/MultiSun/blob/main/docs/shader-edits.md
[docs/dark-fog.md]: https://github.com/sp00ktober/MultiSun/blob/main/docs/dark-fog.md
