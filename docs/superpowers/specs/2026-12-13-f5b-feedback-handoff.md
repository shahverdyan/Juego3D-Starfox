# Fase 5 · Parte B · Entrega

Rama `codex/f5-feedback`, con la fase 5A de A (PR #7) ya integrada.

- Diseño: [2026-12-13-f5b-feedback-design.md](2026-12-13-f5b-feedback-design.md)
- Plan: [../plans/2026-12-13-f5b-feedback.md](../plans/2026-12-13-f5b-feedback.md)

## Qué hay

| Pieza | Archivo | Resumen |
|---|---|---|
| Respuesta compartida | `Assets/Scripts/Feedback/ImpactFeedback.cs` | Antes estaba en `Scripts/Boss/` y conserva el mismo GUID. Reproduce efecto y sonido en un punto. Con un `EnemyHealth` en el mismo objeto responde sola a cada impacto; los obstáculos y los contactos la llaman con `Play(point)`. Agrupa las llamadas separadas por menos de 0,05 s. Sin `voice`, el sonido sale de una fuente temporal con `spatialBlend` 0,3 para que se oiga desde la cámara. |
| Obstáculos | `RockHazard.cs`, `Level/SolidHazard.cs` | Campo opcional `feedback`. Responden solo si el golpe hace daño, así que el giro no da respuesta. `RockHazard.Touch(Rigidbody)` es nuevo. |
| Contacto de enemigos | `Enemies/EnemyBehaviour.cs` | Campo `contactFeedback` en el hijo `ContactFeedback` y nuevo método `Contact(Rigidbody)`. Una sola respuesta por enemigo. |
| Efecto | `Assets/Prefabs/Level/HazardSpark.prefab` | De 12 a 18 chispas pequeñas que se apagan en 0,2–0,4 s, sin destello propio. |
| Sonidos | `Assets/Audio/Enemies/EnemyHit.wav`, `Assets/Audio/Level/HazardHit.wav` | Tic metálico al dañar un enemigo y golpe grave al chocar. Generados con `ToneSynth` y `LevelSounds`. |
| Herramienta | `Assets/Editor/FeedbackAssets.cs`, `Phase2BBuilder`, `Phase3BBuilder` | Generan y conectan todo. Las rocas de F1 (`RockHazard6/7/11`) se editan con `LoadPrefabContents`: solo se añade el componente. Reconstruir deja los archivos idénticos. |

## Respuesta de cada interacción (valores finales)

| Interacción | Efecto | Sonido | Volumen |
|---|---|---|---|
| Láser o bomba daña a Scout, Charger o Sentry | `PulseHit` de A, con destello y sacudida (`EnemyHitReaction`) | `PulseImpact` (A) y `EnemyHit` (B) | 0,5 en el tic |
| La nave choca con una roca, compuerta o pilar | `HazardSpark` y el anillo `ContactPulse` de A | `HazardHit` y el golpe de la nave (A) | 0,7 |
| Un enemigo embiste o toca la nave | `HazardSpark` | `HazardHit` | 0,7 |
| Muerte de enemigo | `TargetBreak` de A, sin cambios | `Breakup` (A) | — |
| Jefe | Sin cambios respecto a la fase 4 | — | — |

## Prueba jugable (2026-12-13)

- `LabBlocks`: choques con roca, pilar y compuerta, con y sin giro; los tres enemigos destruidos con láser y con
  bomba; embestida del Charger. El usuario lo dio por bueno.
- Primera prueba: un **cuadrado rojo** grande al chocar con una roca. La causa era el destello de `HazardSpark`,
  dibujado con `IonSpark.mat`, un material opaco y sin textura que a 0,6–1,5 u se ve como un cuadrado. Se quitó
  el destello y quedaron solo las chispas. El test `HazardSparkIsOnlySmallSparks` impide que vuelva a pasar.
- `LabBoss`: sin regresiones.
- Suite EditMode: 179/179.

## Peticiones y avisos para A

1. **Sonido de desvío (opcional, ROADMAP «game feel»).** Ahora el giro muestra el anillo cian al empezar, pero no
   hay respuesta cuando bloquea un golpe. `PlayerHealth.TakeDamage` devuelve `false` mientras la nave está
   protegida, así que basta con que `FlightFeedback` reproduzca un sonido en ese momento. B puede generar
   `Deflect.wav` con `ToneSynth` si A lo quiere.
2. **Aviso: B ha tocado `RockHazard.cs` y los tres prefabs `RockHazard*`.** Se añadieron el campo opcional
   `feedback` y el método `Touch(Rigidbody)`, y el componente `ImpactFeedback` en los prefabs. El daño no cambia.
3. **Aviso: el punto de contacto ahora está en la superficie del obstáculo o del enemigo**, no en la de la nave.
   Ese punto llega a `PlayerHealth.Hit`, así que las chispas y el `ContactPulse` de `FlightFeedback` se desplazan
   unos centímetros.
4. **Dependencia de `PlayerWeapons`.** La regla de la fase 5A, que deja la chispa del láser a cualquier enemigo
   con `ImpactFeedback`, ahora afecta a los tres enemigos. B les puso `PulseHit` como efecto para que se vean
   igual que antes. Si A cambia esa regla, hay que avisar a B; si no, la chispa saldría dos veces.
5. **Aviso: limpieza de duplicados tras la revisión (sin cambios de comportamiento salvo el último punto).**
   - `RockHazard.cs`: `Touch` y el encogido usan `Level/HazardRules`, igual que `SolidHazard`; ya no falla si
     `visual` está vacío.
   - `RunController.cs`: fuera la propiedad `InArena`, que nadie usaba.
   - `CombatWave.cs`: la interfaz `IEnemyTargetReceiver` pasa a `Enemies/IEnemyTargetReceiver.cs`, y se usa
     `TryGetComponent`. `CombatWave` sigue en `SampleScene`; quitarla de la escena es cosa de A, si ya no hace falta.
   - `PlayerWeapons.cs`: implementa la nueva `IBombReceiver` (una palabra); `Pickup` ya no la conoce directamente.
   - Borrados los prefabs sin referencias `Combat/PracticeDelta|Fork|Tower` y `Asteroid`. `Tile1-4` y
     `TileCreator.cs` se quedan, porque `LabBlocks` aún los referencia.
   - Fuera el menú `ConnectSampleScene` del builder 2B: ninguna herramienta de B toca ya `SampleScene`.
6. **Build candidata.** B necesita un ejecutable de la versión integrada para la prueba en otra máquina (abajo).

## Prueba en otra máquina (B, sobre la build de A)

Se apunta el resultado de cada caso. «Editor» marca lo que ya se probó en el Editor y «Build» lo pendiente en el
ejecutable.

| Caso | Editor | Build | Resultado |
|---|---|---|---|
| Menú → Créditos → Menú | | ☐ | |
| Jugar una partida completa sin atajos (cronometrar, unos 5 min) | | ☐ | |
| Morir antes y después de cada checkpoint y reaparecer en el correcto | | ☐ | |
| Derrota al perder la última vida → Reintentar empieza desde cero | | ☐ | |
| Victoria contra el jefe → nueva partida | | ☐ | |
| Esc desde el vuelo y desde el jefe vuelve al menú sin restos | | ☐ | |
| Teclas 0, 1, 2 y 3 sin duplicados (2 → 0 → 3 → 1) | | ☐ | |
| Dos partidas seguidas sin reiniciar el ejecutable | | ☐ | |
| Respuesta de obstáculos, enemigos y premios con sonido y partículas | ✔ LabBlocks | ☐ | |
| Jefe: avisos, impactos bloqueados y en el núcleo, explosión | ✔ LabBoss | ☐ | |
| 16:9 y 16:10, textos legibles, chispas sin tapar la retícula | | ☐ | |
| Consola o log del jugador sin errores | ✔ Editor | ☐ | |

## Pendiente menor (no bloquea)

- El núcleo del jefe agrupa los impactos separados por menos de 0,05 s (el diseño decía 0). Solo afecta a los dos
  rayos simultáneos del láser doble, que dan una chispa en lugar de dos.
- El tic `EnemyHit` cambia el pitch de la fuente del enemigo, que también usa su aviso. Un impacto durante el aviso
  del Charger desafina un poco el aviso.

## Cómo regenerar

1. Cerrar las escenas con cambios sin guardar y ejecutar *Tools ▸ Brecha ▸ Build Phase-2B* y después
   *Build Phase-3B*.
2. La suite completa regenera `LabB.unity`, `LabBlocks.unity` y `LabBoss.unity`. Esos cambios se descartan con
   `git checkout`.
