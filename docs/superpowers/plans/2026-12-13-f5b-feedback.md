# Fase 5 B · Respuesta audiovisual compartida · Plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Que obstáculos, enemigos (impacto, contacto y muerte) y jefe respondan con partícula y sonido mediante un único `ImpactFeedback` ligero.

**Architecture:** `ImpactFeedback` pasa a `Assets/Scripts/Feedback/` y se generaliza: se dispara solo con `EnemyHealth.Hit` o con `Play(point)`. `RockHazard`, `SolidHazard` y `EnemyBehaviour` lo llaman cuando su daño se aplica. Los builders de F2 y F3 generan los sonidos, `HazardSpark`, `EnemyBreak` y el cableado. No se edita YAML a mano.

**Tech Stack:** Unity 6000.5.0f1, C#, URP, NUnit EditMode, builders de Editor (`BuilderKit`, `ToneSynth`).

**Spec:** [docs/superpowers/specs/2026-12-13-f5b-feedback-design.md](../specs/2026-12-13-f5b-feedback-design.md)

## Global Constraints

- No editar YAML de escenas ni prefabs. Todo se hace con los builders y la API del Editor.
- No modificar `Combat/TargetBreak.prefab`, `PlayerHealth`, `EnemyHealth`, `FlightFeedback`, `PlayerWeapons`, `SampleScene.unity` ni nada de A, salvo el campo opcional de `RockHazard.cs` y sus tres prefabs (aviso a A en el contrato).
- Sin gestor global, sin sacudidas de cámara y sin cambios de daño ni de comportamiento.
- Sonidos generados y deterministas: reconstruir dos veces deja los mismos bytes en todos los archivos generados.
- Cada asset se versiona con su `.meta`. Los commits van sin líneas de coautoría ni «Generated with».
- Ejecutar la suite completa regenera `LabB.unity` y `LabBlocks.unity`. Descartarlos con `git checkout` salvo que la tarea los cambie a propósito.

## Comandos

Unity no puede tener el proyecto abierto mientras se ejecutan estos comandos.

```bash
UNITY="/c/Program Files/Unity/Hub/Editor/6000.5.0f1/Editor/Unity.exe"
SCR="C:/Users/Cristian Conrado/AppData/Local/Temp/claude/s/336405179062/scratchpad"
```

- **Tests:** `"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode -testResults "$SCR/results.xml" -logFile "$SCR/test.log"`. Añadir `-testFilter "<Clase>"` para un grupo. Se considera superado con exit 0 y `result="Passed"` en `results.xml`.
- En EditMode no se ejecuta `Awake`: usar `TestUtil.Awake(component)`. `Time.time` no avanza en EditMode.

## Review Focus

1. **Una bomba alcanza a un enemigo varias veces en el mismo paso** → un solo sonido. Lo cubre el test `Play_GroupsCallsWithinMinInterval` (Task 1).
2. **Golpe durante el giro, con la nave protegida** → el obstáculo no responde. Lo cubren los tests `*_ProtectedShipGivesNoFeedback` (Task 2).
3. **El núcleo del jefe sigue respondiendo a cada impacto** tras el traslado y el `minInterval`. Lo cubre el test `CoreHitGivesItsOwnFeedback`, ya existente, que debe seguir pasando (Task 1).
4. **Obstáculo o enemigo sin `ImpactFeedback` asignado** (prefabs antiguos, escenas de laboratorio) → hace daño igual, sin excepciones. Lo cubre el test `*_WithoutFeedbackStillDamages` (Task 2).
5. **Reconstruir no es determinista** al tocar prefabs de A con `LoadPrefabContents` → mismos hashes. Lo cubre el test `RockPrefabsRebuildIdentically` (Task 4).

---

### Task 1: `ImpactFeedback` compartido

**Files:**
- Move: `Assets/Scripts/Boss/ImpactFeedback.cs` (+ `.meta`) → `Assets/Scripts/Feedback/ImpactFeedback.cs` (+ `.meta`) con `git mv`. Crear también `Assets/Scripts/Feedback.meta`; Unity lo genera al importar, así que hay que versionarlo.
- Modify: `Assets/Scripts/Feedback/ImpactFeedback.cs`, `Assets/Scripts/Enemies/EnemyHitReaction.cs:4` (quitar el comentario «can become the shared ImpactFeedback in F5»).
- Test: `Assets/Editor/Tests/ImpactFeedbackTests.cs`

**Interfaces:**
- Produces:
  - `public class ImpactFeedback : MonoBehaviour`, con campos serializados `effect` (`ParticleSystem`), `voice` (`AudioSource`), `clip` (`AudioClip`), `pitch` (`Vector2`, por defecto (0.95, 1.1)), `volume` (`float` en [0, 1], por defecto 1) y `minInterval` (`float` ≥ 0, por defecto 0.05).
  - `public int Hits { get; }`.
  - `public void Play(Vector3 point)` llama a `Play(point, Time.time)`.
  - `public bool Play(Vector3 point, float now)` devuelve `false` si `Hits > 0 && now - lastAt < minInterval`. Si no, cuenta, instancia `effect` en `point` sin padre y reproduce `clip`: `voice.PlayOneShot(clip, volume)` con un pitch aleatorio en `pitch` si hay `voice`, o `AudioSource.PlayClipAtPoint(clip, point, volume)` si no lo hay.
- En `Awake`, `TryGetComponent(out EnemyHealth)` y suscripción `Hit += Play`; en `OnDestroy`, desuscripción. Se quita `[RequireComponent]`.

- [ ] **Step 1: Escribir los tests que fallan**

```csharp
// ImpactFeedbackTests: GameObjects creados en el test y destruidos en TearDown
[Test] public void Play_CountsAndSpawnsEffect()       // effect = un ParticleSystem de un GO temporal
{   Assert.IsTrue(fb.Play(Vector3.one, 10f)); Assert.AreEqual(1, fb.Hits);
    Assert.AreEqual(2, Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length); } // original + copia
[Test] public void Play_GroupsCallsWithinMinInterval()
{   fb.Play(Vector3.zero, 10f); Assert.IsFalse(fb.Play(Vector3.zero, 10.03f));
    Assert.IsTrue(fb.Play(Vector3.zero, 10.06f)); Assert.AreEqual(2, fb.Hits); }
[Test] public void SubscribesToEnemyHealthHit()      // EnemyHealth + ImpactFeedback, ambos con TestUtil.Awake
{   health.TakeDamage(5, Vector3.zero); Assert.AreEqual(1, fb.Hits); }
[Test] public void WorksWithoutEnemyHealthOrVoice()  // solo ImpactFeedback, clip asignado y voice nulo
{   Assert.DoesNotThrow(() => fb.Play(Vector3.zero, 1f)); Assert.AreEqual(1, fb.Hits); }
```

- [ ] **Step 2: Ejecutar `-testFilter ImpactFeedbackTests`.** Se espera un fallo de compilación porque `Play` no existe.
- [ ] **Step 3: Mover el archivo con `git mv` (script y `.meta`) e implementar las interfaces de arriba.**
- [ ] **Step 4: Ejecutar `ImpactFeedbackTests`, `BossControllerTests` y `Phase4BBuilderTests`.** Se espera PASS en los tres. `CoreHitGivesItsOwnFeedback` y `CoreHitsHaveTheirOwnSparkAndSound` no cambian.
- [ ] **Step 5: Commit** `feat(f5b): ImpactFeedback compartido en Scripts/Feedback`

### Task 2: Obstáculos y contactos de enemigo llaman a `ImpactFeedback`

**Files:**
- Modify: `Assets/Scripts/RockHazard.cs`, `Assets/Scripts/Level/SolidHazard.cs`, `Assets/Scripts/Enemies/EnemyBehaviour.cs`
- Test: `Assets/Editor/Tests/LevelPieceTests.cs`, `Assets/Editor/Tests/EnemyBehaviourTests.cs`

**Interfaces:**
- Consumes: `ImpactFeedback.Play(Vector3)` y `Hits` (Task 1).
- Produces:
  - Campo `[SerializeField] ImpactFeedback feedback;` en `RockHazard` y en `SolidHazard`.
  - Campo `[SerializeField] ImpactFeedback contactFeedback;` en `EnemyBehaviour`.
  - Cada uno llama a `Play(contact)` solo si `TakeDamage` devolvió `true`.
  - `RockHazard` gana `public bool Touch(Rigidbody body)`, igual que `SolidHazard`, para poder probarlo sin física. `OnTriggerEnter` delega en él. El punto de contacto sigue siendo `ClosestPoint` como hoy.
  - `EnemyBehaviour` gana `public bool Contact(Rigidbody body)`, que contiene la lógica actual de `OnTriggerEnter` (incluido `contactDone`).

- [ ] **Step 1: Escribir los tests que fallan.** Helpers: nave viva con Rigidbody (`Ship(alive: true)` en `LevelPieceTests`) y un `ImpactFeedback` con `TestUtil.Awake` asignado por reflexión en el campo, como hacen otros tests.

```csharp
[Test] public void SolidHazard_DamageGivesFeedback()          { Assert.IsTrue(hazard.Touch(rb)); Assert.AreEqual(1, fb.Hits); }
[Test] public void SolidHazard_ProtectedShipGivesNoFeedback() { ship.Protect(1f); Assert.IsFalse(hazard.Touch(rb)); Assert.AreEqual(0, fb.Hits); }
[Test] public void SolidHazard_WithoutFeedbackStillDamages()  { Assert.IsTrue(hazard.Touch(rb)); Assert.AreEqual(75, ship.Shield); }
[Test] public void RockHazard_DamageGivesFeedback()           // RockHazard sobre un GO con SphereCollider; damage 25
[Test] public void RockHazard_ProtectedShipGivesNoFeedback()
[Test] public void RockHazard_WithoutFeedbackStillDamages()
// EnemyBehaviourTests
[Test] public void Contact_DamagesOnceAndGivesFeedbackOnce()  // dos Contact(rb): Shield 100 - contactDamage, Hits == 1
```

- [ ] **Step 2: Ejecutar `LevelPieceTests` y `EnemyBehaviourTests`.** Se espera FAIL porque `Touch` y `Contact` no existen.
- [ ] **Step 3: Implementar los tres cambios.** El daño, `Track` y el encogido no cambian.
- [ ] **Step 4: Ejecutar `LevelPieceTests`, `EnemyBehaviourTests` y `Phase2BBuilderTests`.** Se espera PASS.
- [ ] **Step 5: Commit** `feat(f5b): obstáculos y contactos de enemigo responden con ImpactFeedback`

### Task 3: Sonidos y `HazardSpark`

**Files:**
- Modify: `Assets/Editor/ToneSynth.cs` (añadir `EnemyHitPath` y `EnemyExplodePath`), `Assets/Editor/LevelSounds.cs` (añadir `HazardHitPath`).
- Create: `Assets/Editor/FeedbackAssets.cs`, `Assets/Audio/Enemies/EnemyHit.wav`, `Assets/Audio/Enemies/EnemyExplode.wav`, `Assets/Audio/Level/HazardHit.wav` y `Assets/Prefabs/Level/HazardSpark.prefab`, cada uno con su `.meta`.
- Test: `Assets/Editor/Tests/ToneSynthTests.cs`, `Assets/Editor/Tests/FeedbackAssetsTests.cs`

**Interfaces:**
- Produces:
  - `ToneSynth.EnemyHitPath = "Assets/Audio/Enemies/EnemyHit.wav"`, generado con `Sweep(0.08f, 700f, 350f, 0.002f, 0.05f, 0.25f)` y ganancia 0,5.
  - `ToneSynth.EnemyExplodePath = "Assets/Audio/Enemies/EnemyExplode.wav"`, generado con `Sweep(0.7f, 200f, 50f, 0.005f, 0.5f, 0.7f)` y ganancia 0,7.
  - `LevelSounds.HazardHitPath = "Assets/Audio/Level/HazardHit.wav"`, generado con `Sweep(0.2f, 180f, 70f, 0.002f, 0.12f, 0.5f)` y ganancia 0,6.
  - `public static class FeedbackAssets`, con `public const string HazardSparkPath = "Assets/Prefabs/Level/HazardSpark.prefab"` y `public static ParticleSystem HazardSpark()`, idempotente, que guarda con `BuilderKit.Save` y devuelve el prefab. Se llama fuera de cualquier otro `Save`.
  - Estructura de `HazardSpark`:
    - Raíz: destello amarillo `#FFD23F` con 1 partícula, `startLifetime` de 0,15 s, `startSize` 0,6 creciendo ×2,5 con `sizeOverLifetime` y alfa de 1 a 0.
    - Hijo `Sparks`: burst de 12 a 18 partículas con `IonSpark.mat`, vida de 0,2 a 0,4 s, velocidad de 3 a 7 y tamaño de 0,04 a 0,09.
    - Ambos con `loop = false`, `playOnAwake`, espacio `World` y `stopAction = Destroy` en la raíz.

- [ ] **Step 1: Escribir los tests que fallan**

```csharp
// ToneSynthTests (y lo mismo para LevelSounds en una carpeta temporal)
[Test] public void FeedbackSoundsAreWrittenAndDeterministic() // WriteAll dos veces: existen EnemyHit.wav y EnemyExplode.wav, mismos bytes
// FeedbackAssetsTests
[Test] public void HazardSparkIsSmallSelfCleaningBurst()
{   var ps = FeedbackAssets.HazardSpark(); Assert.IsFalse(ps.main.loop);
    Assert.AreEqual(ParticleSystemStopAction.Destroy, ps.main.stopAction);
    Assert.IsNotNull(ps.transform.Find("Sparks").GetComponent<ParticleSystem>());
    Assert.LessOrEqual(ps.main.startSize.constantMax, 0.6f); }
[Test] public void HazardSparkRebuildsIdentically()          // hash del .prefab antes y después de una segunda llamada
```

- [ ] **Step 2: Ejecutar `ToneSynthTests` y `FeedbackAssetsTests`.** Se espera FAIL.
- [ ] **Step 3: Implementar.** Seguir el patrón de `BossSounds.Write` y de `Phase3BBuilder.BuildBurst`.
- [ ] **Step 4: Ejecutar los mismos tests.** Se espera PASS. Comprobar que existen los `.wav` y el `.prefab` con su `.meta`.
- [ ] **Step 5: Commit** `feat(f5b): sonidos de impacto, explosión y golpe, y efecto HazardSpark`

### Task 4: Cableado en los builders

**Files:**
- Modify: `Assets/Editor/Phase2BBuilder.cs` y `Assets/Editor/Phase3BBuilder.cs`.
- Regenerated: `Assets/Prefabs/Enemies/{Scout,Charger,Sentry,EnemyBreak}.prefab`, `Assets/Prefabs/Level/{GateHigh,GateLow,HazardPillar,Block*}.prefab` y `Assets/Prefabs/RockHazard{6,7,11}.prefab`.
- Test: `Assets/Editor/Tests/Phase2BBuilderTests.cs`, `Assets/Editor/Tests/Phase3BBuilderTests.cs`

**Interfaces:**
- Consumes: `ImpactFeedback` (Task 1), los campos `feedback` y `contactFeedback` (Task 2), y las rutas y `FeedbackAssets.HazardSpark()` (Task 3).
- Produces:
  - `Phase2BBuilder.EnemyBreakPath = "Assets/Prefabs/Enemies/EnemyBreak.prefab"`. Se crea antes que los enemigos:
    1. `PrefabUtility.InstantiatePrefab(TargetBreak)` y desempaquetar con `UnpackPrefabInstance(..., Completely)`.
    2. Configurar el `AudioSource`: `clip` `EnemyExplode`, `playOnAwake`, `spatialBlend` 0,6 y volumen 0,8.
    3. `SaveAsPrefabAsset` y destruir la instancia.
    4. Si ya existe, conservar el GUID: sobrescribir con la misma ruta.
  - Nuevos pasos en `SetupEnemy`:
    - `destructionEffect` pasa a `EnemyBreak`.
    - `ImpactFeedback` en la raíz: `voice` = el `AudioSource` del raíz, `clip` = `EnemyHit`, sin `effect` y `volume` 0,5.
    - Hijo `ContactFeedback` creado con `Node`, con su `ImpactFeedback`: `effect` = `HazardSpark`, `clip` = `HazardHit`, sin `voice` y `volume` 0,7.
    - `EnemyBehaviour.contactFeedback` apunta a ese hijo.
  - `Phase3BBuilder.Hazard(...)` añade a compuertas y pilares un `ImpactFeedback` con `effect` = `HazardSpark`, `clip` = `HazardHit`, sin `voice` y `volume` 0,7, y lo asigna en `SolidHazard.feedback`.
  - `Phase3BBuilder.UpgradeRocks()` recorre `RockPaths` antes de construir los bloques:
    1. `LoadPrefabContents`.
    2. `BuilderKit.Get<ImpactFeedback>` con la misma configuración que los obstáculos y `Set(RockHazard, ("feedback", fb))`.
    3. `SaveAsPrefabAsset` y `UnloadPrefabContents`.
    - Aquí no se usa `BuilderKit.Save`, que borraría los hijos que no se toquen.
  - Las dos `BuildAll` llaman primero a `FeedbackAssets.HazardSpark()` y a la generación de sonidos.
  - Añadir los prefabs de rocas a `Phase3BBuilder.GeneratedPrefabs` solo si el test de determinismo los recorre desde ahí. Si no, se prueban aparte.

- [ ] **Step 1: Escribir los tests que fallan**

```csharp
// Phase2BBuilderTests, TestCase por Scout/Charger/Sentry
[TestCase(...)] public void Enemies_HitSoundContactSparkAndLoudDeath(string path)
{   var p = Load(path); var fb = p.GetComponent<ImpactFeedback>();
    Assert.AreSame(p.GetComponent<AudioSource>(), Field(fb, "voice"));
    Assert.AreEqual(ToneSynth.EnemyHitPath, AssetDatabase.GetAssetPath(Field(fb, "clip")));
    var contact = (ImpactFeedback)Field(p.GetComponent<EnemyBehaviour>(), "contactFeedback");
    Assert.AreEqual("ContactFeedback", contact.name);
    Assert.AreEqual(FeedbackAssets.HazardSparkPath, AssetDatabase.GetAssetPath(Field(contact, "effect")));
    Assert.AreEqual(Phase2BBuilder.EnemyBreakPath, AssetDatabase.GetAssetPath(Field(p.GetComponent<EnemyHealth>(), "destructionEffect"))); }
[Test] public void EnemyBreakPlaysExplosionOnAwake()  // AudioSource.clip == EnemyExplode, playOnAwake, duración del sistema >= clip.length
[Test] public void TargetBreakIsUntouched()          // hash de Combat/TargetBreak.prefab igual antes y después de BuildAll
// Phase3BBuilderTests
[TestCase(GateHigh/GateLow/HazardPillar)] public void SolidHazardsHaveFeedback(string path)  // SolidHazard.feedback con HazardSpark y HazardHit
[TestCase(RockHazard6/7/11)] public void RocksHaveFeedback(string path)                     // RockHazard.feedback con HazardSpark y HazardHit; renderer y collider originales intactos
[Test] public void RockPrefabsRebuildIdentically()                                         // hashes de las tres rocas antes y después de un segundo BuildAll
```

Si `Phase2BBuilderTests` o `Phase3BBuilderTests` no tienen un helper `Field`, copiarlo de `Phase4BBuilderTests`.

- [ ] **Step 2: Ejecutar `Phase2BBuilderTests` y `Phase3BBuilderTests`.** Se espera FAIL.
- [ ] **Step 3: Implementar el cableado.**
- [ ] **Step 4: Ejecutar la suite completa.** Se espera PASS en todo: los 147 tests anteriores más los nuevos. Revisar `git status`: deben cambiar solo los prefabs listados y sus `.meta` nuevos. Descartar `LabB.unity` y `LabBlocks.unity` con `git checkout`, salvo que la prueba jugable los necesite.
- [ ] **Step 5: Commit** `feat(f5b): enemigos, compuertas, pilares y rocas conectados a ImpactFeedback; EnemyBreak con sonido`

### Task 5: Prueba jugable, mezcla y entrega

**Files:**
- Create: `docs/superpowers/specs/2026-12-13-f5b-feedback-handoff.md` (entrega, contrato breve con A y lista de la segunda máquina).
- Modify, si la prueba lo pide: los volúmenes en `Phase2BBuilder` y `Phase3BBuilder`, y las ganancias en `ToneSynth` y `LevelSounds`.

- [ ] **Step 1: Regenerar y abrir `LabBlocks`** (Tools ▸ Brecha ▸ Build Phase-2B, y después Build Phase-3B). El usuario prueba en Play:
  - chocar con roca, pilar y compuerta, con y sin giro;
  - destruir Scout, Charger y Sentry;
  - dejarse embestir;
  - comprobar que las chispas no tapan la retícula.

  Consola sin errores. Apuntar las impresiones de volumen.
- [ ] **Step 2: Ajustar los volúmenes en los builders, regenerar y repetir hasta que el usuario lo apruebe.** Cada ajuste va con la suite en verde.
- [ ] **Step 3: Repetir `LabBoss` sin regresiones.** Impactos en núcleo y placas, explosión y `Defeated` una sola vez.
- [ ] **Step 4: Escribir el handoff.**
  - Qué hay, valores finales y cómo regenerar.
  - Peticiones a A (sección «Peticiones» del spec): sonido de desvío en `FlightFeedback`, aviso del cambio en `RockHazard` y `TargetBreak` sin sonido.
  - Revisión de arte: siluetas sin color y significado de cian, naranja y amarillo en `LabBlocks` y `LabBoss`.
  - Lista de la segunda máquina sobre la build de A: derrota, victoria, reintento, créditos, Esc, saltos 0–3 y dos partidas seguidas. Cada caso con casilla y columna de resultado, separando lo probado en el Editor de lo pendiente en el ejecutable.
- [ ] **Step 5: Commit** `docs(f5b): entrega de la fase 5 parte B y lista de pruebas en otra máquina`
