# Fase 3 · Parte B · Recorrido y recompensas — Diseño

Fecha: 2026-12-13 · Rama: `codex/f3-contenido` · Base: `ff326cf` (F1 + F2 integradas en `main`)
Contrato con A: [2026-12-13-f3-contrato-a-b.md](2026-12-13-f3-contrato-a-b.md)

## Intención

Completar la parte B de la fase 3 del [ROADMAP](../../../ROADMAP.md): el contenido que convierte el
corredor infinito en un nivel fijo de tres sectores. Son cuatro bloques de 150 u con oleadas, obstáculos y
balizas, la compuerta, los arcos de checkpoint y los tres premios que sueltan los enemigos.
A construye en paralelo el recorrido fijo (`TileCreator`/`TileDestroy` adaptados), el `RunController`
(vidas, muerte, reaparición, saltos 0–3) y los efectos de los premios dentro de la nave.

El [enunciado](../../Exercici3D-2026_27-Q1.pdf) pide para F3:
- dos checkpoints que permitan continuar tras perder la nave;
- elementos decorativos con los que la nave puede chocar y recibir daño, y un par de obstáculos que haya que esquivar;
- algunos enemigos que dejan tres tipos de objeto: *Supply Ring* (restaura parte del escudo), *Laser
  upgrade* (mejora el láser, se pierde al destruir la nave) y un tercero (bomba);
- toda interacción con respuesta sonora y visual, sin desapariciones simples.

Cada bug resta y el código ha de ser propio.

La parte B se hace **antes** que A sin bloquearse. Para eso se usa un contrato fijado de antemano (interfaces y
firmas). B no edita ningún archivo de A.

## Objetivos

1. **Premios.** `Pickup` con tres tipos y sus prefabs `SupplyRing` (+30 de escudo), `LaserUpgrade` (láser
   doble) y `BombCell` (+1 bomba). Giran y flotan. Al recogerlos se contraen, sueltan partículas y suenan.
   Se recogen una sola vez.
2. **Soltar premios.** `EnemyDrop` escucha `EnemyHealth.Died` y deja el premio por delante del jugador,
   dentro de los límites de vuelo. Es determinista: se configura en la oleada, no al azar.
3. **Bloques.** `LevelBlock` (150 u, 15 tramos de 10 u) con `WaveTrigger` hijos que lanzan sus oleadas
   solos cuando el jugador se acerca. A solo llama a `Setup(player, tempRoot, mirror)`.
4. **Cuatro plantillas**: `BlockRocks`, `BlockDrones`, `BlockGate`, `BlockCharge`. Cada una tiene balizas de
   entrada y salida, descansos y un carril libre en cada oleada.
5. **Obstáculos.** `Gate` (pórtico con abertura desplazada en altura) y `SolidHazard` (daño por contacto con
   caja). Las columnas de baliza próximas también dañan.
6. **Checkpoint.** `CheckpointArch` con trigger a todo el ancho y alto, evento `Crossed(int)`, se
   enciende y suena una vez.
7. **Herramienta y prueba.** *Tools ▸ Brecha ▸ Build Phase-3B* genera materiales, sonidos, prefabs y la
   escena de prueba `Assets/Scenes/LabBlocks.unity` (fuera de la compilación). Tests EditMode.
8. **Contrato con A** en Markdown, legible por un agente (Codex), con firmas exactas, reglas numeradas y un
   prompt listo para pegar.

## No objetivos

| Fuera de alcance | Quién / cuándo |
|---|---|
| Implementar `Restore` y `UpgradeLaser` en la nave, el láser doble y su pérdida al morir | A, F3 (contrato §1) |
| Recorrido fijo, composición 6/6/4, destrucción de bloques pasados, `RunController`, vidas, transición, saltos 0–3 | A, F3 |
| Colocar los arcos a 900 u y 1800 u, escuchar `Crossed`, guardar el punto de reaparición | A, F3 |
| HUD de vidas | A, F3–F4 |
| Jefe y arena | B y A, F4 |
| Variación estética por sector (refinería industrial frente a cinturón) | F5, si hay tiempo |

## Anti-objetivos

- Tocar archivos de A: `SampleScene.unity`, `ProjectSettings/*`, `InputSystem_Actions`, `TileCreator`,
  `TileDestroy`, `CombatWave`, `EnemyHealth`, `PlayerHealth`, `PlayerWeapons`, `MoveShip` y demás scripts de
  la nave. Si hace falta algo, va al contrato como petición.
- Editar YAML de escenas o prefabs a mano.
- Rutas imposibles: toda oleada y obstáculo deja un hueco transitable en X/Y dentro de ±4 / ±2,5.
- Daño invisible: todo volumen que daña coincide con una pieza visible.
- Premios que dependan del azar o que aparezcan detrás o fuera del alcance del jugador.
- Desapariciones simples: premio, arco y enemigo pasado se contraen o se desvanecen, nunca se apagan de golpe.

## Enfoques considerados

**Dependencia de la nave (lo que necesitan los premios de escudo y láser):**
1. **A implementa los métodos y B llama mediante interfaces fijadas en el contrato (elegido).** A ya edita
   `PlayerHealth` y `PlayerWeapons` en F3 para la reaparición (escudo lleno, bombas iniciales, perder el láser
   doble). Así se evitan conflictos en los mismos archivos y reglas decididas dos veces. B compila y prueba ya:
   sin receptor, el premio se recoge con su respuesta audiovisual y sin efecto. La bomba funciona hoy con el
   `AddBomb()` que ya existe.
2. B añade los métodos primero con permiso de A. Es más rápido, pero choca con la reaparición de A en los mismos
   archivos. Descartado.
3. Esperar a A. Bloquea a B. Descartado.

**Arranque de oleadas:**
1. **Cada bloque lanza sus oleadas al acercarse el jugador (elegido).** El `RunController` de A queda simple
   (crear, `Setup`, destruir) y los bloques se prueban solos en LabBlocks.
2. El `RunController` lee una lista de oleadas por distancia. Acopla a B al código de A y no deja probar sin A.

**Construcción:** herramienta de Editor que genera prefabs y escena con `PrefabUtility`, como el
`Phase2BBuilder` de F2. Es reproducible, no toca YAML a mano, reutiliza los hijos por nombre y conserva los ids.
El montaje manual se descarta.

## Diseño

### Archivos

| Archivo | Contenido |
|---|---|
| `Assets/Scripts/Pickups/PickupReceivers.cs` | `IShieldReceiver`, `ILaserReceiver` (contrato) |
| `Assets/Scripts/Pickups/Pickup.cs` | Premio: tipo, giro, recogida, respuesta, limpieza al quedar atrás |
| `Assets/Scripts/Pickups/EnemyDrop.cs` | Suelta un premio al morir el enemigo |
| `Assets/Scripts/Level/LevelBlock.cs` | Raíz del bloque, `Setup`, espejo |
| `Assets/Scripts/Level/WaveTrigger.cs` | Oleada de un bloque: ranuras enemigo + posición + premio |
| `Assets/Scripts/Level/PassCleanup.cs` | Contrae y destruye un enemigo que ya quedó atrás |
| `Assets/Scripts/Level/SolidHazard.cs` | Daño por contacto con BoxCollider |
| `Assets/Scripts/Level/CheckpointArch.cs` | Trigger, índice, evento `Crossed`, encendido |
| `Assets/Scripts/Enemies/EnemyBehaviour.cs` | (de B) añade `SetShotParent(Transform)` |
| `Assets/Editor/Phase3BBuilder.cs` | Genera todo lo anterior |
| `Assets/Editor/Tests/*F3*` | Tests EditMode |
| `Assets/Prefabs/Pickups/`, `Assets/Prefabs/Level/` | Prefabs generados |
| `Assets/Audio/Level/` | Sonidos sintetizados con `ToneSynth` |
| `Assets/Scenes/LabBlocks.unity` | Escena de prueba |

### Premios (`Pickup`)

- Capa `Pickup`, `SphereCollider` trigger de radio ~0,9 (generoso para que recoger sea fácil). Lo detecta el
  Rigidbody del jugador con el mismo patrón que `RockHazard` (`other.attachedRigidbody` con `PlayerHealth`).
- **Efecto por tipo.** `Shield` busca `IShieldReceiver` en el jugador y llama a `Restore(amount=30)`. `Laser`
  busca `ILaserReceiver` y llama a `UpgradeLaser()`. `Bomb` llama a `PlayerWeapons.AddBomb()`.
- **Recogida.** Si el jugador está destruido no se recoge. Si no, se recoge siempre una sola vez, aunque el
  efecto no se aplique (tope o receptor ausente). La respuesta es la misma (decisión de B: el jugador siempre
  ve que lo tocó). Un tono más grave indica que no tuvo efecto.
- **Respuesta.**
  - En vuelo: giro continuo y flotación suave.
  - Al recogerlo: el collider se apaga, la pieza se contrae y sube unos 0,25 s, salta una explosión de
    partículas del color del tipo y suena un acorde corto.
  - Después se destruye. Las partículas y el sonido viven fuera de la jerarquía y terminan solos.
- **Limpieza.** Si el jugador lo deja atrás más de 2 u, se contrae y se destruye. No hay desaparición simple.
- **Visual (primitivas).** `SupplyRing`: aro de 8 barras verdes y signo +. `LaserUpgrade`: dos chevrones cian
  en un rombo. `BombCell`: cápsula violeta con dos bandas claras. Las tres siluetas se distinguen sin color.

### Soltar premios (`EnemyDrop`)

- `WaveTrigger` se lo añade al enemigo instanciado cuando la ranura tiene premio. No va en los prefabs base de
  enemigo.
- En `Died`, el premio aparece en la X/Y del enemigo, recortada a ±3,4 / ±2,1 (85 % de los límites). La Z es
  `max(z del enemigo, z del jugador + 8)`, para que no aparezca encima ni detrás tras una embestida.
- Va bajo el `tempRoot`. Sin raíz, va a la raíz de la escena.

### Bloques (`LevelBlock`, `WaveTrigger`)

- `LevelBlock.Length = 150`. El bloque empieza en su Z local 0 y crece en +Z. El X/Y local 0 es el eje del raíl.
- `Setup(PlayerHealth player, Transform tempRoot, bool mirror)`, llamado una vez tras instanciar:
  - entrega el jugador a cada `RockHazard` (`Track`) y a cada `WaveTrigger`;
  - con `mirror`, niega la X local y refleja el giro en Y de los hijos de contenido y de las ranuras de oleada.
    La abertura de la compuerta es vertical y no cambia.
  - Sin `Setup`, el bloque es inerte y sus oleadas no salen. Los enemigos colocados a mano ya se comportaban
    así en F2.
- **`WaveTrigger`.** Está en la Z local donde aparecen sus enemigos. Tiene ranuras
  `{ EnemyHealth prefab; Vector2 position; Pickup drop; }`.
  - Dispara una vez cuando `jugador.z + spawnDistance(29) ≥ z`, igual que `CombatWave`.
  - Al disparar instancia bajo `tempRoot`, llama a `SetTarget` y a `SetShotParent(tempRoot)`, y añade
    `PassCleanup` y, si toca, `EnemyDrop`.
  - No dispara si el jugador está destruido.
  - Se descarta, sin disparar, si al cruzar su distancia la Z de aparición ya queda a menos de 6 u por delante
    del jugador. Ocurre al reconstruir con un bloque previo cargado.
- **`PassCleanup`** va en cada enemigo, no en el bloque, para que funcione aunque A destruya el bloque antes.
  Repite la regla de `CombatWave`: entre 0 y 2 u por detrás se contrae y a partir de 2 u se destruye. No da
  muerte ni premio.
- **El bloque es todo el corredor (decisión de B).** Contiene rocas, compuertas, balizas y decorado lejano.
  El recorrido fijo de A deja de colocar `Tile1–4` al azar; si no, sus rocas romperían el carril libre y el
  margen seguro. Va en el contrato §2.
- **Oleadas en tramos despejados (decisión de B).** Scouts y Chargers se mantienen 16–18 u por delante del
  jugador y no se quedan en la Z de su oleada. Por eso, mientras una oleada de enemigos móviles está activa
  (desde que aparece hasta unos 6 s después), no hay filas de rocas ni compuertas en los 25 u por delante
  del jugador. La Sentry es fija y sí puede ir junto a una compuerta. El test de carril libre comprueba los
  obstáculos estáticos. El hueco entre enemigos y obstáculos lo garantiza esta regla de colocación.
- **Margen de reaparición.** Los primeros 20 u de cada bloque (2 s) no tienen obstáculos en el espacio de vuelo
  ni oleadas cuyo ataque llegue antes. Como toda reaparición y salto cae en un inicio de bloque, eso garantiza
  los 2 s seguros del ROADMAP.
- **Carril libre.** Cada fila de rocas y cada oleada deja libre al menos un hueco de 2 × 2 u en el espacio
  de vuelo. Una prueba EditMode lo comprueba para las rocas y las compuertas de cada plantilla.

### Las cuatro plantillas

Todas tienen balizas de entrada (z ≈ 2) y salida (z ≈ 148) a x = ±5,5, fuera del alcance y sin collider,
con 20 u limpias al inicio y 15–20 u tranquilas al final. Las columnas de baliza que dañan (x = ±4,6, con
`SolidHazard`) solo aparecen en el tramo de contenido (z 20–130), nunca en el margen seguro. Las lejanas
son decorado sin collider.

| Plantilla | Contenido (z local) | Premio garantizado |
|---|---|---|
| `BlockRocks` | 3–4 filas de rocas que obligan a moverse en X, alternando lados, y una pareja de Scouts | `LaserUpgrade` en el primer Scout |
| `BlockDrones` | 2 oleadas de Scouts cruzando a alturas distintas, sin rocas en el espacio de vuelo (las ventanas de oleada ocupan todo el tramo) | `SupplyRing` |
| `BlockGate` | Dos compuertas (abertura alta y baja) y una Sentry sobre roca entre ambas | `BombCell` en la Sentry |
| `BlockCharge` | Una oleada de Chargers (1–2) y luego 40–50 u de recuperación con una pareja de Scouts | `SupplyRing` |

Cada copia de una plantilla suelta los mismos premios: `Setup` no los cambia (decisión del usuario). Con la
composición sugerida, una partida completa da 4 `LaserUpgrade` (útiles de nuevo tras morir), 8 `SupplyRing`
(240 de escudo) y 3 `BombCell`.

Las posiciones exactas las decide B en la herramienta, respetando estas reglas.
Composición sugerida a A, que es quien decide:
- S1 = R D R' D' R D'
- S2 = G D G' R G D'
- S3 = C G' C' R

Aquí `'` significa espejo, y la primera mejora llega en el primer bloque.

### Compuerta y obstáculos

- **`Gate`**: pórtico de vigas grafito con franjas amarillas, a todo el ancho de vuelo, con una abertura
  horizontal de unos 2,2 u de alto. En la variante alta, la abertura está en y ≈ +1,2. En la baja, en
  y ≈ −1,2. Solo las vigas sólidas llevan `BoxCollider` trigger con `SolidHazard` (capa Hazard), ajustado a su
  malla. El láser enemigo y el del jugador se detienen en ella porque está en la capa Hazard.
- **`SolidHazard`**: igual que `RockHazard`, pero con caja. Hace 25 de daño mediante `PlayerHealth.TakeDamage`,
  así que la protección y el giro lo evitan. Al pasar la nave, la pieza se contrae para no tapar la cámara,
  como hace la roca.
- Las rocas son las `RockHazard6/7/11` existentes.

### Checkpoint (`CheckpointArch`)

- Arco doble iluminado. Sus pilares quedan fuera del alcance (x = ±5,5) y no dañan. El trigger cubre el
  espacio de vuelo completo (≥ 9 × 6 u) y es fino en Z.
- `Configure(int index)` (1 o 2) lo llama A al instanciar. Hay un único prefab para los dos arcos.
- `event Action<int> Crossed` se dispara una sola vez, cuando el Rigidbody del jugador entra en el trigger. Si
  el jugador está destruido no se dispara.
- **Respuesta.** Las luces pasan de cian tenue a intenso con una onda que se expande y suena un tono
  ascendente.
- El aviso de texto del HUD es cosa de A, si lo quiere: puede usar el mismo evento.

### Herramienta y escena de prueba

- *Tools ▸ Brecha ▸ Build Phase-3B*:
  - genera materiales (paleta de F2 + verde, violeta, amarillo de franja), sonidos (recoger, recoger sin
    efecto, checkpoint), el prefab de partículas `PickupBurst` y los prefabs de premios, nivel y bloques;
  - genera también `LabBlocks.unity`;
  - pide confirmación antes de sobrescribir, reutiliza los hijos por nombre y conserva los ids, como en F2.
- **`LabBlocks.unity`.** Copia de `SampleScene`:
  - tiene desactivados `TileCreator` y `CombatWave`;
  - un `LabBlockRunner` coloca en fila R, D, arco 1, G, C, arco 2, R' desde z = 15, llama a `Setup` con una raíz
    temporal propia y registra `Crossed` en la consola.
- Reintentar con R (F1) recarga la escena.
- **LabBlocks se genera una vez (decisión de B).** Es una copia de la `SampleScene` actual, de antes del
  trabajo de A en F3. Si la escena ya existe, la herramienta solo actualiza el `LabBlockRunner` y sus
  referencias, sin volver a copiar `SampleScene`. Así no tiene que conocer los tipos nuevos de A.

### Tests EditMode

- Recorte y Z del premio soltado.
- Una sola recogida y sin recogida con el jugador destruido. Hay receptor falso para escudo y láser.
- Recogida sin receptor: hay respuesta y no hay error.
- Regla de disparo y de descarte de `WaveTrigger`.
- Espejo de X.
- `Crossed` una sola vez.
- Carril libre por plantilla.
- La herramienta es idempotente.

## Qué queda para quien construya

- Las posiciones exactas de rocas, oleadas y balizas en cada plantilla, dentro de las reglas.
- Los tiempos de animación, los colores exactos y los tonos de los sonidos.
- Cómo hace `LabBlockRunner` para reutilizar el reintento de F1.
