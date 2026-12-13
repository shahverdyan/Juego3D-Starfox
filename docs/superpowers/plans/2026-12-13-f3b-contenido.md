# Fase 3 · Parte B · Recorrido y recompensas — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Contenido de un nivel fijo, probable sin A en `LabBlocks.unity`:
- tres premios y la forma en que los enemigos los sueltan;
- cuatro bloques de 150 u que lanzan sus propias oleadas;
- compuerta, columnas que dañan y arco de checkpoint.

**Architecture:**
- **Runtime.** En `Assets/Scripts/Pickups/` y `Assets/Scripts/Level/`, dentro del mismo assembly que los scripts
  de A. Los premios de escudo y láser llaman a la nave solo a través de `IShieldReceiver` e `ILaserReceiver`,
  que implementará A.
- **Editor.** Un `BuilderKit` compartido, extraído de `Phase2BBuilder`, y `Phase3BBuilder`, que genera
  materiales, sonidos, prefabs y la escena de prueba.
- **Tests.** EditMode, en `Assets/Editor/Tests/`.

**Tech Stack:** Unity 6000.5.0f1, URP 17.5.0, Test Framework (NUnit, EditMode), C#.

**Spec:** [docs/superpowers/specs/2026-12-13-f3b-contenido-design.md](../specs/2026-12-13-f3b-contenido-design.md) · Contrato: [2026-12-13-f3-contrato-a-b.md](../specs/2026-12-13-f3-contrato-a-b.md)

## Global Constraints

- **Archivos de A que no se modifican:**
  - escena y configuración: `Assets/Scenes/SampleScene.unity`, `ProjectSettings/*`,
    `Assets/InputSystem_Actions.inputactions`;
  - scripts: `TileCreator.cs`, `TileDestroy.cs`, `CombatWave.cs`, `EnemyHealth.cs`, `PlayerHealth.cs`,
    `PlayerWeapons.cs`, `Bomb.cs`, `MoveShip.cs`, `ShipAim.cs`, `ShipVisuals.cs`, `RailCamera.cs`,
    `FlightFeedback.cs`, `RockHazard.cs`;
  - prefabs de `Assets/Prefabs/Combat/` y `Assets/Prefabs/{Tile1-4,RockHazard*,Beacon,asteroid*}.prefab`.
- No editar YAML de escenas ni prefabs a mano. Todo asset se crea con la API de Editor.
- Todo el código es propio. Referencias y ajustes con `[SerializeField]` privado. Cada asset se versiona con su
  `.meta`.
- **Capas:** Player = 6, Hazard = 7, Enemy = 8, EnemyShot = 9, Pickup = 10.
- **Valores del spec:**
  - nivel y límites: `LevelBlock.Length = 150`; límites de vuelo X ±4, Y ±2,5;
  - premios: soltar recortado a X ±3,4, Y ±2,1, con Z = `max(enemigo, jugador + 8)`; `SupplyRing` = +30;
  - oleadas: `spawnDistance = 29`, descarte si quedan < 6 u por delante del jugador; limpieza al quedar entre
    0 y 2 u atrás;
  - daño: 25 en compuertas y columnas;
  - geometría: margen seguro de 20 u al inicio del bloque; columnas que dañan en x = ±4,6, solo con
    z en [20, 130]; balizas de entrada y salida y pilares del arco en x = ±5,5, sin collider.
- **Premios por plantilla** (iguales en cada copia): Rocks → `LaserUpgrade`, Drones → `SupplyRing`,
  Gate → `BombCell` en la Sentry, Charge → `SupplyRing`.
- Nada desaparece de golpe: premio, arco y enemigo pasado se contraen o se desvanecen.
- No commitear los cambios locales previos de `Assets/Settings/*`, `ProjectSettings/*`,
  `Assets/Materials/Enemies/*.mat`, `.vscode/*` ni `docs/memoria/*`. Añadir los archivos por ruta, nunca
  `git add -A`.
- Commits sin líneas de coautoría ni "Generated with".

**Unity (Git Bash).** Unity tiene que estar cerrado en este proyecto.

```bash
UNITY="/c/Program Files/Unity/Hub/Editor/6000.5.0f1/Editor/Unity.exe"
SCR="C:/Users/Cristian Conrado/AppData/Local/Temp/claude/s/045795595799/scratchpad"
```

- **Tests:**
  `"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode -testResults "$SCR/results.xml" -logFile "$SCR/test.log"`.
  Éxito: exit 0 y `result="Passed"` en `results.xml`. Para un solo grupo, añadir
  `-testFilter "<Clase>"`.
- **Builder:**
  `"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod Phase3BBuilder.BuildAllBatch -logFile "$SCR/build.log"`.
  Éxito: exit 0 y ningún `error CS` en el log.

**Estado de jugador vivo en EditMode.** `Awake` no se ejecuta en EditMode, así que un `PlayerHealth` o un
`EnemyHealth` recién añadido tiene escudo o salud 0. Los tests usan
`TestUtil.Awake(component)` (Task 2), que invoca el `Awake` privado por reflexión.

## Review Focus

1. **Recoger con el jugador destruido o en plena explosión.** No se recoge ni se aplica nada, y no hay
   NullReference. (Task 2: `Collect_IgnoredWhenPlayerDestroyed`.)
2. **A destruye el bloque o vacía `tempRoot` con oleadas vivas, premios en el aire o un `EnemyDrop` a punto de
   disparar.** No hay errores ni enemigos huérfanos que se queden para siempre. (Task 3:
   `Drop_NoParentFallsBackToSceneRoot`. Task 5: `PassCleanup` está en el enemigo, no en el bloque.)
3. **Reconstruir con un bloque anterior aún cargado o saltar a mitad de nivel.** Las oleadas que quedan atrás o
   demasiado cerca no salen. (Task 5: `Evaluate_DiscardsWhenTooClose`.)
4. **Llamar a `Setup` dos veces o con `mirror` sobre un bloque ya reflejado.** No se refleja dos veces ni se
   duplican oleadas. (Task 5: `Setup_SecondCallIsIgnored`.)
5. **Esquivar enemigos móviles mientras se cruza un obstáculo.** Nunca coinciden. Ningún bloque deja el espacio
   de vuelo sin hueco. (Task 7: `Templates_MobileWavesInOpenStretch`, `Templates_FreeLaneEverywhere`.)

---

### Task 1: `BuilderKit` compartido

Extraer la parte de fontanería de `Phase2BBuilder` sin cambiar lo que genera.

**Files:**
- Create: `Assets/Editor/BuilderKit.cs`
- Modify: `Assets/Editor/Phase2BBuilder.cs` (sección *Prefab plumbing* y *Materials*, líneas ~64–190)

**Interfaces:**
- Produces: `internal static class BuilderKit` con:
  - `Save(string path, Action<GameObject> build) : GameObject`
  - `Get<T>(GameObject) : T`
  - `Set(Object, params (string, object)[])`. Además de lo que ya admite, acepta `Vector2`, `bool` y
    `Vector3`.
  - `Node(string, Transform, Vector3, int layer) : GameObject`
  - `Part(PrimitiveType, string, Transform, Vector3 pos, Vector3 scale, Vector3 euler, Material, int layer) : Renderer`
  - `Material(string folder, string name, Color baseColor, float metallic, float smoothness, Color emission) : Material`
  - `Hex(string) : Color`
  - `Asset<T>(string path) : T`
- `Phase2BBuilder` llama a `BuilderKit`. `Part` mantiene el `layer` por defecto que usa F2 (Enemy) mediante un
  envoltorio local en `Phase2BBuilder`.

- [ ] **Step 1: Ejecutar los tests de F2 en el estado actual.** Esperado: PASS (20 tests). Anotar el recuento.
- [ ] **Step 2: Crear `BuilderKit` y mover el código.** Las firmas son las de arriba. `touched` y `RemoveStale`
  pasan a `BuilderKit` y `Save` los usa igual que ahora.
- [ ] **Step 3: Ejecutar los tests de F2.** Esperado: PASS, con el mismo recuento.
  `Builder_IsByteStable` demuestra que la salida no cambia.
- [ ] **Step 4: Comprobar que regenerar no cambia nada.** Ejecutar
  `-executeMethod Phase2BBuilder.BuildAllBatch` y después `git status --short Assets/Prefabs Assets/Scenes Assets/Audio`.
  Esperado: sin cambios.
- [ ] **Step 5: Commit.** `refactor(f3b): BuilderKit compartido entre builders`

### Task 2: Receptores y `Pickup`

**Files:**
- Create: `Assets/Scripts/Pickups/PickupReceivers.cs`, `Assets/Scripts/Pickups/Pickup.cs`
- Create (tests): `Assets/Editor/Tests/TestUtil.cs`, `Assets/Editor/Tests/FakeShipReceiver.cs`,
  `Assets/Editor/Tests/PickupTests.cs`

**Interfaces:**
- Produces, con el código del contrato §1 tal cual:
  - `public interface IShieldReceiver { bool Restore(int amount); }`
  - `public interface ILaserReceiver { bool UpgradeLaser(); }`
- Produces `public class Pickup : MonoBehaviour`:
  - `public enum Kind { Shield, Laser, Bomb }`;
  - campos serializados: `kind`, `amount = 30`, `visual`, `burst` (ParticleSystem), `collectClip`,
    `noEffectClip`, `spinSpeed = 90`, `bobAmplitude = 0.15f`;
  - `public Kind Type { get; }`;
  - `public bool Collected { get; }`;
  - `public static bool Apply(Kind kind, int amount, GameObject player)`: escudo → `IShieldReceiver.Restore`,
    láser → `ILaserReceiver.UpgradeLaser`, bomba → `PlayerWeapons.AddBomb`. Devuelve `false` si falta el
    receptor;
  - `public bool Collect(GameObject player)`: devuelve si tuvo efecto. Si ya estaba recogido o el
    `PlayerHealth` del jugador está destruido, no hace nada y devuelve `false`;
  - `public void Track(Transform player)`: activa la limpieza al quedar atrás.
- Tests: `TestUtil.Awake(Component)` (reflexión sobre el `Awake` privado) y
  `FakeShipReceiver : MonoBehaviour, IShieldReceiver, ILaserReceiver`, que cuenta llamadas y devuelve un valor
  configurable.

- [ ] **Step 1: Escribir los tests** en `PickupTests`. Jugador = GameObject con `PlayerHealth` (pasado por
  `TestUtil.Awake`) y `FakeShipReceiver`.
  - `Apply_ShieldCallsRestoreWithAmount`: `Apply(Shield, 30, ship)` → `fake.restoreCalls == 1`,
    `fake.lastAmount == 30`.
  - `Apply_LaserCallsUpgrade`.
  - `Apply_WithoutReceiverReturnsFalse`: jugador sin receptores → `false`, sin excepción.
  - `Collect_OnlyOnce`: el segundo `Collect` devuelve `false` y `restoreCalls` sigue en 1. `Collected == true`.
  - `Collect_IgnoredWhenPlayerDestroyed`: `PlayerHealth` sin `Awake` (escudo 0) → `false`,
    `Collected == false` y ninguna llamada al receptor.
  - `Collect_DisablesCollider`: tras `Collect`, el `SphereCollider` está `enabled == false`.
- [ ] **Step 2: Ejecutar** `-testFilter PickupTests`. Esperado: falla de compilación.
- [ ] **Step 3: Implementar.**
  - `OnTriggerEnter` sigue el patrón de `RockHazard` (`other.attachedRigidbody` con `PlayerHealth`) y llama a
    `Collect(body.gameObject)`.
  - `Collect` desactiva el collider y lanza la respuesta:
    - instancia `burst` fuera de la jerarquía (el prefab tiene `stopAction = Destroy`);
    - `AudioSource.PlayClipAtPoint(efecto ? collectClip : noEffectClip, pos)`;
    - una corrutina de 0,25 s contrae `visual` hasta 0, lo sube 0,4 u y luego hace `Destroy(gameObject)`.
  - `Update` gira y hace flotar `visual`. Con `Track`, aplica la regla de `CombatWave`: a más de 2 u por detrás
    se destruye y entre 0 y 2 u se contrae con `exp(-20·dt)`.
- [ ] **Step 4: Ejecutar** `-testFilter PickupTests`. Esperado: PASS.
- [ ] **Step 5: Commit.** `feat(f3b): premios y receptores del contrato`

### Task 3: `EnemyDrop`, `PassCleanup` y `SetShotParent`

**Files:**
- Create: `Assets/Scripts/Pickups/EnemyDrop.cs`, `Assets/Scripts/Level/PassCleanup.cs`
- Modify: `Assets/Scripts/Enemies/EnemyBehaviour.cs` (añadir `SetShotParent`)
- Test: `Assets/Editor/Tests/EnemyDropTests.cs`

**Interfaces:**
- Consumes: `Pickup`, `Pickup.Track` (Task 2).
- Produces:
  - `public static EnemyDrop EnemyDrop.Attach(EnemyHealth enemy, Pickup prefab, Transform parent, Transform player)`.
    Añade el componente y se suscribe a `enemy.Died`.
  - `public static Vector3 EnemyDrop.DropPosition(Vector3 enemy, float playerZ)`. Recorta X a ±3,4 y Y a ±2,1;
    Z = `max(enemy.z, playerZ + 8)`.
  - `public Pickup EnemyDrop.Spawn()`. Instancia en `DropPosition` bajo `parent`, o en la raíz de la escena si
    `parent` es null, y llama a `Track(player)`. `Died` llama a `Spawn`, pero solo una vez.
  - `public void PassCleanup.Track(Transform player)`.
  - `public static bool PassCleanup.ShouldDestroy(float behind) => behind > 2f`.
  - `public void EnemyBehaviour.SetShotParent(Transform parent)`.

- [ ] **Step 1: Escribir los tests.**
  - `DropPosition_ClampsToFlightBox`: `(9, -5, 50), 0` → `(3.4, -2.1, 50)`.
  - `DropPosition_NeverBehindPlayer`: `(0, 0, 10), 7` → z = 15.
  - `Spawn_ParentsUnderTempRoot`: el premio queda bajo `parent`, en `DropPosition` y con `Collected == false`.
  - `Spawn_OnlyOnce`: dos llamadas producen un solo hijo bajo `parent`.
  - `Drop_NoParentFallsBackToSceneRoot`: con `parent == null`, `spawned.transform.parent == null`.
  - `PassCleanup_DestroyThreshold`: `ShouldDestroy(2.01f)` es verdadero y `ShouldDestroy(1.9f)` es falso.
  - `SetShotParent_IsUsedByShots`: tras `SetShotParent(root)`, el campo serializado `shotParent` (leído con
    `SerializedObject`) es `root`.
- [ ] **Step 2: Ejecutar** `-testFilter EnemyDropTests`. Esperado: falla de compilación.
- [ ] **Step 3: Implementar.** `PassCleanup.Update` usa la regla de contracción y destrucción de `CombatWave`.
  `EnemyDrop` se desuscribe en `OnDestroy`.
- [ ] **Step 4: Ejecutar** `-testFilter EnemyDropTests` y después la suite completa. Esperado: PASS.
- [ ] **Step 5: Commit.** `feat(f3b): enemigos sueltan premios y se limpian al quedar atrás`

### Task 4: `SolidHazard` y `CheckpointArch`

**Files:**
- Create: `Assets/Scripts/Level/SolidHazard.cs`, `Assets/Scripts/Level/CheckpointArch.cs`
- Test: `Assets/Editor/Tests/LevelPieceTests.cs`

**Interfaces:**
- Produces `[RequireComponent(typeof(BoxCollider))] public class SolidHazard`:
  - campos: `damage = 25`, `visual`;
  - `public void Track(Transform player)`: al pasar, contrae `visual` como `RockHazard`;
  - `public bool Touch(Rigidbody body)`: llama a `PlayerHealth.TakeDamage(damage, closestPoint)` y devuelve el
    resultado. `OnTriggerEnter` lo usa.
- Produces `public class CheckpointArch`, con la firma exacta del contrato §3:
  - `Index`, `event Action<int> Crossed`, `Configure(int)`;
  - además: `public bool Cross(PlayerHealth player)`;
  - campos: `lights` (Renderer[]), `wave` (Transform), `voice` (AudioSource), `crossClip`,
    `idleEmission`, `litEmission`.

- [ ] **Step 1: Escribir los tests.**
  - `SolidHazard_DamagesLivingPlayer`: jugador vivo → `Touch` devuelve `true` y `Shield == 75`.
  - `SolidHazard_IgnoresNonPlayer`: un Rigidbody sin `PlayerHealth` → `false`.
  - `Arch_ConfigureSetsIndex`.
  - `Arch_CrossedFiresOnce`: dos `Cross` con jugador vivo → el evento se recibe una vez, con `index == 2`.
  - `Arch_IgnoresDestroyedPlayer`: el evento no se recibe y una llamada posterior con jugador vivo sí lo
    dispara.
- [ ] **Step 2: Ejecutar.** Esperado: falla de compilación.
- [ ] **Step 3: Implementar.**
  - `Cross` dispara el evento y la respuesta:
    - la emisión de `lights` pasa de `idleEmission` a `litEmission` mediante un `MaterialPropertyBlock`;
    - `wave` escala de 1 a 3 mientras se desvanece en 0,6 s;
    - suena `crossClip`.
  - `OnTriggerEnter` llama a `Cross` con el `PlayerHealth` del `attachedRigidbody`.
- [ ] **Step 4: Ejecutar.** Esperado: PASS.
- [ ] **Step 5: Commit.** `feat(f3b): obstáculo de caja y arco de checkpoint`

### Task 5: `WaveTrigger` y `LevelBlock`

**Files:**
- Create: `Assets/Scripts/Level/WaveTrigger.cs`, `Assets/Scripts/Level/LevelBlock.cs`
- Test: `Assets/Editor/Tests/LevelBlockTests.cs`

**Interfaces:**
- Consumes: `IEnemyTargetReceiver.SetTarget`, `EnemyBehaviour.SetShotParent`, `PassCleanup.Track`,
  `EnemyDrop.Attach`, `RockHazard.Track`, `SolidHazard.Track`.
- Produces `public class WaveTrigger`:
  - `[Serializable] public struct Slot { public EnemyHealth prefab; public Vector2 position; public Pickup drop; }`;
  - campos `slots`, `spawnDistance = 29`, `minAhead = 6`;
  - `public enum State { Waiting, Fired, Discarded }` y `public State Current { get; }`;
  - `public static State Evaluate(float triggerZ, float playerZ, float spawnDistance, float minAhead)`;
  - `public void Arm(PlayerHealth player, Transform tempRoot, bool mirror)`;
  - `public IReadOnlyList<EnemyHealth> Spawn()`: instancia, conecta y devuelve las instancias.
    `Update` lo llama cuando `Evaluate` devuelve `Fired`.
  - `public IReadOnlyList<Slot> Slots { get; }`, para los tests de plantillas.
- Produces `public class LevelBlock`:
  - `public const float Length = 150f`;
  - `public void Setup(PlayerHealth player, Transform tempRoot, bool mirror)`;
  - `public bool IsSetUp { get; }`;
  - `public static Quaternion MirrorX(Quaternion q) => new Quaternion(q.x, -q.y, -q.z, q.w)`.

`Evaluate`, con `ahead = triggerZ - playerZ`:
- `Waiting` si `ahead > spawnDistance`;
- `Fired` si `ahead >= minAhead`;
- `Discarded` en el resto de casos.

Si el jugador está destruido, `Update` no evalúa.

- [ ] **Step 1: Escribir los tests.** Prefab de prueba = GameObject con `EnemyHealth`.
  - `Evaluate_WaitsFarAway`: `(100, 0, 29, 6)` → `Waiting`.
  - `Evaluate_FiresAtSpawnDistance`: `(100, 71, 29, 6)` → `Fired`.
  - `Evaluate_DiscardsWhenTooClose`: `(100, 95, 29, 6)` → `Discarded`.
  - `Spawn_PlacesUnderTempRootAtSlot`: con el trigger en z = 60, la ranura `(-2.5, 1.2)` sin espejo → posición
    `(-2.5, 1.2, 60)`, padre `tempRoot` y `PassCleanup` presente.
  - `Spawn_MirrorNegatesX`: con espejo, x = 2.5.
  - `Spawn_DropOnlyWhereConfigured`: dos ranuras, una con premio → exactamente un `EnemyDrop`.
  - `Setup_MirrorsChildren`: un hijo en `(1, 0, 30)`, girado 30° en Y → `(-1, 0, 30)` y `MirrorX` aplicado.
  - `Setup_SecondCallIsIgnored`: el segundo `Setup(…, true)` no vuelve a reflejar la X.
  - `Setup_ArmsTriggersAndTracksRocks`: los `WaveTrigger` hijos quedan armados y `RockHazard`/`SolidHazard`
    reciben el jugador. Se comprueba el campo privado `player` con `SerializedObject` o por reflexión.
- [ ] **Step 2: Ejecutar.** Esperado: falla de compilación.
- [ ] **Step 3: Implementar.**
  - `Setup` actúa sobre los hijos directos del bloque. Con espejo, a cada uno le niega
    `localPosition.x` y le aplica `MirrorX` a su `localRotation`.
  - Después recorre `GetComponentsInChildren` para `Track` y `Arm`.
  - Las ranuras de oleada se reflejan en `Spawn`, no en `Setup`.
- [ ] **Step 4: Ejecutar** la suite completa. Esperado: PASS.
- [ ] **Step 5: Commit.** `feat(f3b): bloques de nivel con oleadas propias`

### Task 6: Sonidos, materiales y prefabs de premios y piezas

**Files:**
- Create: `Assets/Editor/LevelSounds.cs`, `Assets/Editor/Phase3BBuilder.cs`
- Test: `Assets/Editor/Tests/Phase3BBuilderTests.cs`
- Generated: `Assets/Audio/Level/{PickupCollect,PickupNoEffect,Checkpoint}.wav`, `Assets/Materials/Level/*.mat`,
  `Assets/Prefabs/Pickups/{SupplyRing,LaserUpgrade,BombCell,PickupBurst}.prefab`,
  `Assets/Prefabs/Level/{GateHigh,GateLow,HazardPillar,CheckpointArch}.prefab`

**Interfaces:**
- Consumes: `BuilderKit` (Task 1), `ToneSynth.Sweep` y `ToneSynth.Encode` (públicos).
- Produces:
  - `LevelSounds.WriteAll(string folder)`, con constantes `CollectPath`, `NoEffectPath` y `CheckpointPath`;
  - `Phase3BBuilder`: `BuildAll(bool ask)`, `BuildAllBatch()` y el menú *Tools/Brecha/Build Phase-3B*, más
    constantes públicas para cada ruta de prefab de arriba.

**Sonidos.**
- `Collect`: dos barridos ascendentes, 660→990 y 990→1320 Hz, de 0,09 s cada uno.
- `NoEffect`: 440→330 Hz, 0,12 s.
- `Checkpoint`: tres notas, 523, 659 y 784 Hz, de 0,12 s cada una.
- Ganancia ≤ 0,5.

**Materiales** (`Assets/Materials/Level`):
- `PickupGreen` `#3DFF8A`, `PickupCyan` `#38E8FF` y `PickupViolet` `#A86BFF`, emisivos ×3;
- `StripeYellow` `#F2C230`;
- `ArchCyan` `#38E8FF`, con emisión baja.
- El grafito y el marfil se reutilizan con los mismos valores de F2, en archivos propios de `Level`.

**Prefabs.**
- **Premios:** capa 10, `SphereCollider` trigger de radio 0,9, Rigidbody cinemático y `visual` hijo con las
  piezas del spec.
  - `SupplyRing`: 8 barras verdes en anillo de radio 0,6 y un signo + de dos cubos.
  - `LaserUpgrade`: un rombo marfil con dos chevrones cian.
  - `BombCell`: una cápsula violeta con dos bandas marfil.
- **`PickupBurst`:** un ParticleSystem de una ráfaga, con 24 partículas de vida 0,4–0,7 s, velocidad 2–5, que
  se desvanecen, y `stopAction = Destroy`. Cada premio lo tinta con su color, en una copia propia, mediante
  `startColor`.
- **`GateHigh` / `GateLow`:** pórtico de vigas grafito con franjas amarillas. Cubre x ±5 e y ±3,2. La abertura
  mide 2,2 u de alto, centrada en y = +1,2 (High) o −1,2 (Low), y a todo el ancho. Cada viga sólida es un hijo
  en la capa Hazard con `BoxCollider` trigger del tamaño de su malla y `SolidHazard`. Los postes laterales
  quedan en x = ±5,2 y no tienen collider.
- **`HazardPillar`:** columna grafito con franjas, de 0,6 × 7 × 0,6 u, en la capa Hazard, con `BoxCollider`
  trigger y `SolidHazard`.
- **`CheckpointArch`:**
  - dos pilares en x = ±5,5, de 0,6 × 7 u, sin collider;
  - dos vigas superiores, en y = +3,6 y +4,2;
  - luces `ArchCyan` y un anillo `wave`;
  - un `BoxCollider` trigger de 10 × 6 × 0,5 u en la raíz;
  - `AudioSource` y `CheckpointArch` conectados.

- [ ] **Step 1: Escribir los tests.**
  - `Pickups_HaveTriggerOnPickupLayer`: los tres prefabs tienen capa 10, un trigger de radio ≥ 0,9 y un
    `Pickup` con `Kind` correcto, `burst` y `collectClip` asignados.
  - `Gates_OpeningIsClear`: ningún `BoxCollider` de `GateHigh` cruza la franja y ∈ [0,1; 2,3]. Lo mismo para
    `GateLow` con [−2,3; −0,1]. Fuera de la franja, todo el rectángulo de vuelo x ±4, y ±2,5 está cubierto.
    Se muestrea en una rejilla de 0,25.
  - `Gates_EveryColliderHasVisibleMesh`: cada collider coincide con un `Renderer` del mismo objeto
    (sin daño invisible).
  - `Arch_TriggerCoversFlightBox`: los bounds del trigger contienen x ±4,5 e y ±3. Los pilares no tienen
    collider.
  - `Builder_Phase3IsIdempotent`: construir dos veces deja el mismo SHA1 en todos los prefabs generados.
- [ ] **Step 2: Ejecutar** `-testFilter Phase3BBuilderTests`. Esperado: falla.
- [ ] **Step 3: Implementar `LevelSounds` y `Phase3BBuilder`** (premios y piezas). `BuildAll` genera primero
  los sonidos y los materiales.
- [ ] **Step 4: Ejecutar** el builder y después los tests. Esperado: PASS. Abrir un prefab en Unity no está
  disponible en batch; basta con los tests.
- [ ] **Step 5: Commit**, con los `.meta` de todo lo generado. `feat(f3b): premios, compuertas, columnas y arco`

### Task 7: Plantillas de bloque y `LabBlocks`

**Files:**
- Create: `Assets/Scripts/Level/LabBlockRunner.cs`
- Modify: `Assets/Editor/Phase3BBuilder.cs`, `Assets/Editor/Tests/Phase3BBuilderTests.cs`
- Generated: `Assets/Prefabs/Level/{BlockRocks,BlockDrones,BlockGate,BlockCharge}.prefab` y
  `Assets/Scenes/LabBlocks.unity`

**Interfaces:**
- Consumes: todo lo anterior, y los prefabs `Scout`, `Charger` y `Sentry` de `Phase2BBuilder` (sus constantes
  de ruta).
- Produces `LabBlockRunner : MonoBehaviour`:
  - `[Serializable] struct Entry { LevelBlock block; bool mirror; int checkpointBefore; }`, donde
    `checkpointBefore` vale 0 si no hay arco, o 1 o 2;
  - campos: `player` (PlayerHealth), `arch` (CheckpointArch), `entries`, `startZ = 15`.
  - En `Start` crea `TempRoot`, instancia cada bloque en `startZ + i·150` y llama a `Setup`. Pone los arcos en
    el inicio del bloque, con `Configure(n)`, y registra `Crossed` en la consola con `Debug.Log`.

**Ventana de oleada móvil.** Si una oleada (`WaveTrigger`) contiene un Scout o un Charger y aparece en la Z local
`z`, la ventana es `[z − 29, z + 56]`: 6 s a 10 u/s, más 25 u por delante del jugador. Los triggers de oleada
quedan en z ∈ [49, 114] para que la ventana empiece después del margen seguro y acabe antes del final del margen
del bloque siguiente.

**Contenido** (z local; el builder fija las cifras exactas dentro de estas reglas):

| Plantilla | Contenido |
|---|---|
| `BlockRocks` | 4 filas de rocas en z ≈ 25, 40, 55, 70, alternando lados. Cada fila deja un hueco ≥ 2 × 2 en el lado contrario. Una pareja de Scouts en z = 114, a (−2,5; 1,2) con `LaserUpgrade` y (2,5; −1,2). Columnas `HazardPillar` en x = ±4,6, con z en [20, 80]. |
| `BlockDrones` | Scouts en z = 49, a (−2,5; 1,5) con `SupplyRing` y (2,5; 1,5). Scouts en z = 114, a (−2,5; −1,5) y (2,5; −1,5). Sin rocas en el espacio de vuelo. |
| `BlockGate` | `GateHigh` en z = 45 y `GateLow` en z = 100. Una Sentry en z = 72, a (2,8; −1,8) con `BombCell`. Columnas en [20, 130]. |
| `BlockCharge` | Un Charger en z = 49, a (0; 0) con `SupplyRing`. Scouts de recuperación en z = 114, a (−2,5; 0,5). |

Todas las plantillas tienen además:
- balizas `Beacon` en x = ±5,5, con z ≈ 2 y z ≈ 148;
- decorado lejano: `Beacon` a varias escalas en |x| ≥ 9.

**`LabBlocks.unity`.**
- Solo se genera si no existe. Para generarla, se copia `SampleScene.unity` con `File.Copy` y se importa.
  Después:
  - se desactivan los GameObjects que tengan `TileCreator` y `CombatWave`;
  - se añade un `LabBlockRunner` con el jugador de la escena, el arco y las entradas
    R, D, (arco 1) G, C, (arco 2) R'.
- Si ya existe, solo se reasignan las referencias del `LabBlockRunner`.
- No se añade a la lista de compilación.

- [ ] **Step 1: Escribir los tests** en `Phase3BBuilderTests`.
  Para estos tests, se instancian las plantillas y se hace `Physics.SyncTransforms`. Los obstáculos son los
  bounds de los colliders `RockHazard` y `SolidHazard`. "Interior" significa que cruzan |x| < 3,5.
  - `Templates_FreeLaneEverywhere`: para cada z en [0, 150) con paso 1, existe un cuadrado de 2 × 2 libre, con
    centro en x ±4, y ±2,5, contra los obstáculos que cortan ese z. Se muestrea en una rejilla de 0,25.
  - `Templates_SafeStart`: no hay obstáculos interiores con z < 20 ni `WaveTrigger` con z < 49.
  - `Templates_MobileWavesInOpenStretch`: en la ventana de cada oleada móvil no hay obstáculos interiores. Las
    oleadas con Sentry están exentas.
  - `Templates_PrizesAsSpecified`: los premios de cada plantilla coinciden con la tabla. Rocks tiene
    exactamente un `LaserUpgrade`, Drones un `SupplyRing`, Gate un `BombCell` en la ranura de la Sentry y
    Charge un `SupplyRing`.
  - `Templates_BeaconsHaveNoColliders`: ningún `Beacon` ni pilar de arco tiene collider. Las columnas
    `HazardPillar` solo aparecen con z ∈ [20, 130].
  - `LabBlocks_NotInBuildAndSampleSceneUnchanged`: `LabBlocks` no está en `EditorBuildSettings` y el SHA1 de
    `SampleScene` es el mismo antes y después de `BuildAll`.
  - `LabBlocks_RunnerWired`: la escena tiene un `LabBlockRunner` con jugador, arco y 6 entradas, y sus
    `TileCreator` y `CombatWave` están inactivos.
- [ ] **Step 2: Ejecutar.** Esperado: fallos.
- [ ] **Step 3: Implementar `LabBlockRunner` y la parte de plantillas y escena de `Phase3BBuilder`.** Las
  plantillas se crean como prefabs con hijos colocados: instancias de prefab de `RockHazard6/7/11`, `Gate*`,
  `HazardPillar` y `Beacon`, y nodos `WaveTrigger` con sus ranuras, escritas con `SerializedObject`.
- [ ] **Step 4: Ejecutar** el builder y después la suite completa, F2 incluido. Esperado: PASS y
  `git status` sin cambios en `SampleScene.unity`.
- [ ] **Step 5: Commit.** `feat(f3b): cuatro plantillas de bloque y escena LabBlocks`

### Task 8: Prueba jugable, entrega y contrato

**Files:**
- Create: `docs/superpowers/specs/2026-12-13-f3b-contenido-handoff.md`
- Modify: `docs/superpowers/specs/2026-12-13-f3-contrato-a-b.md`

- [ ] **Step 1: Añadir al contrato §1, regla 1,** que la barra de escudo (`FlightFeedback`) tiene que reflejar
  el valor tras `Restore`. Hoy solo se refresca en `Hit`.
- [ ] **Step 2: Escribir el handoff**, con la misma forma que el de F2: piezas, archivos, herramienta, cómo
  probar en `LabBlocks` y peticiones a A.
- [ ] **Step 3: Prueba jugable en `LabBlocks`.** La hace el usuario en Unity; el agente le da la lista.
  - Recoger cada premio: contracción, partículas y acorde. El `BombCell` sube el contador. Escudo y láser
    suenan como "sin efecto" hasta que A implemente su parte.
  - Abatir el primer Scout de Rocks suelta el `LaserUpgrade` por delante y dentro del alcance.
  - Cruzar cada compuerta por la abertura sin daño. Rozar una viga quita 25. El giro lo evita.
  - Cruzar los arcos: luz, onda, tono y `Crossed 1/2` en la consola, una sola vez cada uno.
  - El bloque R' está reflejado.
  - Consola sin errores, también tras morir y reintentar con R.
- [ ] **Step 4: Commit.** `docs(f3b): entrega y prueba de la fase 3 parte B`
