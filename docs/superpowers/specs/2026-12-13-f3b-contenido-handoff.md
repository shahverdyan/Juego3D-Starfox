# Fase 3 · Parte B · Entrega

Rama `codex/f3-contenido`.

- Diseño: [2026-12-13-f3b-contenido-design.md](2026-12-13-f3b-contenido-design.md)
- Contrato con A: [2026-12-13-f3-contrato-a-b.md](2026-12-13-f3-contrato-a-b.md)
- Plan: [../plans/2026-12-13-f3b-contenido.md](../plans/2026-12-13-f3b-contenido.md)

## Qué hay

| Pieza | Archivo | Resumen |
|---|---|---|
| Interfaces del contrato | `Assets/Scripts/Pickups/PickupReceivers.cs` | `IShieldReceiver.Restore(int)` e `ILaserReceiver.UpgradeLaser()`. Las implementa A en la nave. |
| Premio | `Assets/Scripts/Pickups/Pickup.cs` | Tipos Shield (+30), Laser y Bomb. Gira y flota. Se recoge una vez. Se contrae y sube mientras suenan partículas y un acorde. Sin efecto (tope o sin receptor) suena un tono grave. Si queda atrás, se contrae y desaparece. |
| Soltar premio | `Assets/Scripts/Pickups/EnemyDrop.cs` | Lo añade la oleada. Al morir el enemigo deja el premio en X ±3,4, Y ±2,1 y como mínimo 8 u por delante del jugador, bajo `tempRoot`. |
| Limpieza de enemigos | `Assets/Scripts/Level/PassCleanup.cs` | Va en cada enemigo. Lo contrae y lo destruye 2 u por detrás, aunque A ya haya destruido su bloque. |
| Bloque | `Assets/Scripts/Level/LevelBlock.cs` | 150 u. `Setup(player, tempRoot, mirror)` entrega el jugador a rocas y columnas, arma las oleadas y, con espejo, refleja la X. Una segunda llamada se ignora. |
| Oleada | `Assets/Scripts/Level/WaveTrigger.cs` | Sale cuando el jugador está a 29 u. Se descarta si queda a menos de 6 u. Instancia bajo `tempRoot` y llama a `SetTarget`, `SetShotParent`, `PassCleanup` y, si toca, `EnemyDrop`. |
| Obstáculo de caja | `Assets/Scripts/Level/SolidHazard.cs` | 25 de daño por contacto mediante `PlayerHealth.TakeDamage`, así que el giro lo evita. Se contrae al pasarlo. |
| Checkpoint | `Assets/Scripts/Level/CheckpointArch.cs` | `Configure(1/2)`, `Index`, `event Crossed(int)` una sola vez. Luces que se encienden, onda y tono. No daña. |
| Enemigos (de B) | `Assets/Scripts/Enemies/EnemyBehaviour.cs` | Nuevo `SetShotParent(Transform)`. |
| Prefabs de premios | `Assets/Prefabs/Pickups/` | `SupplyRing`, `LaserUpgrade` y `BombCell`, cada uno con su ráfaga de partículas (`*Burst`). |
| Prefabs de nivel | `Assets/Prefabs/Level/` | `GateHigh` y `GateLow` (abertura de 2,2 u a y = ±1,2), `HazardPillar` y `CheckpointArch`. Bloques `BlockRocks`, `BlockDrones`, `BlockGate` y `BlockCharge`. |
| Sonidos propios | `Assets/Audio/Level/` | Recoger, recoger sin efecto y checkpoint (`LevelSounds`, que usa `ToneSynth`). |
| Herramienta | `Assets/Editor/Phase3BBuilder.cs` y `BuilderKit.cs` | *Tools ▸ Brecha ▸ Build Phase-3B*. Reconstruir con los mismos valores deja los archivos idénticos. `BuilderKit` es la fontanería compartida con el builder de F2, y la salida de F2 no cambia. |
| Escena de prueba | `Assets/Scenes/LabBlocks.unity` | Copia de la `SampleScene` de hoy, con `TileCreator` y `CombatWave` desactivados. `LabBlockRunner` coloca R, D, arco 1, G, C, arco 2, R' y D'. Fuera de la lista de compilación. |
| Tests | `Assets/Editor/Tests/` | 88 tests EditMode en total, F2 incluido. Comprueban: carril libre de 2 × 2 en todo bloque, 20 u seguras al inicio, sin obstáculos en la ventana de oleadas móviles, premio correcto por plantilla, abertura de las compuertas libre y collider igual a malla. |

**Premios por plantilla**, iguales en cada copia:

| Plantilla | Premio | Lo suelta |
|---|---|---|
| Rocks | `LaserUpgrade` | primer Scout |
| Drones | `SupplyRing` | primer Scout de la primera oleada |
| Gate | `BombCell` | la Sentry |
| Charge | `SupplyRing` | el Charger |

Si se retocan los prefabs a mano en Prefab Mode, **no volver a ejecutar el builder**, porque pisaría los
cambios. El diálogo lo recuerda. `LabBlocks` solo se copia la primera vez. Después, el builder solo reconecta el
`LabBlockRunner`.

## Prueba jugable en LabBlocks (pendiente, la hace una persona)

Abrir `Assets/Scenes/LabBlocks.unity` y pulsar Play.

- [ ] Recoger cada premio: se contrae, salen partículas de su color y suena el acorde. `BombCell` sube el
      contador de bombas. `SupplyRing` y `LaserUpgrade` suenan como "sin efecto" hasta que A implemente su parte
      (§1 del contrato).
- [ ] Abatir el primer Scout de Rocks suelta el `LaserUpgrade` por delante y dentro del alcance. Si un Scout no
      se abate, no suelta nada y se contrae al quedar atrás.
- [ ] Rocks: las filas obligan a moverse de lado y siempre hay hueco.
- [ ] Gate: se cruza la compuerta alta por arriba y la baja por abajo sin daño. Rozar una viga quita 25 y el
      giro (Shift) lo evita. La Sentry suelta la `BombCell`.
- [ ] Charge: el Charger suelta el `SupplyRing` y después llega un tramo tranquilo.
- [ ] Cruzar los arcos: luz, onda, tono y en la consola `LabBlocks: checkpoint 1 crossed` y luego `2`, una sola
      vez cada uno.
- [ ] El bloque R' (tras el arco 2) tiene las filas en el lado contrario que el primer R.
- [ ] Las columnas con franjas dañan al rozarlas en el borde. Las balizas de entrada y salida y el decorado
      lejano no dañan.
- [ ] Consola sin errores ni referencias perdidas, también tras morir y reintentar con R.

## Peticiones a A (integración)

Todo está en el [contrato](2026-12-13-f3-contrato-a-b.md). En resumen:

1. Implementar `IShieldReceiver` en `PlayerHealth` (y refrescar la barra al curar) e `ILaserReceiver` en
   `PlayerWeapons`, con láser doble que se pierde al morir.
2. Recorrido fijo con `LevelBlock` (sin `Tile1–4` al azar). Llamar a `Setup` una vez y destruir los bloques
   pasados.
3. Dos `CheckpointArch` a 900 u y 1800 u, con `Configure` y suscritos a `Crossed`.
4. Los bloques son de un solo uso (§2.5). En cada reaparición y salto, destruir los bloques, vaciar `tempRoot`
   y volver a instanciar los bloques desde el prefab con `Setup`. Retirar o desactivar `CombatWave` en `SampleScene`.

La petición 3 de F2 (`shotParent`) queda cubierta: el bloque llama a `SetShotParent(tempRoot)`.
