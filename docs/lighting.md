# Lighting

The game lights the world with one directional light, the local star's. MultiSun keeps that light as the main one and adds
a light per extra sun. The shaders that read "the sun" are edited so that they take every sun into account
([shader-edits.md](shader-edits.md)). All of it follows from `SunViews`: the suns as seen from a point, brightest first,
each with its direction and its weight (its flux relative to the brightest sun's, so the first has 1).

## Lights
`SunLights` runs every frame for the local system (`LightingUpdate`, before the main camera culls).
- The game's light of the local star stays the main light: it is enabled by the game, casts the screen-space shadow, has
  its bias and feeds the sun shaft. It is turned toward sun 0 and takes sun 0's colour and intensity.
- Every other sun with a weight above 0.001 gets a directional light of ours (`MultiSun sun N`): the colour and intensity
  of its star's own light, the intensity scaled by the weight. At most three, as at most four suns fit.
- While an extra light is on, `RenderSettings.sun` is the main light, and the pixel light count is at least the number of
  lit suns. Both are put back when no extra light is on.
- Shadows of an extra light follow the game's rule for the main one (`PostEffectController.shadowMode`: on, off, or by the
  sun's elevation at the camera, fading in near the terminator) and the config switch `Lighting/ExtraSunShadows`.
- White Mode (blueprint mode): our lights are off and the local planet has one sun, the camera light.
- When the game ends (`SunRegistry.Released`), our lights go off, the sun setting goes back as the game had it, and the
  lighting forgets the game objects it cached.

## Layers
A light lights only the layers in its culling mask. The extra lights never light layer 0, where a model stays when one of
its shaders would draw an extra light wrongly. They light:
- **Layer 3**: models whose shaders all handle an extra light. The main camera and the camera light have layer 3 in their
  masks; the main light has it too.
- **Layer 9**, once every shader of the terrain is edited: the planet's surface, the reform and the gas giants (the
  game draws them there).

A model goes to layer 3 by one rule, `ModelLayer`. Every shader of its materials is one of
- *edited*: ShaderLoader built it from our edit set and the material has it;
- *kept*: a game shader whose extra-light pass already adds only that light from its own direction (13 shaders, see
  below), and whose identity is the pinned one;
- *unlit*: it has no `ForwardAdd` pass, so no extra light draws it;
- *unfixed*: it has a `ForwardAdd` pass that would draw an extra light wrongly (a game shader that is not edited and not
  kept, or one that is, but whose identity changed).

A model with any unfixed material stays on layer 0 (lit by the first sun only). Otherwise, if at least one material is
edited or kept, it goes to layer 3. Unlit materials do not hold a model back.

## Kept shaders
`KeptShaders` lists the game's shaders that need no edit, by name with an identity: the first 16 hex digits of a SHA-256
over the shader's interface as the game reads it: its name, queue and LOD, every property (name, type, flags, default),
each pass's light mode and the keywords it declares. A game update that renames or retypes an input, or reshapes the
passes, changes the identity, and the shader is no longer kept (a warning with the new identity is logged and the models
stay on layer 0). A change inside a shader's program that leaves all of this alone does not show; that loses only the
update's visual change and cannot break the inputs MultiSun writes.

## How the materials and layers are reached
Models and materials are made in several ways; each has its own hook.
| What | Hook |
|---|---|
| The game's loaded materials (the models' prototypes) | `VFPreload.SaveMaterial` and `SaveMaterials` swap the shader as the game keeps the material. |
| The materials the planets and containers copy from (surface and reform prototypes, cargo, trash) | `VFPreload.InvokeOnLoad`, before the copies are made. |
| Instanced models (factory, vegetation, inserters, labs, blueprints) | `ObjectRenderer.Init`: the model's batches move to the layer `ModelLayer` decides, all LODs together. |
| Draws that call `Graphics.DrawMeshInstancedIndirect` themselves (belts, paths, cargo, trash, drones, ships, couriers, rockets) | Each draw call is replaced by one that moves a draw on layer 0 to layer 3 when its material qualifies. Rockets drawn in the star and Dyson maps keep their layers. |
| The mecha, the space capsule and the doodads (Daedalus, the moons, the echo) | These are GameObjects: the shaders are swapped as they are made and `RendererPlacement` moves renderers to layer 3 by the same rule. A renderer with a collider or rigid body stays (physics sees the layer); a plain mesh is drawn again by a child on layer 3 and switched off. The mecha editor's model keeps the game's layer. |
| The break effects (particle systems) | `VFEffectEmitter.Init`: swapped; an effect whose renderers are all lit moves to layer 3. |
| Dark Fog formations and trucks | `EnemyFormationRenderer.Init` and `EnemyDFGroundRenderer.RenderTruck`: the layer of their materials. |
| The planet's own materials (surface, reform, atmosphere, ocean, clouds) | Swapped where the hooks above reach them; one they missed is swapped in the frame and a warning says how many. |

The shaders swap only for materials the game's shaders are on: `ShaderSwap.Replacement` answers the edited shader for a game
shader, or nothing when ShaderLoader could not build it (it stays the game's).

## Shader inputs
`SunInputs` writes the inputs the edited shaders read (the arrays hold four entries; unused ones weigh 0):
- globals: `_Global_SunCount`, `_Global_SunDirs` (direction in xyz, weight in w, as seen from the local planet or the
  player) and `_Global_SunsetColors0` to `2`;
- per planet material (surface, reform, atmosphere): `_SunDirs`, with the atmosphere's `_SunAtmosColors` and
  `_SunriseAtmosColors`;
- cloud materials: `_LocalSunDirections`, in the frame of the planet's rotation.
Sun 0 is also written into the game's single-sun inputs (`_Global_SunDir`, `_Global_SunsetColor0` to `2`, `_SunDir`, the
atmosphere's `_Color4` and `_Sky4`, the clouds' `_LocalSunDirection`), so that a shader that is not edited sees it. The
colour of each sun comes from its star simulator as the game sets it for the local star.

## Pseudo-sun
The space shaders read one point sun (`_Global_SunLightRPos`, from `SectorModel.CalcGlobalSunLight`). In a system with suns
the local star is the empty host, so near it the pseudo-sun stands at the sun that is brightest at the player, and the
far blend leaves the host out. Other stars keep the game's result.

## Wiki light
The wiki lights its model with its own directional light and white sunset colours, but the edited shaders read sun 0 from
the globals of the real planet. While the wiki renders (`UIIllustrationImage.Render`) sun 0 is the wiki's light and the only
sun; the globals are put back afterwards, also when the render throws.

## Two glass shaders one queue earlier
The edit set `multisun.glass.queue` gives `PBR Standard Glass` and `PBR Standard Glass Vertex Toggle` the queue
`Transparent-1`: they then keep their draw order against the glass shaders that tie with them (the other glass edit sets
leave the game's queue).
