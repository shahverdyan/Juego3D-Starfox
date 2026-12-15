# Fase 6B · Enemigos orbitales y encuentros · Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Scout, Sentry, Charger and Warden in A's orbital style, plus `B03` and `B07` ready for A to link.

**Architecture:** A Blender script writes FBX files. The existing 2B and 4B builders place those meshes instead of primitives, so prefab GUIDs and gameplay values stay. A new 6B builder writes the hazards, the two blocks and a lab scene.

**Tech Stack:** Blender 5.3.1 (command line), Unity 6000.5.0f1, URP, NUnit Edit Mode tests.

**Spec:** [2026-12-15-f6b-encuentros-design.md](../specs/2026-12-15-f6b-encuentros-design.md)

## Global Constraints

- No change to enemy health, damage, timings, patterns or collision volumes.
- Never save `SampleScene`. Never edit A's files in `Assets/OrbitalWorld` or `Assets/OrbitalPreview`. No hand-edited YAML.
- Rebuilding writes byte-identical files. Every asset is committed with its `.meta`.
- Dark hulls, scarlet plates, warm lights. Cyan belongs to the player and the route.
- Commits carry no Claude attribution. Unity batch runs need the editor closed.

## Review Focus

1. Firing at a closed Warden: no gap shows the core between the plates.
2. Hitting any new mesh: it flashes, so its material must have `_EmissionColor`.
3. Respawning at checkpoint 1: nothing harmful before local Z 35 in `B07`.
4. Flying each ore row without rolling: a lane at least 1.5 u wide stays open within X ±4.
5. Running the tests twice: no changed files, `SampleScene` included.

### Task 1: Blender models

**Files:** Create `ArtSource/Encounters/encounters.py`, `Assets/OrbitalEncounters/Models/*.fbx`

**Produces:** `SentryBase`, `SentryHead`, `ChargerHull`, `ChargerPincer`, `WardenBeam`, `WardenStripe`, `WardenShell`, `WardenRim`, `WardenPlate`, `WardenCore`. Pivots match the nodes in Task 2 and 3. Front is local −Z.

- [ ] Write the script with `dock.py`'s helpers and conventions. Arguments after `--`: FBX folder, optional render folder.
- [ ] Run it. Expect ten FBX files and one printed bounds line per model.
- [ ] Render assembled enemies, inspect them and show the user. Commit.

### Task 2: Common enemies

**Files:** Modify `BuilderKit.cs`, `Phase2BBuilder.cs`, `Phase2BBuilderTests.cs`

**Produces:** `BuilderKit.Model(string fbxPath, string name, Transform parent, Vector3 position, Vector3 euler, Vector3 scale, Material material, int layer) : Renderer`. It adds no collider and applies the 180° Y turn.

- [ ] Add tests: `Enemies_UseOrbitalMeshes` (expected mesh names per prefab, no built-in mesh except `Eye`), `FlashRenderers_SupportEmission` (`HasProperty("_EmissionColor")`), `Enemies_KeepTheirNumbers` (health 20/40/50, contact damage 15/25/20, collider sizes as today). Point `Sentry_HitboxCoversRock` at `Visual/Base`.
- [ ] Run them, see the mesh tests fail, implement, see them pass. Commit.

### Task 3: Warden

**Files:** Modify `Phase4BBuilder.cs`, `Phase4BBuilderTests.cs`

- [ ] Add tests: `Warden_UsesOrbitalMeshes`, `ClosedPlatesCoverTheCore` (the plates' joint X/Y bounds contain radius 1.1 and the centre gap is under 0.02), `FuryTrimKeepsARecolourableMaterial` (all nine renderers have `_BaseColor`).
- [ ] Run, fail, implement, pass. Commit.

### Task 4: Encounters and lab

**Files:** Create `Assets/OrbitalEncounters/Editor/EncounterBuilder.cs` and `EncounterBuilderTests.cs`; generated `Prefabs/`, `Blocks/B03.prefab`, `Blocks/B07.prefab`, `Assets/Scenes/LabOrbital.unity`

**Consumes:** `BuilderKit.Model`, `OrbitalEncounterLinks.Bind(TileCreator, List<string>)`
**Produces:** `EncounterBuilder.BuildAll(bool askBeforeOverwrite)`, `EncounterBuilder.BuildAllBatch()`

- [ ] Add tests: root `LevelBlock` and active; waves and hazards within local Z 0–150; `B03` has two Scouts at different heights; `B07` has three, the first dropping `LaserUpgrade`, and nothing before Z 35; every ore row leaves the lane from Review Focus 4; rebuild is byte stable; `SampleScene` is unchanged; `LabOrbital` is outside the build list and links both blocks.
- [ ] Run, fail, implement with the spec's positions, pass. Commit.

### Task 5: Full check and handoff

**Files:** Modify `docs/asset-guide.md`; create `docs/superpowers/specs/2026-12-15-f6b-encuentros-handoff.md`

- [ ] Run the whole Edit Mode suite twice. Expect zero failures and a clean `git status` after the second run.
- [ ] Update the guide, write the handoff, commit, and give the user the playtest list.
