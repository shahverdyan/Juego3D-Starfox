# Fase 8B · Encuentros del recorrido · Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build `B04`–`B06` and `B08`–`B16` so the route has 70 enemies, with Scouts that fly a different pattern in each wave.

**Architecture:** Two optional values per wave slot (`climb`, `holdSide`) shape a Scout's path. `EncounterBuilder` composes every block from code, like `B03` and `B07`. Tests check the placement rules against the scenery linked in `SampleScene`.

**Tech Stack:** Unity 6000.5.0f1, URP, C#, NUnit Edit Mode tests.

**Spec:** [2026-12-15-f8b-recorrido-design.md](../specs/2026-12-15-f8b-recorrido-design.md)

## Global Constraints

- Never save `SampleScene`. Never edit `Assets/OrbitalWorld` or `Assets/OrbitalPreview`. No hand-edited YAML.
- Enemy health, damage, warning times, fire rate and shot speed do not change.
- Every block is 150 u. Wave and hazard local Z is at least 0 and under 150. No mirroring in new blocks.
- Scout start and end heights stay within ±2.1. Scouts of one wave stay at least 1.5 u apart.
- At most 5 enemies alive at once, unions included, even if none is destroyed.
- Rebuilding writes byte-identical files. Commit each asset with its `.meta`.
- Commits carry no Claude attribution. Leave `.vscode/settings.json` out of every commit.

**Commands** (Git Bash, project closed in the Unity editor, `SCR` = the session scratchpad):

```bash
UNITY="/c/Program Files/Unity/Hub/Editor/6000.5.0f1/Editor/Unity.exe"
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode -testFilter "<Class>" -testResults "$SCR/results.xml" -logFile "$SCR/test.log"
```

Pass means exit code 0 and `result="Passed"` in `results.xml`. Omit `-testFilter` for the full suite.

## Review Focus

1. A mirrored wave: a diagonal or vertical Scout keeps its height change and only its X flips (Task 1).
2. A vertical Scout near the centre (X 0): it stays there instead of sliding to X 6 (Task 1).
3. Reappearing at checkpoint 2: nothing spawns before local Z 35 of `B13` (Task 4).
4. Reaching Z 2400 without shooting anything: no enemy of `B16` is still ahead when the arena clears the route (Task 4).
5. A moves a tunnel or ring in 8A: the placement test fails and names the block, instead of Scouts flying through walls (Task 2).

---

### Task 1: Scout paths and the B07 fix

**Files:**
- Modify: `Assets/Scripts/Enemies/EnemyBehaviour.cs`, `Assets/Scripts/Level/WaveTrigger.cs`, `Assets/Editor/Phase3BBuilder.cs` (`Wave`), `Assets/OrbitalEncounters/Editor/EncounterBuilder.cs`
- Test: `Assets/Editor/Tests/EnemyBehaviourTests.cs`, `Assets/Editor/Tests/LevelBlockTests.cs`, `Assets/OrbitalEncounters/Editor/EncounterBuilderTests.cs`

**Interfaces, produced:**
- `WaveTrigger.Slot` gains `public float climb; public bool holdSide;`
- `EnemyBehaviour.SetPath(float climb, bool holdSide)`, called by `WaveTrigger.Spawn` before `SetTarget`
- `static Vector2 EnemyBehaviour.ScoutPosition(Vector2 start, float climb, bool holdSide, float crossWidth, float progress)`
- `internal static void Phase3BBuilder.Wave(GameObject root, float z, params WaveTrigger.Slot[] slots)`. The tuple version stays and forwards to it.
- In `EncounterBuilder`: `static WaveTrigger.Slot Scout(float x, float y, float climb = 0f, bool holdSide = false, string prize = null)`, `Sentry(float x, float y, string prize = null)`, `Charger(float x, float y, string prize = null)`

- [ ] **Step 1: Write the failing tests**

```csharp
// EnemyBehaviourTests
[Test] public void ScoutPosition_DefaultIsTheOldLevelCrossing()
{
    Vector2 p = EnemyBehaviour.ScoutPosition(new Vector2(-3f, 1f), 0f, false, 6f, 0.5f);
    Assert.AreEqual(1.5f, p.x, 1e-4f); Assert.AreEqual(1f, p.y, 1e-4f);
}
[Test] public void ScoutPosition_DiagonalEndsAcrossAtItsNewHeight()
{
    Vector2 p = EnemyBehaviour.ScoutPosition(new Vector2(3f, 2f), -3f, false, 6f, 1f);
    Assert.AreEqual(-6f, p.x, 1e-4f); Assert.AreEqual(-1f, p.y, 1e-4f);
}
[TestCase(3f)] [TestCase(0f)]
public void ScoutPosition_VerticalKeepsItsSide(float x)
{
    Vector2 p = EnemyBehaviour.ScoutPosition(new Vector2(x, -2f), 4f, true, 6f, 1f);
    Assert.AreEqual(x, p.x, 1e-4f); Assert.AreEqual(2f, p.y, 1e-4f);
}
```

In `LevelBlockTests`, add `Spawn_MirrorKeepsTheClimb`: a mirrored slot at (−3, −2) with `climb` 4 and `holdSide` on an `EnemyBehaviour` prefab spawns at X 3, and its private `climb` is 4 and `holdSide` is true.

In `EncounterBuilderTests`, add `ScoutsOfAWaveNeverBunchUp`, with the block paths as test cases (`B03`, `B07`). For each pair of Scouts in a wave and 101 progress steps from 0 to 1, the distance between their `ScoutPosition` values (cross width 6) is at least 1.5, and both end heights are within ±2.1.

- [ ] **Step 2:** Run `EnemyBehaviourTests`, `LevelBlockTests` and `EncounterBuilderTests`. Expect a compile error for the missing members. After adding only the members, `B07` must fail the separation test.
- [ ] **Step 3: Implement.** Both axes use the existing `SmoothStep`. A vertical Scout does not bank. Warning, firing and phase code stay as they are.
- [ ] **Step 4: Fix B07** with `Scout(0.4f, 1.7f, prize: laser)`, `Scout(-3.1f, -1.9f)` and `Scout(3.1f, 0.9f, -1.8f)`. Z stays 64.
- [ ] **Step 5:** Run the three classes plus `Phase3BBuilderTests`. Expect all to pass.
- [ ] **Step 6:** Commit the code, the regenerated prefabs, the spec and this plan: `feat(f8b): trayectorias de Scout por oleada y B07 sin cruces a la misma altura`.

---

### Task 2: Placement rules and sector 1 (B04–B06)

**Files:**
- Create: `Assets/OrbitalEncounters/Editor/RouteRulesTests.cs`, `Assets/OrbitalEncounters/Blocks/B04.prefab`, `B05.prefab`, `B06.prefab`
- Modify: `EncounterBuilder.cs`, `EncounterBuilderTests.cs`

**Interfaces, produced:**
- `public static string EncounterBuilder.BlockPath(int number)` returns `Blocks/BNN.prefab` with two digits. `B03Path` and `B07Path` remain.
- `public static readonly int[] EncounterBuilder.Numbers`, the blocks built so far. `GeneratedPrefabs` follows from it.
- `static void OreRow(GameObject root, int index, float z, float side)`, taken from the `B03` loop. Names stay `Ore{index}A/B/C`, so `B03` does not change.
- `static void Gate(GameObject root, bool high, float z)`. `B07` keeps its child name `Gate`. New gates are `Gate{z:0}`.

- [ ] **Step 1: Write the failing rules** in `RouteRulesTests`, one test case per block in `Numbers`. Read scenery from the `TileCreator` in a preview of `SampleScene`.

| Test | Assertion |
|---|---|
| `HasItsPlannedEnemies` | Scout, Sentry and Charger counts equal the spec table (`B03` 2/0/0, `B07` 3/0/0) |
| `ScoutsFlyInTheOpen` (not `B07`) | From wave Z to Z + 20: no gate and no ore. For Scouts that cross, also no gallery and no scenery child named `*Clutch*`. Vertical Scouts may fly in tunnels but keep X within ±3. No gate in the 20 u before. Covers the next block when the span passes 150 |
| `GatesStayOutOfTunnels` | No gate Z inside the scenery's gallery |
| `SentriesAreInView` | No ore between wave Z − 29 and wave Z of a Sentry |
| `OreRowsKeepALane` | Each `Ore{n}` group leaves 11 free tenths, reusing the sweep of `B03_KeepsItsLanesWhenTheRouteMovesTheOre` at the block's real origin |
| `NeverMoreThanFiveEnemies` (whole route) | For ship Z 0 to 2400 in steps of 1, live enemies ≤ 5. A wave lives from Z − 29 to Z + 21 for Scouts and Z + 2 for the others |
| `ConsecutiveScoutWavesDiffer` (whole route) | Classify each slot as level, diagonal or vertical, plus its entry side. Consecutive new waves with Scouts never have the same combination, counting repeats |

Failure messages include the block number. Move the sweep helpers (`RouteObstacles`, `Clears`) where both test classes can use them. Extend `Blocks_MeetTheContractWithA`, `ScoutsOfAWaveNeverBunchUp` and the lab link test to all of `Numbers`.

- [ ] **Step 2:** Add 4, 5 and 6 to `Numbers` and run both classes. Expect failures for the missing blocks.
- [ ] **Step 3: Build the blocks.** `S` is `Scout(x, y, climb, holdSide)`. `v` marks `holdSide`.

| Block | Obstacles | Waves |
|---|---|---|
| B04 | Ore 70, side −1 | 45: Sentry (2.8, −1.8) bomb · 105: Sentry (−2.8, −1.8), S(−3.2, 1.5), S(3.4, −1.3) |
| B05 | Ore 24, side −1 · Ore 72, side 1 | 62: Sentry (2.8, −1.8) laser · 86: S(3.2, 1.9, −1.6), S(−3.4, −1.6) · 126: S(3, 2, −4, v), S(−3.2, 1.7) |
| B06 | Ore 24, side 1 · High gate 140 | 70: Charger (0, 0) · 96: S(−3, 1.4) shield, S(−6.5, −0.8) |

- [ ] **Step 4:** Run both classes. Expect all to pass. If a rule fails, move positions and keep the spec's counts and patterns.
- [ ] **Step 5:** Commit: `feat(f8b): encuentros B04 a B06 y reglas de colocación`.

---

### Task 3: Sector 2 (B08–B12)

**Files:** Modify `EncounterBuilder.cs`. Create `B08.prefab`–`B12.prefab`.

**Interfaces, consumed:** `Scout`, `Sentry`, `Charger`, `Gate`, `Numbers` and `RouteRulesTests`.

- [ ] **Step 1:** Add 8–12 to `Numbers`. Run `RouteRulesTests` and see the missing blocks fail.
- [ ] **Step 2: Build the blocks.**

| Block | Obstacles | Waves |
|---|---|---|
| B08 | High gate 30 · Low gate 62 | 92: Sentry (2.8, −1.8) · 118: S(−3, 2), S(3.4, 0.2), S(−5, −1.6) |
| B09 | – | 50: Sentry (−2.8, −1.8), S(3.2, 1.5) · 95: Sentry (2.8, −1.8), S(−3.2, 1.9), S(3.2, −1.9, 1.3), S(3, 2.1, −3.4, v) |
| B10 | Low gate 20 · High gate 126 | 75: Charger (0, 0) bomb, S(3, −1.9, 3.8, v) · 147: S(−2.8, −2, 4, v), S(2.8, 2, −4, v) |
| B11 | – | 45: Charger (−2, 1) · 65: Charger (2, −1), S(3.2, 1.9, −2.5) · 95: S(−3.2, 2.1, −2.2), S(−3.4, 0.1, −2.2) · 125: S(−3, −2, 4, v), S(3.2, −1.7) |
| B12 | – | 40: Sentry (2.8, −1.8), S(−3.2, −0.5, 2.4) · 95: Sentry (−2.8, −1.8), S(3.2, 1.6) shield, S(−3.4, −1.2) |

- [ ] **Step 3:** Run `RouteRulesTests` and `EncounterBuilderTests`. Expect all to pass.
- [ ] **Step 4:** Commit: `feat(f8b): encuentros B08 a B12`.

---

### Task 4: Sector 3 (B13–B16)

**Files:** Modify `EncounterBuilder.cs`, `RouteRulesTests.cs`. Create `B13.prefab`–`B16.prefab`.

**Interfaces, consumed:** as in Task 3, plus `OreRow`.

- [ ] **Step 1: Add the failing tests**, and 13–16 to `Numbers`.
  - `TheRouteHasSeventyEnemies`: the blocks linked in `LabOrbital` add up to 50 Scouts, 12 Sentries and 8 Chargers.
  - `BothCheckpointsStartSafe`: in `B07` and `B13`, the first wave Z − 29 is at least 35 and no hazard is before Z 35. The laser drops in the first wave.
  - `TheArenaStartsEmpty`: in `B16`, every wave has passed before Z 150 (Z + 21 for Scouts, Z + 2 for the others).
- [ ] **Step 2:** Run `RouteRulesTests`. Expect the three tests and the missing blocks to fail.
- [ ] **Step 3: Build the blocks.**

| Block | Obstacles | Waves |
|---|---|---|
| B13 | – | 70: Charger (0, 0) laser · 124: S(−3.2, −1.9, 1.6), S(3.4, 1.6) |
| B14 | Ore 25, side −1 · 45, side 1 · 84, side −1 | 75: Sentry (2.8, −1.8) · 115: Sentry (−2.8, −1.8), S(3, −1.2), S(6.5, 1) |
| B15 | – | 30: Charger (0, 0) · 62: Sentry (2.8, −1.8), S(3, −2, 4, v), S(−3.2, −1.7) · 84: Charger (−2, 0), S(3.2, 1.7) · 115: S(3.2, −2.1, 2.2), S(3.4, −0.1, 2.2) |
| B16 | Low gate 130 | 22: S(3.2, −1.9), S(−3.2, 1.9, −1.3), S(−3, −2.1, 3.4, v) · 70: Sentry (2.8, −1.8) · 95: Charger (0, 0) shield, S(−3, 1.9, −3.8, v) |

- [ ] **Step 4:** Run `RouteRulesTests` and `EncounterBuilderTests`. Expect all to pass, with every slot from B03 to B16 linked in `LabOrbital`.
- [ ] **Step 5:** Commit: `feat(f8b): encuentros B13 a B16, 70 enemigos en el recorrido`.

---

### Task 5: Full check, playtest and handoff

**Files:**
- Modify: `docs/asset-guide.md`, `ROADMAP.md` (status line, 8B and the enemy table: 50 Scouts, 12 Sentries, 8 Chargers, 70 in total)
- Create: `docs/superpowers/specs/2026-12-15-f8b-recorrido-handoff.md`

- [ ] **Step 1:** Run the full suite twice. Expect zero failures and no new changes in `git status` after the second run.
- [ ] **Step 2:** Render each block from B04 to B16, and B07, with its scenery from the flight camera, using a temporary editor script that is not committed. Look for enemies or gates inside walls, and fix what appears.
- [ ] **Step 3:** The user plays `LabOrbital`: sector 1 from key 0, sector 2 from key 1, sector 3 from key 2, then one full run with only the basic laser. Adjust positions and rerun the tests.
- [ ] **Step 4:** Write the handoff for A in Spanish: run *Link available orbital encounters* in `SampleScene`, the rules that depend on tunnels and rings, the B07 change, and what was and was not played. Update the guide and the roadmap.
- [ ] **Step 5:** Commit: `docs(f8b): entrega a A y estado del plan`. Ask the user before pushing or opening a PR.
