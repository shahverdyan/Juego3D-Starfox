# Fase 4 · Parte B · Entrega

Rama `codex/f4-jefe`.

- Diseño: [2026-12-13-f4b-jefe-design.md](2026-12-13-f4b-jefe-design.md)
- Contrato con A: [2026-12-13-f4-contrato-a-b.md](2026-12-13-f4-contrato-a-b.md)
- Plan: [../plans/2026-12-13-f4b-jefe.md](../plans/2026-12-13-f4b-jefe.md)

## Qué hay

| Pieza | Archivo | Resumen |
|---|---|---|
| Jefe | `Assets/Scripts/Boss/BossController.cs` | `Setup(player, tempRoot)`, `Current`, `HealthFraction`, `Vulnerable`, `Fury`, `event Defeated` (una vez) y `event StateChanged`. Ciclo por temporizador en `Tick`: entrada → aviso → ataque (abanico y ráfaga alternos) → placas abiertas → núcleo expuesto con fuego de presión → cierre → pausa. |
| Reglas puras | `Assets/Scripts/Boss/BossPattern.cs` | Abanico de 3 filas fijas (y = −1,8, 0, +1,8) × 11 posiciones (x = −5…+5), hueco de 3 que se mueve 2 entre descargas dentro de la caja de vuelo. Tiempos y cantidades de furia. |
| Placas | `Assets/Scripts/Boss/ArmorPlate.cs` | `EnemyHealth` propio de 100000. Cada impacto: chispa azulada, golpe metálico y sacudida, sin daño al núcleo. |
| Impacto en el núcleo | `Assets/Scripts/Boss/ImpactFeedback.cs` | Chispa caliente y zumbido agudo en cada impacto que hace daño. |
| Escena de prueba | `Assets/Scripts/Boss/LabBossRunner.cs` | Fija la nave en Z = 0, crea el jefe y registra estados y la victoria en consola. |
| Enemigos (de B) | `EnemyHitReaction.cs`, `EnemyTelegraph.cs` | `restColor`/`RestColor` (el núcleo vuelve a su brillo tras el destello) y `SetPalette`/`IdleColor` (la corona cambia de color en furia). Los demás enemigos no cambian. |
| Prefabs | `Assets/Prefabs/Boss/` | `Warden` y los efectos `PlateSpark` (azul), `CoreSpark` (blanco cálido) y `MuzzleFlash` (naranja). |
| Materiales | `Assets/Materials/Boss/` | `BossCore` y `BossCrownTip`. El resto se reutiliza de F2 y F3. |
| Sonidos propios | `Assets/Audio/Boss/` | Entrada, aviso, apertura, golpe en placa, impacto en núcleo, rugido de furia y explosión (`BossSounds`, que usa `ToneSynth`). |
| Herramienta | `Assets/Editor/Phase4BBuilder.cs` | *Tools ▸ Brecha ▸ Build Phase-4B*. Genera todo lo anterior y `Assets/Scenes/LabBoss.unity` (fuera de la compilación). Reconstruir deja los archivos idénticos. Los valores ajustados en las pruebas los fija el builder. |
| Tests | `Assets/Editor/Tests/BossTests/` | Patrón, explosiones, ciclo completo, furia, fuego de presión, muerte del jugador, victoria única, destrucción desde fuera, placas, cableado del prefab, sonidos y materiales. |

## El combate (valores finales)

| Fase | Valor |
|---|---|
| Entrada | 4 s desde Z local +140 hasta +26, invulnerable |
| Aviso | 0,9 s (×0,75 en furia). Las 8 luces de la corona pulsan y suena un tono |
| Abanico | 2 descargas cada 0,45 s (3 en furia), 24 disparos por descarga, 22 u/s, 15 de daño |
| Ráfaga | 5 disparos cada 0,16 s (7 en furia), dirigidos a la nave, 28 u/s, 10 de daño |
| Placas | Abrir y cerrar en 0,3 s |
| Núcleo expuesto | 2,5 s. Fuego de presión dirigido a la nave desde los 0,3 s, cada 0,5 s (0,35 s en furia), 24 u/s, 10 de daño |
| Pausa | 0,4 s |
| Salud del núcleo | 1100 |
| Furia (≤ 50 %) | Núcleo, luces, franjas y aro en rojo; la corona gira 1,8 veces más rápido; rugido |
| Muerte | `Protect(4 s)` a la nave, 4 explosiones en 2 s, explosión final, `Defeated` 1,5 s después |

Los disparos salen de las luces de la corona, con un destello naranja por luz y descarga.

## Corrección de los materiales (afecta a F2 y F3)

El commit `dd27ef3` de F3 guardó los materiales de enemigo sin `_EMISSION`. La causa estaba en el builder de
B, no en A. `BuilderKit.Material` marcaba los materiales como no emisivos (`globalIlluminationFlags = None`) y
la validación de materiales de URP, que el editor ejecuta al importar, apaga `_EMISSION` a partir de ese
indicador. En el editor no había destello de impacto, ni ojos ni brillos de premios. Ahora se usa
`RealtimeEmissive` y se han regenerado los materiales de F2, F3 y F4 (una línea por material). El test
`GeneratedMaterialsSurviveUrpValidation` ejecuta esa misma validación sobre cada material generado.

## Prueba jugable en LabBoss (superada el 2026-12-13)

Cuatro pruebas del usuario en `LabBoss.unity`, con ajustes entre ellas:

| Prueba | Duración | Resultado y cambios |
|---|---:|---|
| 1 | 50,6 s | Se esquiva, las placas bloquean y suenan. Más cerca (36 → 26 u), furia visible, respuesta al dañar el núcleo. La revisión de código pidió el abanico de 3 filas y retrasar la victoria tras la explosión. |
| 2 | 37,0 s | Distancia y 3 filas bien. La furia no se veía y los brillos de los enemigos tampoco: se encontró y corrigió la causa en `BuilderKit`. |
| 3 | — | Los enemigos ya brillan. Más difícil: fuego con el núcleo expuesto y ventanas más cortas y frecuentes. |
| 4 | 50 s | Duración en objetivo. Los disparos parecían salir del centro: ahora salen de las luces de la corona con destello. |

Consola sin errores en todas. Suite EditMode: 140/140 (147/147 tras los menores).

## Cómo regenerar y probar

1. Cerrar escenas con cambios sin guardar y ejecutar *Tools ▸ Brecha ▸ Build Phase-4B*.
2. Abrir `Assets/Scenes/LabBoss.unity` y pulsar Play. La consola muestra cada estado con la salud del núcleo
   y `LabBoss: Defeated after …s`.
3. Ejecutar la suite completa regenera `LabB.unity` y `LabBlocks.unity` a partir de `SampleScene` (tests de
   F2 y F3). Esos cambios no forman parte de la fase: descartarlos con `git checkout`.

## Peticiones a A (integración)

El detalle está en el [contrato](2026-12-13-f4-contrato-a-b.md) §1–§4. En resumen:

1. Instanciar `Assets/Prefabs/Boss/Warden.prefab` como hijo de `tempRoot`, en `(0, 0, route.StartZ(route.Count))`
   y con rotación identidad, cada vez que se entra en la arena (por el recorrido o con la tecla 3). Llamar a
   `Setup(player, tempRoot)` justo después.
2. Mostrar la victoria con `BossController.Defeated`. Llega 1,5 s después de la explosión final, así que se
   puede vaciar `tempRoot` en ese momento.
3. Barra de salud del jefe con `HealthFraction`, oculta si no hay jefe. Opcional: resaltarla con `Vulnerable`.
4. Morir contra el jefe devuelve al checkpoint 2 y crea un jefe nuevo al volver. Nunca reutilizar uno ya
   preparado.

## Menores de la revisión (corregidos)

- Las 4 explosiones pequeñas alternan una luz de la corona y una placa (`BossPattern.BlastPoint`).
- Si la nave muere durante la entrada, el jefe pasa a la pausa sin un fotograma de aviso.
- El núcleo brilla 1,8 veces más mientras está expuesto (también en rojo durante la furia).
- La salud inicial del núcleo se vuelve a leer en el primer `Tick` si el núcleo aún no había despertado.
- Tras un parón, como mucho sale una descarga o un disparo por fotograma.

Suite EditMode tras las correcciones: 147/147.
