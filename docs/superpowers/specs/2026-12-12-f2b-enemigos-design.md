# Fase 2 · Parte B · Comportamiento enemigo — Diseño

Fecha: 2026-12-12 · Rama: `codex/f2-enemigos` · Base: `4042bd4` (F1 + F2-A integradas)

## Intención

Completar la parte B de la fase 2 del [ROADMAP](../../../ROADMAP.md): tres enemigos con comportamientos
distintos y legibles (cruce, seguimiento con embestida, ráfaga fija) y el proyectil enemigo, encajando con
lo que A ya entregó (`EnemyHealth`, `CombatWave`, `IEnemyTargetReceiver`, `PlayerHealth`, capas).
El [enunciado](../../Exercici3D-2026_27-Q1.pdf) exige tres enemigos de comportamiento diferente, respuesta
sonora y visual a toda interacción (sin desapariciones simples), código propio y penaliza cada bug.

## Objetivos

- `EnemyBehaviour` con tres modos configurables: **Scout**, **Charger**, **Sentry**.
- Patrón común aviso → ataque → recuperación. Aviso = ojo emisivo que pulsa + tono.
- Reacción al impacto (destello y sacudida breve) escuchando `EnemyHealth.Hit`.
- `EnemyShot`: barrido por paso (SphereCast en FixedUpdate), caducidad, daño solo al jugador vía
  `PlayerHealth.TakeDamage` (el barrel roll lo evita por `Protected`), bloqueado por rocas (capa Hazard),
  chispa + sonido al impactar o caducar (se desvanece, no desaparece).
- Prefabs `Scout`, `Charger`, `Sentry`, `EnemyShot` construidos con primitivas por una herramienta de Editor.
- Sonidos propios generados por script: aviso y disparo enemigo.
- Escena `Assets/Scenes/LabB.unity` (fuera de la compilación) con secuencia corta y repetible.

## No objetivos (fases futuras, solo se dejan puntos de enganche)

| Futuro | Enganche que se deja | No se hace ahora |
|---|---|---|
| F3 premios | La muerte pasa siempre por `EnemyHealth.Died` | Campos de drop, `Pickup` |
| F3 `RunController` | Disparos bajo una raíz temporal opcional (`shotParent`); enemigos toleran ser destruidos externamente | Gestor global, limpieza |
| F3 tiles | Sentry anclada donde se coloque | Diseño de bloques |
| F4 jefe | `EnemyShot.Launch(dirección, velocidad, daño)` independiente; aviso reutilizable | `BossController` |
| F4 menú/pausa | Enemigos inactivos si el jugador está destruido; respetan `timeScale = 0` | Estados de partida |
| F5 pulido | Feedback agrupado en un bloque separable | Extraer `ImpactFeedback` |

## Anti-objetivos

- Tocar archivos de A: `SampleScene.unity`, `ProjectSettings/*`, `InputSystem_Actions`, `CombatWave`,
  `EnemyHealth`, scripts del jugador. Si hace falta un cambio, se anota como petición a A.
- Editar YAML de escenas o prefabs a mano.
- Código copiado de Internet.
- Ataques imposibles de esquivar o daño invisible.

## Enfoques considerados

1. **Herramienta de Editor que genera prefabs y LabB con PrefabUtility (elegido).** Reproducible, sin YAML
   manual, verificable en batchmode. El usuario ajusta después en Prefab Mode; la herramienta pide
   confirmación antes de sobrescribir.
2. Scripts + guía de montaje manual. Más lento y propenso a errores de referencia.

## Diseño

### EnemyBehaviour (`IEnemyTargetReceiver`, requiere `EnemyHealth`)
- **Scout** — cuña estrecha con dos aletas. Entra por un lateral, avanza en +Z a la velocidad del
  jugador manteniendo distancia delante, cruza X, dispara una vez a mitad de cruce (aviso previo), sale.
- **Charger** — cápsula con dos pinzas y ojo pulsante. Mantiene distancia delante y sigue X/Y del jugador
  con retraso (SmoothDamp). Avisa, fija el punto, embiste en línea recta hacia −Z relativa. Contacto por
  trigger → `TakeDamage(25)` una vez. Tras pasar al jugador, `CombatWave` lo retira.
- **Sentry** — pedestal, cabeza giratoria y dos bloques paralelos (cañones). Fija en el mundo, la cabeza
  sigue al jugador con giro limitado, avisa, ráfaga de 3 disparos, enfriamiento.
- Todos: Rigidbody cinemático, capa Enemy, colisor simple. Sin objetivo o jugador destruido → no atacan.
- Valores (aviso ~0,7 s, velocidades, pausas) expuestos con `[SerializeField]` privado.

### EnemyShot (capa EnemyShot)
- Orbe naranja emisivo. `Launch(dir, speed, damage)`. SphereCast por paso contra Player + Hazard.
- Daña solo `PlayerHealth`. Impacto o caducidad → chispa + sonido, desvanecido breve, Destroy.

### Herramienta de Editor (`Assets/Editor/`)
- Menú *Tools ▸ Brecha ▸ Build Phase-2B Prefabs*. Construye prefabs en `Assets/Prefabs/Enemies/`,
  materiales propios (grafito, marfil, naranja amenaza) y `LabB.unity`.
- Método estático invocable con `-executeMethod` para verificación en batchmode.

### LabB
- La herramienta copia `SampleScene.unity` a `LabB.unity` (`AssetDatabase.CopyAsset`; el original no se
  toca) y, solo en la copia, apunta la `formation` del `CombatWave` a Scout, Charger y Sentry a distinta
  altura vía `SerializedObject`. Así se prueba con la nave, cámara, HUD y armas reales de A.
- LabB no entra en la lista de compilación. Si A cambia SampleScene, se regenera desde el menú.

## Decisiones del constructor (mi criterio)

- LabB como copia de SampleScene: la nave no es prefab y depende de cámara, HUD y armas cableados en
  escena; reconstruirla duplicaría el trabajo de A.
- Sonidos: síntesis simple (seno/barrido con envolvente) a WAV 44,1 kHz mono.
- Verificación: compilación y generación en batchmode; prueba jugable final la hace el usuario.
