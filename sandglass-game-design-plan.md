**Working title candidates:** [Grain] · [Sandglass] · [The Pile]

**Platform:** Unity 6 (6000.6.12f1), URP, first person, PC (Steam-leaning, itch build early).
**Vibe:** cozy low-poly beach, golden hour, no fail state, no timers, gentle pacing.

---

## 1. One-line pitch

You are standing on a beach next to an impossible pile of sand. You scoop it with your hands, sell it, and slowly build a glassworks in the hole you leave behind — while something enormous stays buried at the bottom of the pile.

## 2. The three pillars

1. **The pile is a place, not a number.** Every scoop changes the silhouette of the beach permanently. Progress is visible, physical, and shared with the world.
2. **Machines move bulk, hands handle treasure.** The factory can eat tons of sand per minute, but a machine cannot be trusted with a find. So the core "needle in a haystack" interaction survives the entire game, not just the first hour.
3. **The factory grows where the sand used to be.** You never get a building menu on an empty lot. You get a drained pit, and you fill it. Space is the reward.

## 3. What I'd change, and why

Each item names the problem it solves.

**3.1 Give the pile a bottom (the reveal).**
As stated, a finite pile means the game is a countdown: when the sand is gone, the game ends, whatever the economy was doing. Fix it by making depletion the *story*: the pile is covering something. Strata of finds tell you what it is before you see it. Fixes the endgame, and gives every boring bucket a reason.

**3.2 Protect the find from automation.**
Once you have an excavator, why would you ever hand-scoop? Because bulk machines *destroy* finds. So: machines remove sand in volume but the last ~10cm around a buried object has to be brushed by hand. You drive out, park, kneel, brush, feel clever. This single rule is what keeps a 30-hour cozy game from collapsing into an idle game.

**3.3 Upgrades change your body, not your numbers.**
The ladder should change the *shape* of a play session: walk → carry → wheel → ride → drive → supervise. A tool that only adds +20% sand per scoop is not a tier, it's a tuning knob.

**3.4 Two scales of haystack.**
Micro (small finds inside the pile) and macro (the big buried thing under it). The player always has one local mystery and one global one.

**3.5 Make the sand readable.**
The "needle" skill needs to be learnable, not random. Signs a find is near: a faint bump in the surface, a different sand colour, a hard thunk underfoot, a glint that only shows in low sun. This is where the game gets *good* — competent players find three times as much as button-mashers.

**3.6 Make selling physical, not a menu.**
A weigh-hut at the beach edge. You walk sand there and tip it in. The counter is a machine that physically upgrades and starts punching out coins. The empire should be *architecture you can see*, not a spreadsheet.

**3.7 Strata as the content conveyor.**
The classic cheap-and-good trick: each sand layer has its own colour, its own find table, its own tool requirement, its own story beat. One palette swap gives you the feel of a whole new area.

**3.8 One hands-on verb per tier, forever.**
Never let a tier remove all interaction. If a tier's best outcome is "watch an animation", it's not an upgrade. Late-game hands-on verbs: brush the find, cut the glass, blow/shape a piece, sign and seal a crate.

**3.9 No soft-locks.**
Because sand is finite and money is spent on tools, a bad order streak could brick a save. Add a tailings/recovery loop: machines can re-process your own waste for a low yield. Slower than digging, never zero.

**3.10 Give the glass tier a different *smell*.**
The first half is surf, gulls, warm wind, one warm light. The second half is furnace roar, glowing doorways at night, tapping and hissing. Two soundscapes and two lighting moods for the price of one game.

**3.11 Ship the fantasy in 90 seconds.**
Spawn facing the pile, a glint in the sand, brush it, a marble. No tutorial box. That 90 seconds is also your trailer and your store page GIF.

**3.12 Things I'd deliberately *not* add:** combat, hunger, day-timer pressure, NPC crowds to path around, a crafting tree, multiple biomes, multiplayer. All of them are scope that fights the vibe.

## 4. Core loops

**30 seconds** — walk to pile → hold to scoop → carry → tip into weigh-hut → coins → walk back. Small decisions: where to dig, when to dump, whether to chase that glint.

**10 minutes** — clear a section, find 2–4 objects, sell, buy one thing, unlock a tool or a machine, place it in the pit, watch it start working.

**2 hours** — enough money for the next tier, the pile's silhouette has visibly changed, one stratum broken through, one story beat, one new building standing on cleared ground.

**Whole game** — bottom out the pile, answer what it was covering, and finish with a glassworks town built inside the crater.

## 5. The two haystacks

**Micro — finds.** Buried objects scattered through the pile. Depth decides rarity band. They are worth money, and some are *only* worth something as story goods (the lighthouse keeper's lens fragment). Finding them is the game's skill expression.

**Macro — the buried thing.** Revealed by strata clues. The pile was not dumped, it was *piled* — someone covered something. Candidate answers (pick one later, they change the ending's tone):
- a sunken village / old pier that the sea buried
- a beached ship, hull-down
- someone's house, and the pile isn't sand
- a lighthouse that was never finished

Recommended for cozy: an old pier and its glassworks that burned down. Your business literally rebuilds theirs. It costs almost nothing in content and gives the finale a beat.

---

## 6. The tool ladder (sand tier)

Each row: what you hold, how you move, how much the *session shape* changes, and what unlock gates the next one. Names in italics are placeholders for flavour — the mechanic column is the real spec.

| Slot | Held / used | Movement change | Session shape | Gated by |
|---|---|---|---|---|
| **[TOOL-0]** *(hands)* | Hands, LMB held = scoop into cupped hands | Walk, crouch to dig | 20 steps per handful. Slow, tactile, camera dips with weight | Start |
| **[TOOL-1]** *(bucket)* | Bucket in left hand; scoop with right | Walk, bucket sloshes and visibly fills | Grabs got bigger; you now *choose* where to dig because dumping is a trip | First [N] sold |
| **[TOOL-2]** *(wheelbarrow / hand cart)* | Cart you push; loading = walk between pile and cart | Slow, heavy, you plan a route | First real logistics: fill, wheel, tip. The single best-feeling tier | First [TOOL-1] buy + a weigh-hut upgrade |
| **[TOOL-3]** *(ramp / plank track)* | Not held — built into the world | Cart rolls on a track you lay | You start shaping the terrain: where the ramp goes decides where the factory goes | [TOOL-2] + cleared area |
| **[TOOL-4]** *(ride-on cart / small hauler)* | Sit and drive | Drive, reverse, park | Loop becomes a lap; you can now clear volume per minute | [TOOL-3] + first machine built |
| **[TOOL-5]** *(conveyor + hopper)* | Built, then loaded | You feed, it carries | Your hands leave the bulk entirely; you start placing buildings | [TOOL-4] + first glass sold |
| **[TOOL-6]** *(digging machine: excavator / dredge)* | Drive a big machine into the pile | Heavy, slow, satisfying, throws sand | **The rule kicks in:** machine clears bulk, then it *stops* near finds and you kneel with the brush | [TOOL-5] + stratum breakthrough |
| **[TOOL-7]** *(automated rig you supervise)* | Hands off, monitor and direct | Fly/overview or walk a control path | Late-game: you maintain, tune, and hand-finish. Never truly idle | [TOOL-6] + late orders |

**The constant across every row:** `[HAND-TOOL]` — the brush/spatula you use to free a find. Never upgraded past a nicer version of itself. It is the one thing the factory cannot do, and the game's identity.

**Rule of thumb for the ladder:** if you can't describe the tier as a change to *where the player's body is*, it's an upgrade for the shop, not a tier.

## 7. The strata ladder (what's under the sand)

Depletion is the progression bar. Each `[STRATUM-n]` has its own sand colour, find table, required tool, and story beat.

| Layer | Depth band | Sand look | Find table (rarity mix) | Needs | Story beat |
|---|---|---|---|---|---|
| **[STRATUM-0]** *(surface)* | Top slice | Pale dry dune, wind ripples | Shells, sunglasses, bottles, coins, a shoe | Hands | "It's just a normal beach." |
| **[STRATUM-1]** *(old dune)* | Next band | Slightly greyer, wetter | Sea glass, marbles, keys, toy soldiers, earrings | [TOOL-1] | First mass-produced glass — someone made this before you |
| **[STRATUM-2]** *(buried pier timbers)* | Mid | Dark, packed, timber and rust | Rope, brass fittings, anchors, ship nails, a nameplate | [TOOL-3] | Evidence of the old pier structure |
| **[STRATUM-3]** *(glassworks dump)* | Mid-deep | Black-green, fire-cracked | Cullet, half-finished pieces, moulds, tools, a ledger | [TOOL-5] | The factory that burned. Now it's personal |
| **[STRATUM-4]** *(the kiln footings)* | Deep | Ash and brick | Foundations, a maker's stamp, personal objects, a letter | [TOOL-6] | The story resolves |
| **[STRATUM-5]** *(the thing itself)* | Bottom | Whatever it is | The reveal | [HAND-TOOL] only — machines cannot touch it | Finale |
| **[STRATUM-6]** *(post-game)* | Cleared crater | Open ground | Recovered tailings, decorative, sandbox mode | — | Free building, relax mode |

Implementation note: strata are data, not art. One `StratumDefinition` asset = colour ramp + find table + tool gate + first-entry trigger.

## 8. The value ladder (sand → empire)

Four stages, each with **a multiplier step and a new verb**. Never only one of the two.

**Stage 1 — Sand.** Verb: scoop. Product: raw sand, sold by weight. Margin: thin. Purpose: teach the pile and fund the first tool.
**Stage 2 — Glass.** Verb: *pour and fire*. Sand → hopper → `[MACHINE-A]` (furnace) → cullet/ingots → sold or stored. First real capital, and the first machine you *place*. Light and sound change here.
**Stage 3 — Products.** Verb: *shape*. `[MACHINE-B]` (shaping station, small hands-on minigame: spin/mould/cut) + `[MACHINE-C]` (cooling/annealing, a queue you pace). Output: bottles, jars, windows, lenses, beads. Orders start caring about *quality* and *type*, not weight.
**Stage 4 — Sculpture / toys / empire.** Verb: *compose and ship*. `[MACHINE-D]` (assembly/mould press) for figurines and toys; `[BUILDING-E]` (crate station) for contracts; `[BUILDING-F]` (shopfront) so the town buys your products on a timer instead of only orders. Empire = your buildings on your cleared land, staffed by machines you maintain.

**Income shape to hit:** early money is per-kilogram, mid money is per-item, late money is per-contract plus passive shop income. The player should *feel* the moment money stops being about shovelling.

**Where the buildings go:** the crater. A soft rule is enough — the pit is a bowl, so buildings sit on terraces. Terraces are bought as a flat "flatten this" action costing sand (you tip sand to level ground, which is a nice circular economy).

## 9. Verbs, exhaustively

If a system in the game isn't one of these, question it.

`hold-LMB scoop` · `carry` · `tip/pour` · `press E interact` · `kneel + [HAND-TOOL] brush` · `feed hopper` · `fire` · `shape` · `place building` · `drive` · `load crate` · `deliver` · `buy` · `read/look`

```openui
root = Stack([legend, ladder, curve])
legend = Text("Session shape per tier — sample data, to argue with, not final numbers", "muted")
ladder = Table(["Tier", "Held", "Sand / min", "Hands-on seconds / min"], [["0", "Hands", 6, 55], ["1", "Bucket", 20, 45], ["2", "Cart", 60, 38], ["3", "Track", 110, 30], ["4", "Hauler", 200, 22], ["5", "Conveyor", 420, 14], ["6", "Excavator", 800, 10], ["7", "Rig", 1400, 8]])
curve = Chart("line", "tier", [{key: "sand", label: "Sand per minute"}, {key: "hands", label: "Hands-on seconds per minute"}], [{tier: "0", sand: 6, hands: 55}, {tier: "1", sand: 20, hands: 45}, {tier: "2", sand: 60, hands: 38}, {tier: "3", sand: 110, hands: 30}, {tier: "4", sand: 200, hands: 22}, {tier: "5", sand: 420, hands: 14}, {tier: "6", sand: 800, hands: 10}, {tier: "7", sand: 1400, hands: 8}], "The curve to protect: volume explodes, intimacy compresses")
```

---

## 10. Orders and the story thread

A small town sits inland of the beach, off in the haze: a café, a lighthouse, a shop, a museum-ish keeper, a kid. You never walk there — the town comes to you via a **noticeboard and a delivery crate** at the beach edge. Physical, diegetic, no menu-diving.

**Order anatomy:** `[CUSTOMER]` + `[ITEM]` + `[QUANTITY]` + `[EXTRA]` (a quality band, a colour, a "made from the old glass" flag). Delivered by filling the crate. Reward = money + a story line + occasionally an unlock reason.

**Ladder of order types, matching the value ladder:**
1. Weight of sand → 2. Raw cullet/ingots → 3. Single glass items (bottles, jars) → 4. Matched sets (a dozen of the same) → 5. Precision items (lens, window) → 6. Art pieces (sculpture, toy set) → 7. Commissions with story stakes (rebuild the pier lamp).

**Story delivery rule:** one line of text per order, delivered by a character you never fully see (a note, a radio, a voice through the door). Cheapest possible narrative and it stays cozy.

**Soft-gate:** one special order plays every stratum transition, so each breakthrough has a voice. That's your whole narrative budget.

## 11. Space and layout of the beach

Small and dense beats large and empty. Roughly one screen-and-a-bit of beach, with the craters doing the visual work.

- **The pile** — centre, dominating the view from spawn. Flat-ish top so the first scoop reads immediately.
- **The weigh-hut** — between pile and water. Short round-trip at first, and it upgrades in place so the walk stays meaningful.
- **The buildable pit** — appears as the pile shrinks. Machines are placed into the pit on terraces.
- **The water** — a hard boundary and the best light source; low sun across it. Also where you dump junk (a bin you toss worthless finds into — tiny, satisfying).
- **The noticeboard + crate** — beach edge near the path inland.
- **The hand-brush site** — wherever the last find is; mobile by nature, which is good, it keeps you walking.

**Optional variant to consider later, not now:** the tide re-wets and slightly re-sands the lowest level each night, so the pit is something you maintain. Cozy chore, adds a rhythm break — but also a pressure source, so ship it off by default.

## 12. Feel — the interaction checklist

They asked for clean dragging, interactions and animation. This is the list I'd hold the build to.

**Scooping (the money interaction)**
- Hold LMB: hands cup, camera dips ~5–8cm, a soft *crunch* starts, sand mesh deforms under the cursor radius.
- Hold longer = bigger grab, and you *feel* it: camera lower, footsteps heavier, the audio layer thickens.
- Release near the pile = it slides back (fail gently, no penalty); release near bucket/cart = it transfers with a satisfying *thump* and a small puff.
- Weight-based capacity, visible as the container actually filling, not a bar. A bar only as a backup at hand-tier.
- Interruptible at any point; never locked into an animation.

**The brush (the identity interaction)**
- Kneel, crosshair tightens, sand particles sweep aside, the object's silhouette emerges over ~1–2s.
- Quality of the find depends on not being careless: quick sweeps chip low-value items, gentle sweeps keep them whole. One dial, huge depth.

**Everything else**
- Every purchase has a physical, momentary acknowledgement in the world (a machine spins up, a light comes on).
- Coins are physical and countable, they arc to the counter; the counter is loud only when it should be.
- Nothing snaps the camera for a cutscene. Ever.
- Sound is layered by *quantity*, not by event: 1 scoop sound, 20 scoop sounds, one continuous shifting-grain loop under it.

**Numbers-free pacing targets to design against:** first find in under 40 seconds, first sale in under 90, first tool in under 5 minutes, first visual change to the pile silhouette in under 3 minutes, first "oh" moment from a find in under 10.

## 13. Cozy lighting and art direction

**Lighting**
- URP, one strong directional sun at a low angle (15–25°), warm; sky ambient in cool teal so shadow sides read as sea-lit, not muddy.
- Soft shadows, short distances, and a colour-grade volume on the camera: gentle lift in shadows, saturate warm mids. Bloom low and tight so glass catches it and nothing else does.
- Time of day is a *mood* dial, not a survival system: three or four hand-authored presets (morning haze / afternoon / golden hour / blue hour with furnace glow). Golden hour should be the default and most of the game.
- Furnace = a single warm point light with a slow flicker. That one light, seen from far away at night, is your entire "the factory is alive" storytelling.
- Fog: subtle height fog over water only, so the pile has a base and the distance dissolves.

**Low-poly specifics**
- Two flat-shaded materials max for the environment (sand, rock/timber), one vertex-colour material for finds so they stay cheap.
- Sand is the star: needs a normal/ripple detail and a colour ramp that darkens at depth. Wet sand near water is darker and glossier — free realism.
- Hand-made silhouettes for finds; they must be readable at 3m in a brush pile. Sell the fantasy with silhouette, not texture.
- Glass: avoid real transmission. Fresnel + reflection probe + a fake inner-tint. At low poly this reads perfect and costs nothing.
- Palette discipline: bone/cream sand, teal water, warm amber glass, one accent colour (salt-rust orange) for anything interactive.

---

## 14. Systems and tech plan (Unity 6 / URP)

**The one hard problem: the pile has to be deformable.** Everything else is ordinary work. Here is the approach I'd use, because it's cheap, robust, and looks right at low poly.

### 14.1 Sand as a heightfield (not voxels)
A rectangular grid over the pile, say 64×64 or 128×128 cells. Store `float[] heights`. Build one mesh from it once; when a cell changes, rewrite only that vertex's Y and recalculate the normals in a small dirty ring.

- **Scoop** = a radial brush: `h -= strength * falloff(d)` over the cells under the cursor.
- **Sand flow** = after every brush stroke, run a slope-relaxation pass over the dirty ring: any cell more than `maxSlope` taller than its neighbour donates the excess. Two or three iterations is enough to get a convincing cascade. **This single step is what makes it feel like sand instead of a hole in a cake.**
- **Player collision** = don't use a MeshCollider. Sample `SandField.SampleHeight(worldXZ)` analytically in the character controller for grounding. Zero cost, no rebuild hitches, never ghosts.
- **Machine/entity grounding** = same sampling call.
- **Budget:** 128² = 16,384 verts, trivially fast. Rebuild the visual mesh at most a few times a second while deforming.
- **Limits it imposes:** no overhangs, no tunnels, no vertical cliffs. That's fine for a sand pile, and it's honestly good — it keeps the silhouette clean and readable. If you ever need caves, that's a marching-cubes decision you make in month six, not now.

### 14.2 Buried finds
Pre-place them at pile generation time (deterministic, savable, tunable) rather than rolling random loot per scoop. Each find stores `posXZ`, `depth`, `type`, `stratum`, `revealed`. Cheap check: bucket finds into the same grid cells as the heightfield and only re-test finds in dirty cells when the surface drops below their depth. When `depth >= height`, the find switches to state *protruding* (partially sunk, brushable) and emits a faint glint.

Finds are what make the pile a haystack, so: **the player should be able to read a find before it's visible** — the bump, the glint, the thunk. Give the heightfield a tiny local dome over each find at generation (a `+0.05m` nudge). Free, invisible, and it teaches the skill.

### 14.3 Script/asset layout

| System | Where it lives | Notes |
|---|---|---|
| `PlayerController` | `Scripts/Player` | CharacterController, WASD, look, crouch, heightfield grounding |
| `PlayerScoop` | `Scripts/Player` | hold-to-scoop state machine, grab size over time, camera dip |
| `CarrySystem` | `Scripts/Player` | capacity, weight, container visual fill |
| `Interactor` | `Scripts/Player` | raycast, `IInteractable`, hold vs press |
| `SandField` | `Scripts/Sand` | heights, mesh gen, brush, slope relax, sampling API |
| `SandMeshBuilder` | `Scripts/Sand` | dirty-region vertex/normal rewrite |
| `FindSpawner` / `FindDefinition` | `Scripts/Finds` | ScriptableObject per find type: prefab, value, rarity, brush time |
| `FindReveal` | `Scripts/Finds` | emerge → brush → collect, quality by brush speed |
| `WeighHut` | `Scripts/Economy` | tip-in volume, price per unit, coin burst |
| `Wallet` / `Economy` | `Scripts/Economy` | money, prices, unlock costs as data |
| `UnlockLadder` | `Scripts/Progress` | tool tiers, gates, what's for sale when |
| `StratumDefinition` | `Scripts/Progress` | sand colour + find table + tool gate + entry trigger |
| `OrderBoard` / `OrderDefinition` | `Scripts/Orders` | customers, items, extras, delivery crate |
| `MachineBase` + subclasses | `Scripts/Factory` | furnace, shaping, cooling, press, crate |
| `PlacementSystem` | `Scripts/Factory` | snap into pit terraces, ghost preview, cost |
| `LightingPresets` | `Scripts/World` | 3–4 URP volume presets, blend by time-of-day |
| `SaveSystem` | `Scripts/Persistence` | one JSON in `persistentDataPath`, versioned |
| `AudioDirector` | `Scripts/Audio` | layered loops by quantity, one-shot pool |
| `Hud` | `Scripts/UI` | minimal; prefer diegetic |

**Save format:** heights quantised to bytes (128² ≈ 16 KB), finds as `{id, stratum, revealed}`, plus money, unlocks, orders, machines. Version the file from day one.

**Packages:** URP, Input System, Cinemachine (only for the kneel/brush framing), TextMeshPro. Nothing else. No Addressables, no ECS, no third-party frameworks until something hurts.

### 14.4 Risk table

| Risk | Impact | Mitigation |
|---|---|---|
| Pile is huge → perf cliff | Build stalls mid-project | Heightfield, not voxels; visual mesh rebuild throttled; test at final pile scale on day 3, not month 3 |
| Scooping feels bad in first person | No game | Build the scoop *first*, before economy or art. Placeholder cube hands are fine |
| Late-game has nothing to do with your hands | Vibe lost | The brush rule: machines never handle finds |
| Finite pile + spent money soft-locks | Saves ruined | Tailings recovery loop from [TOOL-5] onward |
| Content cost of "sculptures, toys, empire" | Never ships | Products are mould-based variants, not unique handcrafted models |

## 15. The first playable slice (what we build next)

One dune was the plan; first-person changes what that means. The slice is the be able to say *"that felt like a game"* build.

**In scope, in build order:**
1. Unity 6 URP project, Input System, folder structure, git ignore for `Library/`.
2. Greybox beach: flat ground, water plane, one giant pile-shaped box, sky + one golden-hour lighting preset and a post volume.
3. First-person controller: WASD, mouse look, crouch, heightfield grounding, footstep audio hook.
4. `SandField`: heightfield, generated pile mesh, brush, slope relaxation, sampling API. Tune until scooping feels good with temporary UI.
5. Hands: hold-LMB scoop, camera dip, cupped-hands placeholder, weight capacity, tip with R.
6. Weigh-hut box: trigger to tip sand in, money counter, coin pop, save/load.
7. Three finds buried at different depths: emerge, kneel, brush, collect, sell. With the glint and the dome.
8. Cozy pass: sun angle, fog, ocean loop, three SFX, one warm light.

**Explicitly out of scope for the slice:** glass, machines, orders, story, terrain terraces, tool tiers beyond hands, menus. Those are the *next* build, once the scoop survives contact with a player.

**Done when:** you can walk up, scoop, feel the sand give way and cascade, carry a load that feels heavy, find something with the brush, sell both, and the money is still there after a restart.

## 16. Scope honesty

You said bigger than a one-evening thought, but not a full commercial commitment. Honest content budget for each ambition level:

| | itch-scale (2–4 months) | Steam-scale (8–14 months solo) |
|---|---|---|
| Tool tiers | 4 (hands → bucket → cart → hauler) | 7–8 |
| Strata | 3 | 5–6 + finale |
| Products | sand + 3 glass items | 30–40 items across 5 families |
| Machines | furnace only | 6–8 placeable machines |
| Orders | 10 flavour orders | 25–30 with a story thread |
| Big reveal | one simple one | properly authored |
| Save slots | 1 | 3 + autosave |

My recommendation: **build the slice as if it's the Steam version**, then cut toward itch if the feeling doesn't hold up. Never the other way around — the scoop either carries a big game or it doesn't, and you'll know inside two weeks.

## 17. Decisions still open

These don't block the slice, but they set the ending:

1. **What is the pile covering?** Old burned-out glassworks (my recommendation, most cozy, gives your business a history), a buried village, or a beached ship.
2. **Can the player ever be idle-intimidated?** i.e. does the town ever *stop* wanting your stuff and force you to chase a new product line? Cozy means no, but a soft version makes Act 3 interesting.
3. **Art situation** — are you making the low-poly assets yourself, buying packs, or do you want me to build greybox-with-silhouette first and art later?
4. **How long is a save?** 6 hours, 15, or open-ended sandbox after the reveal? This decides the pile's volume, which decides the heightfield scale.
5. **Does the slice get glass?** I'd say no, but if you want to *see* the kiln glow at the end of the first build, that's one extra evening.
6. **Mouse-drag vs hold-to-scoop.** You said "clean dragging", which in first person could mean hold-and-drag to scoop a *path* across the surface rather than a single grab. I'd build both in the slice and feel them.
