# Shader edits

MultiSun ships no shader code. It ships edit sets (`src/MultiSun.Edits`, listed in `EditSets.All`): ShaderLoader reads each
game shader from the player's own files, applies the edits and builds the result. The plugin registers the sets with
`Shaders.Add` in `Awake` and puts the built shaders on the game's materials ([lighting.md](lighting.md)). A shader that
cannot be built, or whose edit does not find what it expects (an `EditException`), stays the game's own.

There are 16 edit sets for 101 game shaders. In the table the folders `Forward` and `Batching` are
`VF Shaders/Forward` and `VF Shaders/Batching`; `Universe` and `VF Cloud` are folders of their own.

## Inputs
`Suns.cginc` is the prelude of every set but `multisun.chemicalglassback`: `SunCount`, `StateDot`, `StateUp` and `SunOf`.
`MAX_SUNS` is 4 (`SunPrelude.MaxSuns`). The inputs of a set are declared by `SunPrelude.Declare`: `_Global_SunCount`, `_Global_SunDirs[4]` (toward each sun, the weight in `.w`) and
`_Global_SunsetColors0` to `2`; the planet, atmosphere and cloud sets add `_SunDirs`, `_SunAtmosColors`,
`_SunriseAtmosColors` and `_LocalSunDirections`. The plugin writes them every frame (`SunInputs`). With one sun of weight 1
every rule below gives the game's own expression.

## Lit shaders: base pass and extra-light pass
Most sets edit the two forward passes of a lit shader:
- The **base pass** (`FORWARDBASE`) is lit by the game's one sun. Where it picks day or night from the sun's elevation (the
  ambient colour and its weights, the reflection's weight, the lamp's gate) the elevation becomes the highest of all suns
  (`StateUp`, rule 3 below). Its own light stays the main light's, the first sun.
- The **extra-light pass** (`FORWARDADD`, directional) is what Unity draws once for each extra light. It adds only that
  light's direct term and highlight, from its direction: no ambient, lamp or reflection probe again (they are in the base
  pass). The sunset colours are those of the light's own sun, found by its direction (`SunOf`). Unless the shader reads no
  shadow map, a variant with `SHADOWS_SCREEN` reads the screen-space shadow of that light at the pixel.

## The sun loop
The atmosphere, water and cloud shaders sum sun terms in many places, so they run the game's own pixel code once for
each sun slot (a slot past the count weighs 0) with the sun's direction and colours, and once more with the combined
values (`SunLoop`). Each term the game computes from the sun is replaced by a collector that, while gathering, takes the
sun's share and gives the game's value back, and in the last run gives the combined value. Three rules combine the suns; the
collectors are in `SunLoop.cs`, the state function is in `Suns.cginc`:
1. **Sum.** A term that adds light (lit, halo, glow, caustics, a colour component) is summed over the suns, each
   scaled by its weight (`SUM`, `SUM3`).
2. **Lerp.** The game's lerps toward a sun's colour become one lerp by the summed amounts, clamped to 1, toward the
   amount-weighted mean of the colours (`LERP`; the cloud set screens its sunset tints in its own collector instead).
3. **State.** A term that is a state, not an amount (night, ambient, sky), takes the highest over the suns of the elevation
   as that sun sees it: a dimmer sun counts as lower, by the square root of its weight, and a sun of weight 0 counts as
   straight down (`StateDot`, `StateUp`, `HIGH`).

The sets that edit the two forward passes use rule 3 only (`StateUp`), and `SunOf` for the light's sun. A set that tints
the sunset colours defines its own `SUNSET_SCREEN` before the prelude (`multisun.planet`: the theme's screen).

## Table
Edit set -> game shaders -> what the base pass does -> what the extra-light pass does. A number in brackets is a count. `PBR
Standard [A, B]` stands for the shaders `PBR Standard A` and `PBR Standard B`, and `itself` for `PBR Standard`; "as
multisun.pbr" refers to the first row. The sets that run the sun loop have one pixel stage edit instead of the two passes:
the extra column says none. The table lists every set of `EditSets.All`.

| Edit set | Shaders | Base pass | Extra-light pass |
|---|---|---|---|
| `multisun.pbr` (67) | Batching: Cargo Instancing, Path Model Instancing, Trash Instancing; Forward: Construction Drone, DF Truck Instancing, Fusion Reactor, Inserter Body, Inserter Body AlphaClip, Logistic Courier Instancing, Logistic Drone Instancing, Logistic Ship Instancing, PBR EM Ejector, PBR Energy Exchanger, PBR FieldGenerator, PBR Ray Receiver, PBR SolarPanel, Paper Airplane, Peace Statue, Rocket Instancing, Standard Biomo Particle, PBR Standard [itself, Accumulator, Battle Base, Biomo, Biomo Deco, Biomo Lotus, Black Vertex Rotate, DFBase Pit, DFGround, DFGround Formation, DFGround Tower1, DFGuardian, DFGuardian Formation, DFRaider, DFRaider Formation, DFRail, Dispenser, Emission Color By State, Fighter Ground, Fleet, Geothermal, Glass Mining Drill Mk2, Lava Biomo, Mining Drill Mk2, Monitor, Orbit Collector, Override AnimLength, Piler, Power Motor, Ruins, Storage, Strange Cube, Substation, UV Rotate, VLSilo, Vein Crystal, Vein Metal, Vein Stone, Vertex Rotate Mining Drill, Vertex Toggle, Vertex Toggle Lab, Vertex Toggle Spraycoater] (42), PBR Turret [itself, Cannon, Ground Plasma, Plasma, Signal] (5) | day/night picks (4 states) take the highest sun's elevation | extra light only, own sun's sunset colours; shadow variant |
| `multisun.pbr.noprobe` (4) | Forward: Grass Unlit, Grass Unlit Emission, PBR Standard Piler Effect, Tree leaves | as multisun.pbr, 3 states (no reflection) | as multisun.pbr |
| `multisun.pbr.mecha` (3) | Forward: PBR Standard Capsule, PBR Standard Icarus, PBR Voxel Solid | as multisun.pbr | as multisun.pbr, also no rim light, invincible glow or capsule probes |
| `multisun.pbr.belt` (2) | Batching: Belt Instancing; Forward: PBR Standard Biomo Ice | as multisun.pbr; Belt Instancing: the night gate of the emission takes the highest sun, Biomo Ice's glow stays on the first | as multisun.pbr |
| `multisun.lambert` (3) | Forward: Lambert Biomo, Lambert Biomo Heightmap, Lambert Biomo Particle | day factor and ambient pick take the highest sun; the normal's bend keeps the light's own elevation | as multisun.pbr |
| `multisun.planet` (4) | Forward: Planet Surface, Planet Surface Specular, Planet Surface Specular Color Shift, Terrain Reform | reflection takes the highest sun (`_SunDirs`); the highlight keeps the first sun's | extra light from `_WorldSpaceLightPos0`; highlight with the light's colour and shadow; theme-screened sunset colours; shadow variant |
| `multisun.atmosphere` (1) | Forward: Planet Atmosphere Effect | sun loop over `_SunDirs`: lit, dawn, halo, glow, sunrise, end lit, twilight, sky and the state terms | none |
| `multisun.glass` (3) | Forward: PBR Standard Spraycoater Water, PBR Standard Tank Vertex Toggle, PBR Voxel Glass | as multisun.pbr | as multisun.pbr, no shadow variant |
| `multisun.glass.queue` (2) | Forward: PBR Standard Glass, PBR Standard Glass Vertex Toggle | as multisun.glass, queue `Transparent-1` | as multisun.glass |
| `multisun.chemicalglass` (2) | Forward: PBR Standard Chemical Glass, PBR Standard Chemical Glass MK2 | as multisun.glass with one more state (night shell); the sphere's day and night effects read the highest sun | as multisun.glass, without the grabbed screen and the glow |
| `multisun.chemicalglassback` (1) | Forward: PBR Standard Chemical Glass Back | the game's own | every program discards |
| `multisun.gasgiant` (2) | Universe: GasGiant, GasGiant2 | the three ambient picks take the highest sun's elevation of the normal | extra light from `_WorldSpaceLightPos0`, no ambient; shadow variant |
| `multisun.cosmicmessage` (2) | Forward: PBR Standard Cosmic Message, PBR Standard Cosmic Message Pixel | the game's own | the extra light's direction, colour and sunset colours stand in for the fake light; no ambient, probes or lamp; no shadow variant |
| `multisun.atmosphere-gas` (1) | Forward: Planet Atmosphere Effect (Gas) | sun loop over `_SunDirs`: lit, dawn, halo, glow and the camera's state term | none |
| `multisun.water` (2) | Forward: VFF Water, VFF Water GI | sun loop over `_Global_SunDirs`: light, highlight, caustics; wave strength and ambient take the highest sun | none |
| `multisun.cloud` (2) | VF Cloud: Cloud Particle Type 1, Nephogram Sphere Type 1 | sun loop over `_LocalSunDirections`: sunset tints screened; ambient takes the highest sun | none |

## After a game update
An edit finds its places by what the values do (a dot product with the sun's direction, a product with a colour), not by
position, and checks how many it found. When an update changes a shader, the edit throws, the shader stays the game's and the
log of ShaderLoader says which one. ShaderLoader's `--shaderloader-dump` flag writes the decompile and the edited HLSL of
every shader to the game's `BepInEx/shaderloader-dump/` folder for inspecting; do not publish its content.

A game shader that is new, or that an edit set does not name, is lit by the first sun only unless it has no extra-light pass
or is one of the kept shaders ([lighting.md](lighting.md)).
