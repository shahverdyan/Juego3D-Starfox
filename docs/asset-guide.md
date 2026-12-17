# Asset guide: where to swap sounds, music, models, materials and effects

This guide lists every asset that gives the game its look and sound, what uses it, and how to replace it with your own
file. Paths are relative to the project root. "Object.field" names the GameObject (in a scene) or prefab, then the
component field you see in the Inspector.

## Read this first: two kinds of asset

**Hand-placed assets** (marked **Manual** below). Someone placed them in a scene or prefab by hand: the ship, the
music, the UI sounds, A's effects. There are two ways to swap one:

- **Replace the file in place.** Close Unity. Copy your file over the old one, keeping the same name and extension
  (for example your laser sound saved as `Assets/Audio/PulseLaser.wav`). Leave the `.meta` file alone. Unity keeps
  the same ID, so every scene and prefab that used the old file now uses yours. This is the quickest way.
- **Point the field at a new file.** Import your file anywhere under `Assets/`, select the object, and drag the file
  onto the field in the Inspector. Save the scene or prefab.

**Generated assets** (marked **Builder** below). B's editor tools create these from code. They are rewritten every
time a builder runs, through the *Tools → Brecha → Build Phase-2B / 3B / 4B* menus, **and every time the EditMode
tests run**, because the tests run the builders. If you overwrite one of these files or edit its prefab by hand, the
next build or test run silently puts the original back. To swap one for good:

1. Put your file in a folder of its own, for example `Assets/Audio/Custom/MyEnemyHit.wav`. Do not use the generated
   folders (`Assets/Audio/Enemies`, `Assets/Audio/Level`, `Assets/Audio/Boss`).
2. In the builder line given in the table, replace the path constant with your path as a string, for example
   `Asset<AudioClip>(ToneSynth.EnemyHitPath)` → `Asset<AudioClip>("Assets/Audio/Custom/MyEnemyHit.wav")`.
3. Run the matching *Tools → Brecha → Build …* menu.
4. If the table names a **test that pins it**, change the expected path in that test the same way. Otherwise that test
   fails and tells you which value it expected.

Generated **materials** are a special case. The builder only resets four values on them: base colour, metallic,
smoothness and emission colour. Anything else you set on the `.mat` file, such as a texture in *Base Map* or a normal
map, survives rebuilds. To change the colour itself, edit the hex value in the builder line.

**Lab scenes.** `LabB`, `LabBlocks` and `LabBoss` are test copies of `SampleScene`. A change to the ship in
`SampleScene` does not reach them, and it doesn't need to: the game only uses `SampleScene`.

---

## 1. Music

| Asset | Current file | Used by | Kind | How to change |
|---|---|---|---|---|
| Level music (menu, route and result screens) | `Assets/Audio/Music/LevelTheme.ogg` | `SampleScene` → **Main Camera**, first **and** third AudioSource | Manual | Set the new clip on both sources. The volume is `MusicPlayer.levelVolume`, not the one on the AudioSource. `levelEnd` is the second where the track starts again: set it to the clip length minus `loopFade` if the new track does not fade out. Update the credits screen. |
| Boss music (only during the Warden fight) | `Assets/Audio/Music/BossTheme.WAV` | `SampleScene` → **Main Camera**, second AudioSource | Manual | Keep *Loop* ticked and *Play On Awake* unticked. The volume is `MusicPlayer.bossVolume`. Update the credits screen. |

## 2. Ship sounds (player)

All of these are fields on the **Ship** object in `SampleScene`.

| Asset | Current file | Used by | Kind |
|---|---|---|---|
| Laser shot | `Assets/Audio/PulseLaser.wav` | Ship → `PlayerWeapons.laserSound` (played at 72 % volume in code) | Manual |
| Bomb launch | `Assets/Audio/LaunchOrb.wav` | Ship → `PlayerWeapons.launchSound` | Manual |
| Bomb with no charges | `Assets/Audio/EmptyCell.wav` | Ship → `PlayerWeapons.emptySound` | Manual |
| Ship takes a hit | `Assets/Audio/ShieldHit.wav` | Ship → `FlightFeedback.hitSound` | Manual |
| Ship explodes | `Assets/Audio/Breakup.wav` | Ship → `FlightFeedback.explosionSound` (**also** the enemy death explosion, see section 5) | Manual |
| Barrel roll | `Assets/Audio/Spin.wav` | Ship → `FlightFeedback.rollSound` | Manual |
| Bomb blast | `Assets/Audio/OrbBlast.wav` | `Assets/Prefabs/Combat/BombBlast.prefab`, AudioSource *Audio Resource* | Manual |
| Laser hitting something | `Assets/Audio/PulseImpact.wav` | `Assets/Prefabs/Combat/PulseHit.prefab`, AudioSource *Audio Resource* (the boss spark copies share it, see section 7) | Manual |

`Breakup.wav` plays both when the ship dies and when an enemy dies. To give them different sounds, import a second
file and drag it onto **one** of the two fields instead of replacing the shared file.

## 3. Menu and screen sounds

| Asset | Current file | Used by | Kind |
|---|---|---|---|
| Button click | `Assets/Presentation/Select.wav` | `SampleScene` → **Game UI** → `GameUI.selectSound` | Manual |
| Victory jingle | `Assets/Presentation/Victory.wav` | Game UI → `GameUI.victorySound` | Manual |
| Defeat jingle | `Assets/Presentation/Defeat.wav` | Game UI → `GameUI.defeatSound` | Manual |

## 4. Enemy sounds (generated)

The builder for all of these is `Assets/Editor/Phase2BBuilder.cs`, rebuilt from *Tools → Brecha → Build Phase-2B
Prefabs*. The sounds are synthesised by `Assets/Editor/ToneSynth.cs` and `Assets/Editor/LevelSounds.cs`.

| Asset | Current file | Used by | Builder line to change | Test that pins it |
|---|---|---|---|---|
| Warning before a shot (Scout, Sentry) | `Assets/Audio/Enemies/EnemyWarn.wav` | Scout, Sentry → `EnemyTelegraph.warnClip` | `Phase2BBuilder.cs:85` (default `warnClipPath`) | `Phase2BBuilderTests.cs:46-47` (`TestCase` values) |
| Charger rev-up warning | `Assets/Audio/Enemies/ChargerWarn.wav` | Charger → `EnemyTelegraph.warnClip` | `Phase2BBuilder.cs:184` | `Phase2BBuilderTests.cs:48` |
| Enemy shot (also used by the boss) | `Assets/Audio/Enemies/EnemyShot.wav` | Scout/Charger/Sentry → `EnemyBehaviour.shotClip`; Warden → `BossController.shotClip` | `Phase2BBuilder.cs:116` and `Phase4BBuilder.cs:153` | — |
| Enemy shot hitting the ship or a wall | `Assets/Audio/Enemies/EnemyShotHit.wav` | `EnemyShot.prefab` → `EnemyShot.impactSound` | `Phase2BBuilder.cs:146` | — |
| Laser hitting an enemy (short tick) | `Assets/Audio/Enemies/EnemyHit.wav` | Scout/Charger/Sentry → root `ImpactFeedback.clip` | `Phase2BBuilder.cs:102` | `Phase2BBuilderTests.cs:280` |
| Ship colliding with an enemy (thud) | `Assets/Audio/Level/HazardHit.wav` | Scout/Charger/Sentry → child **ContactFeedback** → `ImpactFeedback.clip` | `Phase2BBuilder.cs:106` | `Phase2BBuilderTests.cs:289` |

To keep a generated sound but make it louder or quieter, change the `volume` value on the same builder line instead.

## 5. Level sounds and effects (generated)

The builder for these is `Assets/Editor/Phase3BBuilder.cs`, rebuilt from *Tools → Brecha → Build Phase-3B*.

| Asset | Current file | Used by | Builder line to change | Test that pins it |
|---|---|---|---|---|
| Pickup collected | `Assets/Audio/Level/PickupCollect.wav` | SupplyRing, LaserUpgrade, BombCell → `Pickup.collectClip` | `Phase3BBuilder.cs:152` | — |
| Pickup with no effect (already full) | `Assets/Audio/Level/PickupNoEffect.wav` | same three → `Pickup.noEffectClip` | `Phase3BBuilder.cs:153` | — |
| Checkpoint crossed | `Assets/Audio/Level/Checkpoint.wav` | `CheckpointArch.prefab` → `CheckpointArch.crossClip` | `Phase3BBuilder.cs:302` | — |
| Ship hitting a rock, gate or pillar | `Assets/Audio/Level/HazardHit.wav` | GateHigh, GateLow, HazardPillar, OreHazard0/1, RockHazard6/7/11 → `ImpactFeedback.clip` | `Phase3BBuilder.cs:223` | `Phase3BBuilderTests.cs:350` |
| Spark on that hit | `Assets/Prefabs/Level/HazardSpark.prefab` | same objects → `ImpactFeedback.effect` | the prefab is built by `Assets/Editor/FeedbackAssets.cs:15` (colour `#FFE9A8`); the effect is wired at `Phase3BBuilder.cs:222` | `Phase3BBuilderTests.cs:349`, `FeedbackAssetsTests` |
| Pickup bursts (green, cyan, violet) | `Assets/Prefabs/Pickups/*Burst.prefab` | each pickup → `Pickup.burst` | `Phase3BBuilder.cs:73-75` (colour comes from the pickup material) | `Phase3BBuilderTests` (`Bursts_…`) |
| Enemy death explosion (and its sound) | `Assets/Prefabs/Combat/TargetBreak.prefab` (its AudioSource plays `Breakup.wav`) | every enemy → `EnemyHealth.destructionEffect` | **Manual**: edit the prefab, or point `BuilderKit.TargetBreakPath` (`BuilderKit.cs`) at your own prefab | `Phase2BBuilderTests` (`TargetBreakIsUntouched`) |
| Boss meltdown: arm blasts, unstable core, final blast | `Assets/Prefabs/Boss/WardenArmBlast.prefab`, `WardenOverload.prefab`, `WardenMeltdown.prefab` | Warden → `BossController.explosionEffect`, `overloadEffect`, `finalEffect` | `Assets/Editor/BlastBuilder.cs` (colours in `BuildAll`, sizes and times in each `Build…`) | `BlastBuilderTests` |

## 6. Boss sounds (generated)

The builder for these is `Assets/Editor/Phase4BBuilder.cs`, rebuilt from *Tools → Brecha → Build Phase-4B*. The
sounds come from `Assets/Editor/BossSounds.cs`. Every field is on `Assets/Prefabs/Boss/Warden.prefab`.

| Asset | Current file | Field | Builder line to change | Test that pins it |
|---|---|---|---|---|
| Boss enters | `Assets/Audio/Boss/BossEnter.wav` | `BossController.enterClip` | `Phase4BBuilder.cs:152` | — |
| Plates open | `Assets/Audio/Boss/PlateOpen.wav` | `BossController.openClip` | `Phase4BBuilder.cs:153` | — |
| Boss explodes | `Assets/Audio/Boss/BossExplode.wav` | `BossController.explodeClip` | `Phase4BBuilder.cs:154` | — |
| Fury roar (below half health) | `Assets/Audio/Boss/FuryRoar.wav` | `BossController.furyClip` | `Phase4BBuilder.cs:154` | — |
| Attack warning | `Assets/Audio/Boss/BossWarn.wav` | `EnemyTelegraph.warnClip` | `Phase4BBuilder.cs:142` | — |
| Laser blocked by a plate | `Assets/Audio/Boss/PlateBlock.wav` | each plate → `ArmorPlate.blockClip` | `Phase4BBuilder.cs:175` | — |
| Core takes damage | `Assets/Audio/Boss/CoreHit.wav` | Core → `ImpactFeedback.clip` | `Phase4BBuilder.cs:133` | `BossTests/Phase4BBuilderTests.cs:98` |

## 7. Visual effects

| Asset | File | Used by | Kind | How to change |
|---|---|---|---|---|
| Laser impact spark | `Assets/Prefabs/Combat/PulseHit.prefab` | Ship's laser; enemy `ImpactFeedback.effect` (`Phase2BBuilder.cs:101`); `EnemyShot.impactEffect` | Manual | Edit the prefab's particle system. |
| Ship hit ring | `Assets/Prefabs/Combat/ContactPulse.prefab` (material `Assets/Materials/ContactPulse.mat`) | Ship → `FlightFeedback.contactPulse` (and the barrel-roll pulse) | Manual | Edit the prefab or the material. |
| Bomb projectile / blast | `Assets/Prefabs/Combat/PulseBomb.prefab`, `BombBlast.prefab` | Ship → `PlayerWeapons.bombPrefab`; the bomb spawns the blast | Projectile: manual. Blast: builder | Change the blast in `Assets/Editor/BlastBuilder.cs`, then *Tools → Brecha → Build explosions*. |
| Boss sparks: plate (blocked), core (damage), muzzle flash | `Assets/Prefabs/Boss/PlateSpark.prefab`, `CoreSpark.prefab`, `MuzzleFlash.prefab` | Warden | Builder | They are copies of `PulseHit` made once; the builder recolours them on every run. Change the hex at `Phase4BBuilder.cs:51-53`. To start a copy again from a new `PulseHit`, delete it and rebuild. |
| Every small spark's look | `Assets/Materials/IonSpark.mat` | all the spark and burst prefabs above | Manual | It is opaque and has no texture, so large particles show as squares. Give it a soft round particle texture (and a transparent particle shader) to allow bigger sparks. |
| Ship engine trails | `Assets/Materials/IonTrail.mat` | `SampleScene` → **Ion trail 0**, **Ion trail 1** | Manual | Edit the material. |

## 8. Models and textures

| Asset | File | Used by | Kind | How to change |
|---|---|---|---|---|
| Player ship model | `Assets/Models/ship.fbx` | `SampleScene` → **Ship** (a model instance; colliders and scripts sit on it) | Manual | Replace the `.fbx` in place with the same name. Check the scale and that the nose faces +Z. A different hierarchy can break the references inside the Ship object, so test the hit box and trails afterwards. |
| Ship colour | `Assets/Materials/ShipColorMat.mat` | Ship renderer | Manual | Edit the material or add a texture. |
| Rock models | `Assets/Models/asteroid6.fbx`, `asteroid7.fbx`, `asteroid11.fbx` | `Assets/Prefabs/asteroid*.prefab` (scenery), `RockHazard6/7/11.prefab` (obstacles) | Manual | Replace each `.fbx` in place. The obstacle hit box is a sphere on `RockHazard*`, so check that it still matches. |
| Rock texture | `Assets/Textures/asteroid6_Image_0.png` | `Assets/Materials/AsteroidMat.mat` (rocks), `Assets/Presentation/Drift.mat` (floating menu rocks) | Manual | Replace the `.png` in place. `asteroid7_Image_0.png` and `asteroid11_Image_0.png` are unused. |
| Skybox (in game) | `Assets/Textures/cubemap.png` | `Assets/Materials/SkyboxMat.mat` → *Lighting → Environment → Skybox* | Manual | Replace the `.png` in place (same layout), or assign another skybox material in the Lighting window. |
| Menu background (the "Cobalt horizon") | `Assets/Presentation/OrbitalDawn.mat` (shader `Assets/Presentation/MenuSky.shader`) | `SampleScene` → **Cobalt horizon** | Manual | Change the material's colours, or give that object another material or an image. |
| Beacons along the route | `Assets/Prefabs/Level/RouteBeacon.prefab` (model `RouteBeacon.fbx`) | the level-block prefabs | Builder | Change the model, see section 10. A's older `Assets/Prefabs/Beacon.prefab` is only used by the unused `Tile1–4`. |
| UI font | Unity's default font | the `Text` components under **Game UI** in `SampleScene` (menu, HUD, end screens, credits) | Manual | Import a `.ttf`/`.otf` and drag it onto each `Text` component's *Font* field. |

## 9. Generated colours (enemies, level pieces, boss)

These materials are generated: the builder rewrites their base colour, metallic, smoothness and emission on every run.
Change the hex value on the line given, or add a texture to the `.mat` (it survives).

| Material | Used by | Builder line |
|---|---|---|
| `Assets/Materials/Enemies/EnemyIvory.mat` | boss rim | `Phase2BBuilder.cs:68` |
| `Assets/Materials/Enemies/EnemyThreat.mat` | enemy eyes and warning glow | `Phase2BBuilder.cs:72` |
| `Assets/Materials/Enemies/EnemyShotGlow.mat` | enemy shots | `Phase2BBuilder.cs:74` |
| `Assets/Materials/Level/PickupGreen.mat`, `PickupCyan.mat`, `PickupViolet.mat` | bursts of the shield, laser and bomb pickups (the pickups carry their colour painted on the mesh) | `Phase3BBuilder.cs:110-112` |
| `Assets/Materials/Level/StripeYellow.mat` | warning stripes on the boss | `Phase3BBuilder.cs:113` |
| `Assets/Materials/Level/ArchCyan.mat` | checkpoint arch lights | `Phase3BBuilder.cs:114` |
| `Assets/Materials/Boss/BossCore.mat`, `BossCrownTip.mat` | boss core and crown tips | `Phase4BBuilder.cs:66-68` |

## 10. Models and shapes built from code

Enemies and the boss use meshes modelled by a Blender script. Their hull colours are painted on the mesh and shown by
A's `Assets/OrbitalWorld/Alloy.mat`, so there is no hull colour to change in a builder.

| Model | File | Source |
|---|---|---|
| Scout, ore rocks, gate shutters and gantry | `Assets/OrbitalPreview/Models/` | A's `ArtSource/Orbital/dock.py` |
| Scout lit edges, Sentry and its pad, Charger, Warden, hazard posts, checkpoint gateway, beacons, pickups, explosion shapes and wreckage | `Assets/OrbitalEncounters/Models/` | `ArtSource/Encounters/encounters.py` |

To change one of B's models, edit its section in the script and export again with Unity closed:

```
"C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup --python ArtSource/Encounters/encounters.py -- Assets/OrbitalEncounters/Models
```

Add a folder at the end of that command to also get review renders. Keep each model's pivot and size: the hit boxes,
muzzles and warning lights are set in `Phase2BBuilder.cs`, `Phase3BBuilder.cs` and `Phase4BBuilder.cs`, and the tests check that they fit.
The eyes and crown lights stay separate spheres because the code makes them pulse before an attack.

Blocks `B03` to `B16` come from `Assets/OrbitalEncounters/Editor/EncounterBuilder.cs`, rebuilt from *Tools → Brecha →
Build Phase-6B Encounters*. Add enemies to a block with `Phase3BBuilder.Wave`: a Sentry stands on the road if the
scenery has one there, and otherwise brings a floor pad that appears with it.

## After any swap

1. Close Unity if you replaced files in place, then reopen it so the files are imported again.
2. If you changed a builder, run its *Tools → Brecha → Build …* menu and then the EditMode tests (*Window → General →
   Test Runner*).
3. Play `SampleScene` once from the menu to the boss and listen for the sounds you changed.
4. Commit the new files **with their `.meta` files**.
