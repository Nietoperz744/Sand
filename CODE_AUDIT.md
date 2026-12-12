# Static Code Audit — Sandglass

Branch: `maintenance/code-audit-cleanup`  
Base: `main`  
Project configuration inspected: Unity 6.6 / URP 17.6.0 / Input System 1.20.0 (per README and package manifest).

## Scope

Reviewed the project scripts, the runtime-generated beach setup, the template scene, the grain impostor shader/material, and the PC/mobile URP assets. This was a source/configuration audit; Unity was not launched and no build or Play Mode test was run.

## Fixes committed

1. **Heightfield save precision and compatibility**
   - Save format is now version 3 and stores the minimum height and encoding range used by the active sand field.
   - This prevents taller piles from being clipped by the old fixed 0–3 m encoding.
   - Version 2 saves continue to load with their original 0–3 m decoder; older incompatible flat-beach saves remain rejected.
   - The stored minimum includes zero when appropriate, preserving legacy terrain that had already been dug below the configured base height.

2. **Respect the sand base layer**
   - Scooping now stops at `SandField.BaseHeight` instead of cutting through the configured base layer to absolute zero.

3. **Large heightfield meshes**
   - Heightfields above 65,535 vertices now use 32-bit mesh indices. This makes the inspector's supported 257 × 257 resolution viable instead of overflowing the default 16-bit index buffer.

4. **Find damage event separation**
   - Sand removal emits a dedicated `Dug` event.
   - Depositing/pouring sand still notifies the general deformation event, but no longer counts as a damaging dig against buried finds.

5. **Order save state**
   - Partial sand delivery is now stored and restored with the active order.
   - Order progress changes mark the save dirty, including the case where the player has already autosaved the digging action and then delivers part of the load.

6. **Mood save state**
   - Cycling the beach lighting preset marks the save dirty so the selected mood is persisted on autosave/quit.

7. **Custom pile role**
   - When a custom `SandPile` role replaces the template pile, the runtime now uses the custom model's renderer bounds to configure the dig heightfield.
   - A custom pile with its own `SandGrainPile` component continues to use that component's radius and height.

8. **Stratum depth measurement**
   - Progress now compares each current heightfield cell with the original surface at that cell.
   - The previous global-minimum calculation included the flat area around the pile and could report the full pile height as already excavated on the first update.
   - New games capture the initial baseline after find domes are created; loaded games keep the generated baseline and compare it with restored heights.
   - Version 2 saves recompute current excavation depth on load because their stored maximum-depth value came from the invalid global-minimum calculation.

9. **Rotated pile grain culling**
   - Fixed chunk world-space AABBs. The previous code rotated the extents vector directly, which underestimates bounds on some axes.
   - The new calculation transforms each local axis and sums absolute contributions, producing a conservative AABB even with rotation and scale. This directly addresses grains disappearing when chunks are incorrectly rejected by camera-frustum culling.

## Rendering audit

- The template scene has a tagged `MainCamera`.
- The pile's serialized `grainMaterial` points to the `GrainImpostor.mat` asset, and that material points to the custom `Sandglass/GrainImpostor` shader.
- The PC URP asset references the PC renderer data; the mobile URP asset references the mobile renderer data. The GUIDs resolve to the matching renderer assets in the repository.
- The PC renderer has its SSAO feature enabled. The mobile renderer has no renderer features and uses a reduced render scale.
- The project uses the URP package and its global settings asset; no broken pipeline/renderer GUID was found in the inspected assets.
- The rotated chunk-bound calculation was a concrete culling defect and has been corrected. No broad shader rewrite, material replacement, or URP asset change was made without a runtime reproduction.

## Important editor safety note

Do **not** run `Sandglass > Build Template Scene` as a casual test. The builder opens a new scene in Single mode, replaces the template scene/build settings, and deletes/recreates the shared volume profile and mesh assets. Back up the project and any scenes that reference those assets before using it. The audit did not execute this builder.

## Verification still required in Unity

Open the project with its documented Unity editor version and check the Console before and after Play Mode. Then:

1. View the pile from all four sides and from above; confirm grain chunks do not pop out at the rotated edges.
2. Scoop, brush, and pour near a buried find; only a sufficiently strong dig should chip it.
3. Save and reload a new version-3 game with a pile taller than 3 m; confirm the height profile remains intact.
4. Load a version-2 save and confirm it still uses the legacy decoder.
5. Deliver part of a sand order, wait until the prior autosave has completed, deliver another part, quit, and reload; the partial delivery should remain.
6. Cycle the mood with `T`, quit without making another gameplay change, and reload; the mood should remain selected.
7. Start a new game without digging; the HUD/story should remain on the surface stratum until the pile is actually excavated.
8. Load a save with existing excavation; the deepest stratum should be retained and should not jump to the maximum merely because the flat area around the pile is lower.
9. Test a custom `SandPile` role with a visible renderer and confirm the dig area follows its bounds.
10. Check the mobile quality level separately if mobile is a target.

## Limits / follow-up

- No Unity editor, compiler, shader compiler, build, or runtime scene was executed during this pass.
- The source review cannot confirm the exact visual symptom the user is seeing. A screenshot or short capture plus the Console errors/warnings is needed to diagnose any remaining material, lighting, shader-variant, or camera-specific issue.
- The custom grain shader is intentionally a manually lit impostor pass and does not use URP's standard lighting/shadow path. Any visual change to that shader should be based on a reproducible screenshot/device and checked against both PC and mobile renderers.
