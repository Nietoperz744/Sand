# Sandglass

Unity 6 template for the beach sand game described in `gamedesign.txt`.

- Editor: **6000.6.12f1**, URP **17.6.0**
- Packages: URP, Input System **1.20.0**, Cinemachine **6.6.0**, uGUI/TextMeshPro
- Renderer: PC URP asset, Linear colour space, sun soft shadows
- Active input handling: **Input System Package (New)** only

## What is in the template

| Path | Content |
|---|---|
| `Assets/_Project/Scenes/Beach_Template.unity` | Flat beach: flat sand field, flat ground, water, sand-grain pile, weigh-hut box, dune ridge, player, golden-hour light, post volume |
| `Assets/_Project/Scripts/Player/PlayerControls.inputactions` | Move, Look, Scoop (hold LMB), Brush (hold RMB), Jump (Space), Sprint (Shift), Crouch, Interact, Pause (keyboard, mouse, gamepad) |
| `Assets/_Project/Scripts/Player/FirstPersonController.cs` | Walk, sprint, jump (coyote time and jump buffer), look, crouch, gravity, sand-surface grounding, smooth crouch camera, walk head bob, sprint field-of-view kick, camera dip hook |
| `Assets/_Project/Scripts/Player/PlayerScoop.cs` | Hold LMB to scoop sand into the tool in hand, hold RMB to brush, `E` to tip sand out. Aim ray finds the sand field without a collider |
| `Assets/_Project/Scripts/Player/PlayerHands.cs` | First person hand and shovel: idle sway, walk lag, keyframed scoop, tip |
| `Assets/_Project/Scripts/Player/LowPolyProps.cs` | Builds the hand, shovel shaft and blade meshes from code |
| `Assets/_Project/Scripts/Sand/Tools/SandTool.cs` | Base for any sand tool: capacity, sand amount, dig size, tip point, scoop timing, Animator triggers |
| `Assets/_Project/Scripts/Sand/Tools/SandToolFill.cs` | Draws real grains inside the tool: they rise as it fills, lag behind, and shake while you walk |
| `Assets/_Project/Scripts/Sand/Tools/HandShovelTool.cs` | The demo tool: feeds the hand and shovel animation into `SandTool` |
| `Assets/_Project/Scripts/Player/PlayerInteractor.cs` | 3 m raycast, `IInteractable`, `E` to interact |
| `Assets/_Project/Scripts/Sand/SandField.cs` | 70 m heightfield (129 x 129), scoop brush, deposit, slope relaxation, `SampleHeight` |
| `Assets/_Project/Scripts/Sand/SandPileMesh.cs` | Builds the low-poly mound mesh used as the pile core |
| `Assets/_Project/Scripts/Sand/SandGrainPile.cs` | Streams the pile grains: chunks near the camera are built from a seed and drawn, 500k grains at most per frame |
| `Assets/_Project/Scripts/Sand/SandGrainPhysics.cs` | Loose grains: thrown by scoops, poured from the shovel, kicked by feet and jumps. They fall, bounce, settle and fade |
| `Assets/_Project/Art/Shaders/GrainImpostor.shader` | Draws each grain as a camera-facing quad shaded like a small glossy ball, with a turned highlight per grain |
| `Assets/_Project/Editor/TemplateSceneBuilder.cs` | `Sandglass > Build Template Scene` rebuilds the whole greybox scene from code |

Folders for the next steps: `Art`, `Audio`, `Data`, `Prefabs`, `Settings`, and `Scripts/{Player,Sand,Finds,Economy,Progress,Orders,Factory,World,Persistence,Audio,UI}`.

## Open it

1. Open the folder in Unity Hub with editor `6000.6.12f1`.
2. Open `Assets/_Project/Scenes/Beach_Template.unity`.
3. Press Play. `WASD` walk, `Shift` run, `Space` jump, mouse look, `C` crouch.
   `Esc` unlocks the cursor, and a left click on the view locks it again. The cursor is
   held inside the view, so mouse look never stops at the window edge.

Hold `LMB` on the sand to scoop. Each scoop is one shovel animation: raise, dig, lift with sand. Holding the button keeps scooping, and the grab grows, so the eye drops more with the weight. Hold `RMB` to brush a thin layer off. `E` tips the sand out again when nothing interactable is in front of you.

The map is a flat beach: 70 x 70 m of sand, 0.8 m deep, with the sea at +Z and a low dune ridge inland.

`Sand_GrainPile` is a pile of grains. `SandGrainPile` generates them per 0.4 m chunk from a seed,
culls chunks outside the view and the 25 m range, keeps a cache of built chunks, and draws at most
500,000 grains per frame. Each grain is one camera-facing quad that the shader shades as a small
glossy ball, with its own turned highlight, warm bounce light and a dark edge, so a heap reads as
round sand and not as flat dots. A dark mound under the grains fills the gaps and carries a coarse
convex collider (126 triangles, under Unity's 255 polygon limit for convex colliders). The grains
draw in Play mode; in the Editor you see the dark mound. Raise `grainsPerCubicMeter` for more grains,
and watch `GrainsDrawn` to see the streaming work. The chunk cache costs about 80 bytes per grain,
so a larger pile uses more memory.

`LooseGrains` is a pool of 2000 single grains with simple physics. They get gravity, air drag, a
bounce with friction against the sand field and the pile, and then rest and fade. They come from
four places: a scoop throws a handful out of the hole, the shovel pours while it tips, each footstep
kicks a small spray, and a landing after a jump throws a bigger one. Raise `poolSize` for more loose
grains at once.

The sand field has no collider: `FirstPersonController` samples `SandField.SampleHeight`, and `PlayerScoop` finds the surface by walking the aim ray.

## Use your own tool model

`PlayerScoop` only talks to `SandTool`, so a shovel, a bucket, a mould or a custom scoop all work the
same way. The sand inside the tool is real grains, and the amount follows what you dig.

1. Put your model under `PlayerCamera` and scale it to the hand.
2. Add an empty child named `FillVolume` where the sand sits. Set its **scale** to the sand box
   size: X is width, Y is height, Z is depth. Its local +Y is up, and grains fill from the bottom.
3. Add `SandToolFill` to that empty. Drag the empty into **Volume**, and set **Grain Material**
   to `Assets/_Project/Art/Materials/GrainImpostor.mat`.
4. Add `SandTool` to the model. Set **Capacity** in m³, **Dig Radius** and **Dig Depth**.
   Drag the empty into **Tip Point**, and the `SandToolFill` into **Fill**.
5. If the model has an Animator, set the `Scoop` and `Tip` triggers, the clip length in
   **Scoop Duration**, and **Dig Normalized Time** where the blade touches the sand. Without an
   Animator, call `TryPlayScoop` and `PlayTip` from your own script.
6. Drag the `SandTool` into **Tool** on `PlayerScoop`, and delete the old `HandShovelTool`
   if you replace the shovel.

The demo shovel uses `HandShovelTool`: its animation is code driven by `PlayerHands`, so it
overrides the scoop, dig and tip calls instead of using Animator triggers.

To make the beach thicker or thinner, change `baseHeight` on `Sand_Beach`. To get a pile again, set `peakHeight` above 0.

## Next steps (from the design doc)

1. Buried finds, glint and surface dome.
2. Weigh-hut trigger, wallet, save/load.
3. Bucket and cart tiers on top of `PlayerScoop`.

Rebuild the greybox scene at any time with `Sandglass > Build Template Scene`. The builder deletes and recreates the scene, the volume profile and the sand mesh asset.
