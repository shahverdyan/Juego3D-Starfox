# Fase 2 · Parte B · Enemigos — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Tres enemigos legibles (Scout, Charger, Sentry) y su proyectil, generados por una herramienta de Editor y probables en `LabB.unity`, sobre la integración F1 + F2-A.

**Architecture:** Runtime en `Assets/Scripts/Enemies/` (mismo assembly que los scripts de A): `EnemyShot` (barrido por paso), `EnemyTelegraph` (aviso reutilizable), `EnemyHitReaction` (feedback separable), `EnemyBehaviour` (tres modos, implementa `IEnemyTargetReceiver`). Editor en `Assets/Editor/`: `ToneSynth` (WAV propios), `Phase2BBuilder` (materiales, prefabs, LabB). Tests EditMode en `Assets/Editor/Tests/`.

**Tech Stack:** Unity 6000.5.0f1, URP 17.5.0, Test Framework 1.7.0 (NUnit, EditMode), C#.

**Spec:** [docs/superpowers/specs/2026-12-12-f2b-enemigos-design.md](../specs/2026-12-12-f2b-enemigos-design.md)

## Global Constraints

- No modificar: `Assets/Scenes/SampleScene.unity`, `ProjectSettings/*`, `Assets/InputSystem_Actions.inputactions`, `CombatWave.cs`, `EnemyHealth.cs`, `PlayerHealth.cs`, `PlayerWeapons.cs`, `Bomb.cs`, `MoveShip.cs`, `ShipAim.cs`, `FlightFeedback.cs`, `RockHazard.cs`, ni prefabs de `Assets/Prefabs/Combat/`.
- No editar YAML de escenas/prefabs a mano: todo asset se crea con la API de Editor.
- Todo el código es propio; nada copiado de Internet.
- Referencias y ajustes con `[SerializeField]` privado. Cada asset nuevo se versiona con su `.meta`.
- Capas existentes: Player = 6, Hazard = 7, Enemy = 8, EnemyShot = 9, Pickup = 10.
- Toda interacción con respuesta visual y sonora; nada desaparece de golpe.
- Fuera de alcance (F3–F5): drops, `Pickup`, `RunController`, `BossController`, gestor global, `ImpactFeedback`.
- No commitear los cambios locales previos de `Assets/Settings/*` y `ProjectSettings/*`.

**Unity (Git Bash):** `UNITY="/c/Program Files/Unity/Hub/Editor/6000.5.0f1/Editor/Unity.exe"`, `SCR="C:/Users/Cristian Conrado/AppData/Local/Temp/claude/s/542150412807/scratchpad"`. Unity debe estar cerrado en el proyecto.
- Tests: `"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode -testResults "$SCR/results.xml" -logFile "$SCR/test.log"`; éxito = exit 0 y `result="Passed"` en `results.xml`.
- Builder: `"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod Phase2BBuilder.BuildAllBatch -logFile "$SCR/build.log"`; éxito = exit 0 y sin `error CS` en el log.

## Review Focus

1. **Jugador destruido a mitad de un ataque** → el enemigo no dispara ni embiste más; ningún NullReference. (Task 3: `Behaviour_IdlesWithoutLivingTarget`.)
2. **Enemigo destruido por `CombatWave`/bomba con disparos en vuelo** → los disparos siguen y caducan con su efecto. (Task 2: shot no depende del emisor; `Shot_ExpiresAfterLifetime`.)
3. **Disparo rápido contra la nave en movimiento** (sin túnel) y **roca en medio** → impacta la roca, no al jugador. (Task 2: `Shot_SweepDoesNotTunnel`, `Shot_BlockedByHazard`.)
4. **Barrel roll** → el daño enemigo (disparo y contacto) pasa por `PlayerHealth.TakeDamage`, que respeta `Protected`. (Task 2 y 3: revisión de código; prueba manual en Task 5.)
5. **Re-ejecutar el builder** → no duplica hijos, no toca SampleScene, LabB queda fuera de la build. (Task 4: `Builder_IsIdempotent`, `SampleScene_Unchanged`, `LabB_NotInBuild`.)

---

### Task 1: Arnés de tests y sonidos propios (`ToneSynth`)

**Files:**
- Create: `Assets/Editor/ToneSynth.cs`
- Test: `Assets/Editor/Tests/ToneSynthTests.cs`
- Generated: `Assets/Audio/Enemies/EnemyWarn.wav`, `EnemyShot.wav`, `EnemyShotHit.wav` (+ `.meta`)

**Interfaces:**
- Produces: `static byte[] ToneSynth.Encode(float[] samples, int sampleRate)` (PCM16 mono RIFF); `static float[] ToneSynth.Sweep(float seconds, float fromHz, float toHz, float attack, float release, float noise, int sampleRate)`; `static void ToneSynth.WriteAll(string folder)` escribe los tres WAV e importa (`AssetDatabase.ImportAsset`). Sample rate 44100.
- Sonidos: Warn = barrido 520→880 Hz, 0,35 s, dos pulsos; Shot = 900→300 Hz, 0,12 s, ruido 0,1; ShotHit = 300→80 Hz, 0,18 s, ruido 0,35. Ganancia ≤ 0,6.

- [ ] **Step 1: Tests** — `Encode_WritesRiffHeader` (bytes 0–3 `"RIFF"`, 8–11 `"WAVE"`, canal 1, 44100 Hz, 16 bits, longitud de datos = `samples.Length*2`); `Sweep_LengthAndRange` (`Sweep(0.1f,…).Length == 4410`, todos en [-1,1], primero y último ≈ 0 por la envolvente).
- [ ] **Step 2: Ejecutar tests** — esperado: falla de compilación (`ToneSynth` no existe). Si el informe no lista ningún test, los tests en `Assets/Editor` no se descubren: crear `Assets/Editor/Tests/EnemyEditorTests.asmdef` *no sirve* (no puede referenciar Assembly-CSharp); en ese caso, sustituir el arnés por `SelfCheck.RunBatch` (`-executeMethod`, `EditorApplication.Exit(fallos>0?1:0)`) con las mismas aserciones, y usarlo en todas las tareas.
- [ ] **Step 3: Implementar `ToneSynth`** y un menú `Tools/Brecha/Generate Enemy Sounds` que llame a `WriteAll("Assets/Audio/Enemies")`.
- [ ] **Step 4: Ejecutar tests** — PASS.
- [ ] **Step 5: Commit** — `feat(f2b): sintetizador de sonidos propios y arnés de tests` (incluye `.meta`).

### Task 2: `EnemyShot`

**Files:**
- Create: `Assets/Scripts/Enemies/EnemyShot.cs`
- Test: `Assets/Editor/Tests/EnemyShotTests.cs`

**Interfaces:**
- Produces: `public void Launch(Vector3 direction, float speed, int damage)`; `public Collider Step(float dt)` (avanza y devuelve el collider alcanzado o `null`; `FixedUpdate` llama `Step(Time.fixedDeltaTime)` y resuelve el impacto); `public bool Finished { get; }`.
- Serialized: `float radius = 0.25f`, `float lifetime = 3f`, `LayerMask hitLayers` (Player|Hazard = bits 6 y 7 → 192), `ParticleSystem impactEffect`, `AudioClip impactSound`, `float fadeTime = 0.15f`.
- Comportamiento: cada paso, primero `CheckSphere` en la posición actual (la nave puede entrar en la esfera), luego `SphereCast` del tamaño del paso, ambos con `QueryTriggerInteraction.Collide`. Impacto: si el collider tiene `attachedRigidbody` con `PlayerHealth` → `TakeDamage(damage, punto)`; en cualquier impacto instanciar `impactEffect` y `AudioSource.PlayClipAtPoint(impactSound, punto, 0.8f)`. Impacto o caducidad → deja de moverse, escala a 0 en `fadeTime`, `Destroy`. Sin collider propio (el láser no lo intercepta). No referencia al emisor.

- [ ] **Step 1: Tests** (crean objetos con `new GameObject`, `Physics.SyncTransforms()`, destruyen en `TearDown`):
  - `Shot_HitsPlayerLayer` — caja en capa 6 a 1 u delante; `Step(0.02f)` con velocidad 60 devuelve esa caja.
  - `Shot_SweepDoesNotTunnel` — caja de 0,1 de grosor a 3 u; un solo `Step(0.1f)` a velocidad 60 (6 u) la devuelve.
  - `Shot_BlockedByHazard` — roca en capa 7 a 2 u y jugador a 4 u en línea; devuelve la roca.
  - `Shot_IgnoresEnemyLayer` — caja en capa 8 en el trayecto; devuelve `null`.
  - `Shot_ExpiresAfterLifetime` — sin obstáculos, tras pasos que suman > `lifetime`, `Finished == true`.
- [ ] **Step 2: Ejecutar tests** — FAIL (no compila).
- [ ] **Step 3: Implementar** según Interfaces.
- [ ] **Step 4: Ejecutar tests** — PASS.
- [ ] **Step 5: Commit** — `feat(f2b): proyectil enemigo con barrido por paso`.

### Task 3: `EnemyTelegraph`, `EnemyHitReaction`, `EnemyBehaviour`

**Files:**
- Create: `Assets/Scripts/Enemies/EnemyTelegraph.cs`, `EnemyHitReaction.cs`, `EnemyBehaviour.cs`
- Test: `Assets/Editor/Tests/EnemyBehaviourTests.cs`

**Interfaces:**
- Consumes: `EnemyShot.Launch` (Task 2); `IEnemyTargetReceiver.SetTarget(Transform)`, `EnemyHealth.Hit`, `PlayerHealth.TakeDamage/Destroyed` (A).
- Produces:
  - `EnemyTelegraph`: `public void Warn(float seconds)`, `public bool Warning { get; }`, `public void Stop()`. Serialized `Renderer[] eyes`, `Color idleColor`, `Color warnColor` (naranja HDR), `float pulseHz = 9f`, `AudioSource voice`, `AudioClip warnClip`. Pulsa `_EmissionColor` y `_BaseColor` con `MaterialPropertyBlock`; tono con pitch aleatorio 0,95–1,05. Reutilizable por el jefe (F4).
  - `EnemyHitReaction`: escucha `EnemyHealth.Hit`; destello blanco 0,08 s (`MaterialPropertyBlock` en `Renderer[] flashRenderers`) y sacudida del `Transform visual` (amplitud 0,12, decae en 0,15 s). Sin sonido propio (lo aporta el impacto del láser de A). Bloque separable para `ImpactFeedback` (F5).
  - `EnemyBehaviour : MonoBehaviour, IEnemyTargetReceiver`, `[RequireComponent(typeof(EnemyHealth), typeof(Rigidbody))]`. `public enum Mode { Scout, Charger, Sentry }`; `public Mode Kind { get; }`. Serialized: `mode`, `EnemyTelegraph telegraph`, `Transform[] muzzles`, `EnemyShot shotPrefab`, `Transform shotParent` (opcional, raíz temporal para F3), `int contactDamage`, `AudioClip shotClip`, `Transform head` (Sentry), y los ajustes de abajo.
  - Helpers estáticos puros: `public static float CrossEndX(float startX, float crossWidth)` (lado opuesto; si `|startX| < 0.1` → `+crossWidth`); `public static Vector3 ChargeDirection(Vector3 from, Vector2 lockedXY, float hold)` (normalizado hacia `(lockedXY, from.z - hold)`).
- Movimiento en `FixedUpdate` con `Rigidbody.MovePosition` (cinemático, interpolado); se detiene con `timeScale = 0`. Sin objetivo vivo (`target == null` o `PlayerHealth.Destroyed`) → no inicia ataques y cancela el aviso. Contacto: `OnTriggerEnter` con `PlayerHealth` → `TakeDamage(contactDamage, ClosestPoint)` una sola vez por enemigo.
- Valores iniciales (ajustables): 
  - **Scout:** distancia delante 18 (alcanzada con suavizado 0,5 s desde la de aparición), `crossWidth` 6, cruce 3 s de `startX` a `CrossEndX`, aviso 0,6 s al 35 %, 1 disparo al 50 % (velocidad 26, daño 15) hacia la posición actual del jugador; al acabar deja de seguir Z y el jugador lo rebasa. Contacto 15.
  - **Charger:** distancia delante 16, sigue X/Y con `SmoothDamp` 0,6 s durante 1,5 s, aviso 0,8 s, fija X/Y del jugador, embiste con `ChargeDirection` a 18 u/s en coordenadas mundo. Contacto 25.
  - **Sentry:** fija en el mundo; `head` gira hacia el jugador (límite 60°, 180°/s); espera inicial 1 s, aviso 0,7 s, ráfaga de 3 disparos cada 0,18 s (velocidad 24, daño 10), enfriamiento 1,6 s; no dispara si el jugador está a menos de 6 u en Z. Contacto 20.
- Disparos: `Instantiate(shotPrefab, muzzle.position, Quaternion.LookRotation(dir), shotParent)` + `Launch`; sonido `shotClip` en el `AudioSource` del enemigo.

- [ ] **Step 1: Tests** — `CrossEndX_GoesToOppositeSide` (`CrossEndX(2.5f,6)==-6`, `(-1,6)==6`, `(0,6)==6`); `ChargeDirection_PointsAtLockedPlane` (desde `(2,1,30)`, lock `(0,0)`, hold 16 → dirección con z<0 y proporcional a `(-2,-1,-16)`); `Behaviour_IdlesWithoutLivingTarget` (objeto con `EnemyBehaviour` modo Sentry y sin `SetTarget`: invocar el método de decisión `bool CanAttack()` → `false`).
- [ ] **Step 2: Ejecutar tests** — FAIL.
- [ ] **Step 3: Implementar** los tres componentes según Interfaces. `CanAttack()` es `internal` o `public`.
- [ ] **Step 4: Ejecutar tests** — PASS.
- [ ] **Step 5: Comprobar la matriz de colisiones** — leer `ProjectSettings/DynamicsManager.asset` (`m_LayerCollisionMatrix`): Enemy(8)×Player(6) debe estar activo para los triggers de contacto. Si no lo está, **no editar**: anotar petición a A en el informe final.
- [ ] **Step 6: Commit** — `feat(f2b): comportamiento Scout/Charger/Sentry con aviso y reacción`.

### Task 4: `Phase2BBuilder` — materiales, prefabs y LabB

**Files:**
- Create: `Assets/Editor/Phase2BBuilder.cs`
- Test: `Assets/Editor/Tests/Phase2BBuilderTests.cs`
- Generated: `Assets/Materials/Enemies/{EnemyGraphite,EnemyIvory,EnemyThreat,EnemyShotGlow}.mat`, `Assets/Prefabs/Enemies/{Scout,Charger,Sentry,EnemyShot}.prefab`, `Assets/Scenes/LabB.unity` (+ `.meta`)

**Interfaces:**
- Consumes: Tasks 1–3; `Assets/Prefabs/Combat/TargetBreak.prefab` (efecto de muerte, ya suena), `PulseHit.prefab` (impacto del disparo), `Assets/Prefabs/asteroid6.prefab` (roca de la Sentry, solo visual).
- Produces: menú `Tools/Brecha/Build Phase-2B Prefabs` (`DisplayDialog` antes de sobrescribir prefabs existentes); `public static void BuildAll(bool askBeforeOverwrite)`; `public static void BuildAllBatch()` (= `BuildAll(false)`, `EditorApplication.Exit(0/1)`). Rutas como constantes públicas.
- Materiales: URP Lit. Grafito `#2B2F36` metálico 0,6; Marfil `#E8E2D0`; Amenaza naranja `#FF6A1A` con emisión ×3; Disparo naranja emisión ×4.
- Prefabs (todos miran a −Z, raíz en capa Enemy, `Rigidbody` cinemático interpolado sin gravedad, **un único collider trigger en la raíz**; se borran los colliders de las primitivas; hijos visuales en capa Enemy; `EnemyHealth.destructionEffect` = TargetBreak; `AudioSource` 3D spatialBlend 0,6):
  - **Scout** (salud 20): cuña (cubo 0,35×0,18×1,3 grafito) + dos aletas marfil inclinadas ±25° + ojo esfera 0,18 naranja; `BoxCollider` 1,4×0,4×1,3; un muzzle en la punta.
  - **Charger** (salud 40): cápsula tumbada en Z (r 0,45, h 1,6) grafito + dos pinzas marfil delante girando ±15° hacia dentro + ojo 0,3 naranja; `CapsuleCollider` eje Z.
  - **Sentry** (salud 50): roca `asteroid6` (sin collider) + pedestal cilindro grafito + `Head` (cubo marfil 0,8) con dos cañones paralelos (muzzles en sus puntas) + ojo naranja; `BoxCollider` que cubre pedestal y cabeza.
  - **EnemyShot**: esfera 0,35 con material de disparo, sin collider, capa EnemyShot, `hitLayers` = 192, `impactEffect` = PulseHit, `impactSound` = EnemyShotHit.wav, + `TrailRenderer` corto naranja.
  - Telegraph: `eyes` = el ojo; `warnClip` = EnemyWarn.wav. Hit reaction: `visual` = raíz visual. `shotClip` = EnemyShot.wav.
- LabB: si hay escenas abiertas con cambios, `SaveCurrentModifiedScenesIfUserWantsTo`; `AssetDatabase.CopyAsset(SampleScene → LabB)` (sobrescribe la copia anterior); abrir LabB, buscar `CombatWave`, asignar por `SerializedObject` `formation` = Scout (−2,5, 1,2), Charger (0, 0), Sentry (2,5, −1,5); guardar; reabrir la escena previa (modo interactivo). Nunca guardar SampleScene.

- [ ] **Step 1: Tests** —
  - `Prefabs_HaveRequiredSetup` — para cada enemigo: `EnemyBehaviour` con `Kind` correcto, `EnemyHealth`, `Rigidbody.isKinematic`, capa 8, exactamente 1 `Collider` en todo el prefab y es trigger, telegraph con `eyes.Length > 0`; Scout y Sentry con `shotPrefab` no nulo.
  - `Shot_PrefabSetup` — capa 9, 0 colliders, `EnemyShot` presente.
  - `Builder_IsIdempotent` — ejecutar `BuildAll(false)` dos veces; el número de transforms de cada prefab no cambia.
  - `LabB_HasEnemyFormation` — LabB existe; su `CombatWave.formation` referencia los tres prefabs nuevos.
  - `LabB_NotInBuild` — ninguna entrada de `EditorBuildSettings.scenes` apunta a LabB.
  - `SampleScene_Unchanged` — hash SHA-1 del archivo antes y después de `BuildAll(false)` idéntico.
- [ ] **Step 2: Ejecutar tests** — FAIL.
- [ ] **Step 3: Implementar el builder.**
- [ ] **Step 4: Ejecutar tests** — PASS. Ejecutar además el builder en batch; log sin `error CS` ni `NullReference`.
- [ ] **Step 5: Commit** — `feat(f2b): herramienta que genera prefabs enemigos y LabB` con los assets generados y sus `.meta`. Revisar `git status`: no debe aparecer `SampleScene.unity`; no añadir los cambios previos de Settings/ProjectSettings.

### Task 5: Verificación y entrega

**Files:**
- Create: `docs/superpowers/specs/2026-12-12-f2b-enemigos-handoff.md`

- [ ] **Step 1:** Ejecutar todos los tests y el builder en batch; adjuntar resultado (número de tests, exit code).
- [ ] **Step 2:** Escribir el handoff: cómo regenerar, qué probar en LabB y peticiones a A (apuntar `CombatWave` de SampleScene a los prefabs nuevos; matriz de colisiones si procede; `shotParent` para F3). Incluye la lista de puntos de enganche F3–F5 del spec.
- [ ] **Step 3: Prueba manual del usuario en LabB** (no automatizable aquí) — distinguir cruce, embestida y ráfaga sin leer nombres; cada ataque se anuncia con ojo y tono; esquivar cada uno; el giro (Shift) anula disparo y embestida; roca entre Sentry y nave bloquea el disparo; láser y bomba destruyen enemigos con explosión y sonido; consola sin errores.
- [ ] **Step 4: Commit** — `docs(f2b): handoff y pruebas`.
