# Fase 2 · Parte B · Entrega

Rama `codex/f2-enemigos`. Diseño: [2026-12-12-f2b-enemigos-design.md](2026-12-12-f2b-enemigos-design.md).

## Qué hay

| Pieza | Archivo | Resumen |
|---|---|---|
| Comportamiento | `Assets/Scripts/Enemies/EnemyBehaviour.cs` | Modos Scout, Charger, Sentry. Recibe al jugador por `IEnemyTargetReceiver`. Sin jugador vivo no ataca. |
| Aviso | `Assets/Scripts/Enemies/EnemyTelegraph.cs` | El ojo pulsa cada vez más rápido y suena un tono antes de cada ataque. `Warn(s)`, `Stop()`, `Warning`. |
| Reacción al impacto | `Assets/Scripts/Enemies/EnemyHitReaction.cs` | Destello blanco y sacudida al recibir láser o bomba (escucha `EnemyHealth.Hit`). |
| Disparo enemigo | `Assets/Scripts/Enemies/EnemyShot.cs` | `Launch(dir, velocidad, daño)`. Barrido por paso contra Player y Hazard, caduca a los 3 s, se encoge al terminar. Daña vía `PlayerHealth.TakeDamage`, así que el giro lo evita. |
| Prefabs | `Assets/Prefabs/Enemies/` | Scout (salud 20), Charger (40), Sentry (50) y EnemyShot. Explosión y sonido de muerte reutilizan `TargetBreak` de A. |
| Sonidos propios | `Assets/Audio/Enemies/` | Aviso, disparo e impacto del disparo, sintetizados por `ToneSynth`. |
| Herramienta | `Assets/Editor/Phase2BBuilder.cs` | *Tools ▸ Brecha ▸ Build Phase-2B Prefabs*. Regenera materiales, prefabs y LabB. Reconstruir con los mismos valores no cambia los archivos y conserva los ids que referencian las escenas. |
| Escena de prueba | `Assets/Scenes/LabB.unity` | Copia de SampleScene con el `CombatWave` apuntando a Scout (−2,5, 1,2), Charger (0, 0) y Sentry (2,5, −1,5). Fuera de la lista de compilación. |
| Tests | `Assets/Editor/Tests/` | 20 tests EditMode (Window ▸ General ▸ Test Runner ▸ EditMode). |

Los ajustes finos (tiempos de aviso, velocidades, salud) están en el Inspector de cada prefab. Si se retocan a mano, **no volver a ejecutar el builder** o se pisarán; el diálogo lo recuerda.

## Prueba jugable en LabB (pendiente, la hace una persona)

Abrir `Assets/Scenes/LabB.unity` y pulsar Play. La oleada se repite cada 40 u.

- [ ] Distinguir sin leer nombres: la cuña que cruza (Scout), la cápsula con pinzas que persigue y embiste (Charger), la torreta sobre roca que dispara ráfagas (Sentry).
- [ ] Cada ataque se anuncia: el ojo naranja pulsa y suena el tono antes de disparar o embestir.
- [ ] Esquivar los tres moviéndose tras el aviso. El Charger fija la posición al terminar el aviso.
- [ ] Shift (giro) justo antes del impacto: ni el disparo ni la embestida restan escudo.
- [ ] Una roca entre la Sentry y la nave bloquea el disparo (chispa y sonido en la roca).
- [ ] La Sentry de la primera fila avisa y dispara su ráfaga desde lejos; nunca dispara a quemarropa ni desde detrás de la nave.
- [ ] El láser hace destellar y sacudirse al enemigo; al morir hay explosión y sonido. Una bomba destruye dos a la vez.
- [ ] Consola sin errores ni referencias perdidas, también tras morir y reintentar con R.

## Peticiones a A (integración)

1. Hecho por B con el acuerdo de A: `SampleScene` ya apunta `CombatWave.formation` a `Scout` (−2,5, 1,2), `Charger` (0, 0) y `Sentry` (2,5, −1,5) en lugar de los `Practice*`. Se hizo con *Tools > Brecha > Connect Enemies In SampleScene*; el cambio solo toca esas tres entradas. Los `Practice*` siguen en `Assets/Prefabs/Combat/`.
2. Matriz de colisiones: revisada, todas las capas colisionan entre sí, así que los triggers Enemy×Player funcionan. No hace falta cambiar nada.
3. F3: cuando exista la raíz de instancias temporales del `RunController`, asignarla como `shotParent` de los enemigos al aparecer para poder limpiar los disparos en vuelo.

## Puntos de enganche para fases futuras

| Fase | Enganche |
|---|---|
| F3 premios | Toda muerte pasa por `EnemyHealth.Died`; un componente de drop puede escucharlo. |
| F3 `RunController` | `shotParent` opcional; los enemigos toleran que se les destruya desde fuera. Un enemigo colocado a mano en un tile queda inactivo hasta recibir `SetTarget`. |
| F3 tiles | La Sentry se queda donde se coloca; pensada para ir sobre rocas de los bloques. |
| F4 jefe | `EnemyShot.Launch` y `EnemyTelegraph.Warn` funcionan sin `EnemyBehaviour`. |
| F4 menú/pausa | Con `timeScale = 0` todo se detiene; con el jugador destruido no hay ataques. |
| F5 pulido | `EnemyHitReaction` es la base del futuro `ImpactFeedback`. |
