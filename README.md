# Sandglass

Unity 6 template for the beach sand game described in `gamedesign.txt`.

- Editor: **6000.6.12f1**, URP **17.6.0**
- Packages: URP, Input System **1.20.0**, Cinemachine **6.6.0**, uGUI/TextMeshPro
- Renderer: PC URP asset, Linear colour space, sun soft shadows
- Active input handling: **Input System Package (New)** only

## Contents

- [Project overview](#project-overview)
- [Requirements and setup](#requirements-and-setup)
- [Controls](#controls)
- [Gameplay tips](#gameplay-tips)
- [Custom content workflow](#custom-content-workflow)
- [Save data and troubleshooting](#save-data-and-troubleshooting)

## What is in the template

| Path | Content |
|---|---|
| `Assets/_Project/Scenes/Beach_Template.unity` | Flat beach: flat sand field, flat ground, water, sand-grain pile, weigh-hut box, dune ridge, player, golden-hour light, post volume |
| `Assets/_Project/Scripts/Player/PlayerControls.inputactions` | Move, Look, Scoop (hold LMB), Brush (hold RMB), Jump (Space), Sprint (Shift), Crouch, Interact, Pause (keyboard, mouse, gamepad) |
| `Assets/_Project/Scripts/Player/FirstPersonController.cs` | Walk, sprint, jump (coyote time and jump buffer), look, crouch, gravity, sand-surface grounding, smooth crouch camera, walk head bob, sprint field-of-view kick, camera dip hook |
| `Assets/_Project/Scripts/Player/PlayerScoop.cs` | Hold LMB to scoop sand into the tool in hand, hold RMB to brush, `E` to tip sand out. Aim ray finds the sand field without a collider |
| `Assets/_Project/Scripts/Player/FindDetector.cs` | `Q` sends a short directional pulse toward the nearest uncollected buried find |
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
| `Assets/_Project/Scripts/Game/BeachGame.cs` | Starts the beach game at Play time: builds the stand, finds, rack, noticeboard, furnace and hut if the scene does not have them |
| `Assets/_Project/Scripts/Game/GameMeshes.cs` | Runtime low-poly meshes and materials for the new props |
| `Assets/_Project/Scripts/Finds/SandFindField.cs` | 26 buried finds, a small dome over each, a glint near the surface, and the chip rule for careless digging |
| `Assets/_Project/Scripts/Progress/StratumLadder.cs` | Four sand layers with a colour, a depth band, a find table and one story line each |
| `Assets/_Project/Scripts/Progress/ToolLadder.cs` | Tool tiers: hand shovel, wide blade, long handled scoop. Buys at the rack |
| `Assets/_Project/Scripts/Economy/Wallet.cs` | The only money: coins, glass, earnings |
| `Assets/_Project/Scripts/Economy/CoinBurst.cs` | Coins that jump out of the counter and spin |
| `Assets/_Project/Scripts/Economy/WeighHutStation.cs` | Counter upgrade scale and the tailings bin that gives sand back |
| `Assets/_Project/Scripts/Orders/OrderBoard.cs` | One town order at a time, paid at the noticeboard |
| `Assets/_Project/Scripts/Factory/SandFurnace.cs` | Feed sand, get glass ingots. Slow, warm, glowing |
| `Assets/_Project/Scripts/Persistence/SaveSystem.cs` | Versioned JSON save of heights, finds, money, tiers and orders |
| `Assets/_Project/Scripts/UI/GameHud.cs` | Coins, sand, crosshair, prompt, find toast and story line |
| `Assets/_Project/Scripts/World/BeachMood.cs` | Golden hour, morning haze, blue hour, plus the sand tint by stratum |
| `Assets/_Project/Scripts/Audio/BeachAudio.cs` | Generated surf and wind loops, no audio files, with a mute toggle |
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
**Only the pile can be dug.** The sand field carries the pile's shape, the flat beach is locked,
and the grains follow the dug surface, so a scoop changes the heap itself.

## Tweak the dig

| What | Where |
|---|---|
| Pile size | `Sand_GrainPile` > **Radius** and **Height** (restart Play after a change) |
| Scoop reach | `PlayerScoop` > **Reach** (4.4 m) |
| Dig area | Taken from the pile radius at Play time. `SandField` > **Dig Radius** shows it |
| Grab size | `SandTool` > **Dig Radius** and **Dig Depth**, or the tool tier at the rack |
| Brush | `PlayerScoop` > **Brush Radius** and **Brush Rate** |
| Grain count | `Sand_GrainPile` > **Grains Per Cubic Meter** |

The save format is version 3. New saves record the height range used by the active sand field,
so taller or thicker custom piles keep their shape after loading. Version 2 saves remain readable
using their original 0–3 m encoding. Saves from the older flat-beach version are still ignored,
because the shape of the beach changed.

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

## The beach game loop

Press Play. `BeachGame` starts on its own and adds what the saved scene is missing, so the
whole loop works without a rebuild.

1. **Finds.** 26 objects lie in the sand. Each one lifts the surface a little and shows a
   glint when you are close. The sand drops, the object shows, `E` takes it.
2. **The brush.** `RMB` removes a thin layer. A full `LMB` dig on top of a find chips it
   and lowers its price. Gentle brushing keeps it whole.
3. **Strata.** Dig 0.15 m, 0.35 m and 0.55 m down and the sand turns greyer, darker and
   greener, the find table changes, and one story line appears.
4. **Money.** Coins and glass live in one `Wallet`. The HUD shows both. The old debug boxes
   are off.
5. **Save.** `F5` saves, the game autosaves every 25 s after a change, and it saves on quit.
   The file is `Sandglass/save.json` in the player data folder. Heights, finds, money,
   tool tier, counter level and orders all come back.
6. **Tools.** The rack near the stand sells the wide blade (120 coins) and the long handled
   scoop (420). Capacity, bite and the shovel in your hands all grow.
7. **Orders.** The noticeboard asks for sand or glass. Walk up with the goods and press `E`.
   Each delivery pays more than the stand and gives one line of story.
8. **Glass.** The furnace at the hut takes sand in and pours ingots. Glass sells at the
   stand for 90 coins each, and orders ask for it.
9. **Weigh hut.** The scale upgrades the counter (`+35%` price, up to level 3) and the
   tailings bin always gives a little sand back, so a save cannot soft-lock.
10. **Mood and sound.** `T` cycles golden hour, morning haze and blue hour. The furnace
    glows in the dark. Surf and wind are generated at runtime. `M` or the **Sound** button
    in the top-left corner mutes them, and the choice is kept between sessions.

Where things are: the stand is at `(-7, -19.5)`, the tool rack at `(-4.4, -21.6)`, the
noticeboard at `(3.2, -27.4)`, the furnace at `(-9.8, -17)` and the weigh hut at `(-13, -18)`.
The sell stand was also added to the scene builder, so a rebuilt scene keeps it.

## Use your own models

Put the **Sand Role** component on your own model and pick what it is. The game uses
your model instead of its placeholder, adds the gameplay script and adds a collider
when the model has none.

| Role | What it does |
|---|---|
| `Shop` | Sells sand and glass |
| `Furnace` | Takes sand, pours glass |
| `ToolRack` | Sells the tool upgrades |
| `OrderBoard` | Town orders |
| `WeighHut` | The hut shell. The game fills it with the scale and the bin |
| `CounterScale` | The counter upgrade station |
| `TailingsBin` | Gives sand back |
| `SandPile` | Replaces the template pile; the dig heightfield derives its footprint and height from the model's renderer bounds |
| `Beach` | Hides the template ground |
| `Water` | Hides the template water |
| `PlayerSpawn` | The player starts here, facing the model's forward |

Steps:

1. Drop your model into the scene.
2. Add **Sand Role** and set the role. For a shop, pick `Shop`.
3. Put it near the walkway. Scale it so the counter is about 1.1 m high.
4. Press Play. The placeholder for that role is dropped.

Your model can already have `SandSellStand`, `SandFurnace`, `ToolLadder` or `OrderBoard`
if you want to set values yourself. If not, the game adds them with the default values.
The template's own props are marked as placeholders, so your model always wins.

There is one role per object. For two stations in one hut, add two children and give
each child its own role.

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

To make the beach thicker or thinner, change `baseHeight` on `Sand_Beach`. The pile shape comes
from the radius and height on `Sand_GrainPile`, and `BeachGame` builds it into the sand field at
Play time. `peakHeight` on `Sand_Beach` is set by that step.

## Notes

- Runtime props cost nothing to import. A scene rebuild is only needed for map changes.
- The counter and the weigh hut read the same `Wallet`, so the coin count is always one number.
- Machines take bulk sand, finds only come out by hand. That rule is the game's identity.

Rebuild the greybox scene with `Sandglass > Build Template Scene` only when you intend to replace it. The builder opens a new scene in Single mode and deletes/recreates the volume profile and sand mesh assets; back up the project and any custom scenes that reference those assets first.


## Project overview

**Sandglass** is a first-person beach-digging game prototype built on a Unity 6 template. Its central loop is deliberately tactile: shape a sand pile, uncover buried objects carefully, sell useful material and finds, then reinvest the earnings into better tools and stations.

The project combines a deformable heightfield with streamed visual grains. The grains provide the close-up look and loose-particle feedback; the heightfield is the authoritative surface used for digging and movement. The wider game loop adds finds, sand layers, orders, glass production, upgrades and persistent progress.

The repository is a Unity project/template rather than a prebuilt standalone game release. Open it in the Unity Editor to explore and run the current prototype.


## Requirements and setup

### Required software

- **Unity Hub** with Unity Editor **6000.6.12f1**.
- A desktop environment supported by that Unity Editor version.
- Git, if you are cloning the repository rather than downloading it as an archive.

The project uses URP **17.6.0** and the Input System package **1.20.0**. Open the project through Unity Hub and allow Unity Package Manager to resolve the packages before entering Play mode.

### First launch

1. Clone or download this repository.
2. In Unity Hub, choose **Add** and select the project folder.
3. Open it with Unity **6000.6.12f1**.
4. Open `Assets/_Project/Scenes/Beach_Template.unity`.
5. Press **Play** and try the movement and digging controls.

If Unity prompts to import or resolve packages, let that process finish before judging the scene. Keep the project’s `.meta` files when moving assets between folders or machines; Unity uses them to preserve asset references.


## Controls

| Input | Action |
|---|---|
| `WASD` | Move |
| Mouse | Look around |
| `Shift` | Sprint |
| `Space` | Jump |
| `C` | Crouch |
| Hold `LMB` on sand | Scoop sand |
| Hold `RMB` on sand | Brush away a thin layer |
| `E` | Take a revealed find, use a station, or tip the tool when nothing is interactable |
| `F5` | Save |
| `T` | Cycle the beach lighting mood |
| `M` | Toggle sound |
| `Q` | Pulse the buried-find detector (6 s cooldown) |
| `Esc` | Unlock the cursor |

A left click on the game view locks the cursor again after it has been released. Scooping and brushing are hold actions, so keep the relevant mouse button pressed to continue working.

Press `Q` to pulse the detector. For three seconds it shows an arrow and approximate distance to the nearest uncollected find within 28 m. It does not reveal or collect the object; you still need to dig and brush carefully. The detector recharges for six seconds between pulses.


## Gameplay tips

- **Brush around buried finds.** A full shovel dig directly over a find can chip it and reduce its value; brushing exposes it more gently.
- **Use the detector when you lose the trail.** A `Q` pulse points toward the nearest uncollected find, but the short signal means you still have to search the sand yourself.
- **Pay attention to depth.** The sand changes through four strata. Deeper layers have different colours, find tables and story lines.
- **Sell and reinvest.** The stand is the basic source of income. Tool upgrades increase how much sand you can collect, while the weigh-hut upgrade improves the counter price.
- **Use the noticeboard.** Orders pay more than the standard stand sale and can request either sand or glass.
- **Turn sand into glass.** Feed sand into the furnace, then sell the resulting ingots or use them to complete orders.
- **Save before experimenting with scene changes.** The template scene builder is intentionally destructive to the generated greybox scene and related generated assets.

The game is designed around the difference between bulk material and valuable finds: machines process sand, while finds are recovered by hand.


## Custom content workflow

### Replacing a world station or prop

Use the **Sand Role** component to tell the runtime what a custom scene object represents. Add the component to the model, choose one role, position and scale the model in the scene, then press Play. The matching template placeholder is removed when the custom role is detected.

For stations that need separate gameplay components, you can add those components yourself and configure their values. If they are absent, the game supplies the default gameplay component. Use separate child objects when one building contains multiple independently interactive stations; each object should have its own role.

### Replacing the shovel or adding another sand tool

The player interaction talks to the `SandTool` base component rather than a specific shovel model. A custom tool therefore needs a `SandTool` component and the relevant fill/tip references. Add a `FillVolume` child where the visible sand should sit, attach `SandToolFill`, assign its material and connect the references on `SandTool`.

If the model uses an Animator, configure the scoop and tip triggers and timing values. A tool without an Animator can drive the corresponding calls from its own script. When replacing the demo shovel, assign the new tool to `PlayerScoop` and remove the old `HandShovelTool` component if it is no longer needed.


## Save data and troubleshooting

### Save data

The current save format is **version 3**. The game stores its JSON save at `Sandglass/save.json` inside the player data folder. It includes the editable sand heights, recovered finds, wallet, tool tier, counter level and active orders. The game saves with **F5**, autosaves after changes, and saves again when quitting.

Version 2 saves remain readable using their original height encoding. Saves from the older flat-beach layout are ignored because the terrain representation changed.

### Common checks

- **The project opens with missing packages:** allow Unity Package Manager to finish resolving the package versions listed near the top of this README.
- **Input does not respond:** check that Active Input Handling is set to **Input System Package (New)**, as expected by this project.
- **A custom model does not replace a placeholder:** confirm that the model has a configured **Sand Role**, is active in the scene and has the intended role.
- **A custom tool does not show sand:** check the `FillVolume`, `SandToolFill`, grain material and references on `SandTool`.
- **The sand pile looks empty outside Play mode:** the streamed grain rendering is a Play-mode feature; the Editor shows the dark mound underneath.
- **A rebuilt scene removed custom work:** the scene builder replaces the greybox scene and generated volume-profile/sand-mesh assets. Restore a backup or reapply the custom scene changes.

For scene-builder changes, make a project backup first. Do not run **Sandglass > Build Template Scene** just to refresh a scene that already contains custom work.
