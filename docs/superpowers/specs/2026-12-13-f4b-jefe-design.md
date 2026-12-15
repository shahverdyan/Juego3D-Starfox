# Fase 4 · Parte B · El jefe Warden — Diseño

Fecha: 2026-12-13 · Rama: `codex/f4-jefe` · Base: `main` @ `5ec6179` (F3 A + B integradas)
Contrato con A: [2026-12-13-f4-contrato-a-b.md](2026-12-13-f4-contrato-a-b.md)

## Intención

Completar la parte B de la fase 4 del [ROADMAP](../../../ROADMAP.md): el jefe que cierra la partida.
Vencerlo es la condición de victoria que pide el [enunciado](../../Exercici3D-2026_27-Q1.pdf). Sin
victoria no hay partida completa, y sin partida completa la nota peligra.

El jefe (`Warden`) espera en la arena de Z = 2400, donde el `RunController` de A ya detiene el avance de la
nave. El jugador esquiva en X/Y dentro de su caja de vuelo (±4 × ±2,5) y dispara al núcleo cuando las placas
lo dejan al descubierto. A construye en paralelo el menú, los paneles, el HUD y el cierre de la partida.

**Inspiración.** El Aullador (*Shrieker*) de Destiny: un cuerpo flotante con una coraza que se abre y un núcleo que
solo entonces se puede dañar. La corona, el abanico con hueco y la furia son nuestros.

## Objetivos

1. **`BossController`** con los estados del ROADMAP: entrada, aviso, ataque, núcleo expuesto y destrucción.
2. **Dos ataques** que alternan y reutilizan `EnemyShot`:
   - **abanico con hueco**: un muro de tres filas fijas (y = −1,8, 0 y +1,8) que cubre toda la altura de
     vuelo, con un hueco que atraviesa las tres filas y cambia de sitio en cada descarga. *Cambio tras la
     revisión: con una sola fila a la altura del jugador bastaba moverse en vertical y el hueco sobraba;*
   - **ráfaga dirigida**: disparos seguidos hacia la posición actual del jugador.
3. **Placas animadas** que se abren para exponer el núcleo y se cierran. Un impacto contra una placa cerrada
   se señaliza (chispa azulada, golpe metálico, sacudida) y no hace daño.
4. **Unos 60 s de combate** con el láser básico, ganable sin bombas ni mejoras.
5. **Una sola victoria**: el evento `Defeated` se lanza una vez, después de la explosión.
6. **Herramienta y prueba**: *Tools ▸ Brecha ▸ Build Phase-4B* genera materiales, sonidos, el prefab
   `Warden` y la escena `Assets/Scenes/LabBoss.unity` (fuera de la compilación). Tests EditMode.
7. **Contrato con A** en Markdown, legible por Codex, con firmas exactas y un prompt para pegar.
8. **Reparar la regresión de F3**: el commit `dd27ef3` quitó `_EMISSION` de los cuatro materiales de
   `Assets/Materials/Enemies/`. Causa encontrada en la prueba: `BuilderKit.Material` usaba
   `globalIlluminationFlags = None`, y la validación de URP deriva `_EMISSION` de ese indicador al importar en
   el editor. Se cambia a `RealtimeEmissive` y se regeneran los materiales de F2, F3 y F4.

## No objetivos

| Fuera de alcance | Quién / cuándo |
|---|---|
| Menú, Jugar, Créditos, paneles de victoria y derrota, `GameUI`, Esc, música en bucle, build | A, F4 |
| Instanciar el jefe en la arena, barra de salud del jefe en el HUD, escuchar `Defeated` | A, F4 (contrato) |
| Texto de los créditos | A monta el panel; B revisa el contenido (ROADMAP) |
| Patrones extra del jefe, segundo jefe, música propia del jefe | F5 si sobra tiempo |
| `ImpactFeedback` compartido | F5 |

## Anti-objetivos

- Tocar archivos de A: `SampleScene.unity`, `ProjectSettings/*`, `InputSystem_Actions`, `RunController`,
  `EnemyHealth`, `PlayerHealth`, `PlayerWeapons`, `Bomb`, `MoveShip` y demás scripts de la nave. B sí puede
  **llamar** a sus métodos públicos (`PlayerHealth.Protect`, `MoveShip.RestartAt`, `RailCamera.Snap`).
- Un jefe que se pueda vencer sin mirarlo (núcleo siempre expuesto) o que no se pueda esquivar.
- Ataques sin aviso. Cada ataque va precedido de la corona encendida y un tono.
- Un jefe que desaparece de golpe o que deja disparos activos que matan después de la victoria.

## Restricciones

- Código propio. Solo primitivas y los efectos y materiales ya existentes. Sonidos generados con `ToneSynth`.
- Nada de YAML a mano: el prefab y la escena de prueba se generan con el builder por la API del Editor.
- El láser y las bombas de A solo dañan a través de `EnemyHealth` (`GetComponentInParent<EnemyHealth>()`).
- Capas existentes: Player 6, Hazard 7, Enemy 8, EnemyShot 9, Pickup 10.
- Láser del jugador: 8 disparos/s, 10 de daño, alcance 65. Bomba: 60 de daño, radio 4,5.

## Enfoques considerados

| Enfoque | Ventajas | Inconvenientes |
|---|---|---|
| **A. Núcleo y placas con su propio `EnemyHealth`** (elegido) | El láser se detiene en la placa y la placa reacciona sin tocar código de A. La lógica del jefe vive en un único script. | Cada placa lleva un `EnemyHealth` con salud muy alta que nunca llega a cero. |
| B. Pedir a A una interfaz `IShotReceiver` en el láser | Más limpio: la placa no es un enemigo. | Obliga a A a cambiar `PlayerWeapons` y `Bomb` y crea dependencia entre ramas. |
| C. Placas como obstáculo (capa Hazard) sin `EnemyHealth` | Sin salud artificial. | El impacto bloqueado solo daría la chispa genérica, sin sonido ni sacudida de la placa. |

El usuario aprobó el enfoque A.

## Diseño

### Estructura del prefab (todo mira hacia −Z, hacia la nave)

```
Warden                (BossController, AudioSource, Rigidbody cinemático, capa Enemy)
├─ Visual             (solo mallas, para cambiar el aspecto sin tocar la lógica)
│  ├─ Crown           (8 vigas grafito con franjas amarillas en anillo, Ø ≈ 7 u, gira despacio)
│  │  └─ Tip0..7      (luces de la corona: los "ojos" de EnemyTelegraph)
│  └─ Shell           (aro trasero grafito/marfil)
├─ Core               (esfera naranja Ø 2,2 · EnemyHealth 1100 · EnemyHitReaction · SphereCollider trigger)
├─ PlateL / PlateR    (placas grafito/marfil delante del núcleo · EnemyHealth 100000 · ArmorPlate · BoxCollider)
(Los disparos salen de las 8 luces Tip0..7 de la corona, con un destello naranja `MuzzleFlash` por luz y
descarga. En la primera versión salían de 4 puntos invisibles detrás de las placas y parecían surgir de la
nada; lo detectó el usuario en la tercera prueba.)
```

- El collider del núcleo está **desactivado** mientras las placas están cerradas. Así ni el láser ni la
  bomba le hacen daño, aunque la bomba lo alcance a través de las placas.
- Las placas se abren deslizándose hacia los lados (±1,6 u en X, 0,35 s) y dejan el núcleo a la vista.
- `EnemyTelegraph` (de F2) usa las 8 luces de la corona como ojos: pulsa y suena antes de cada ataque.
- `EnemyHitReaction` (de F2) hace destellar el núcleo y lo sacude al recibir daño.
- `ArmorPlate` (nuevo) escucha `EnemyHealth.Hit` de su placa: chispa azulada, golpe metálico y sacudida
  breve.
- `ImpactFeedback` (nuevo, en el núcleo) responde a cada impacto que hace daño con una chispa caliente
  (`CoreSpark`) y un zumbido agudo (`CoreHit`), distinto del golpe de las placas. Lo pidió el usuario tras la
  prueba. Núcleo y placas tienen su propio `AudioSource`, para que el tono variable de cada impacto no
  deforme los demás sonidos del jefe. Con 100000 de salud, una placa aguanta más de 10000 disparos, muy por encima de un combate.

### Ciclo de combate

```
Entrada (4 s) → [Aviso → Ataque → Abrir → Expuesto → Cerrar → Pausa] ×N → Destrucción → Defeated
```

| Estado | Duración | Qué ve y oye el jugador |
|---|---|---|
| Entrada | 4 s | El Warden llega desde Z local +140 hasta +26 con frenado suave (36 en la primera versión; el usuario lo pidió más cerca tras la prueba). La corona acelera su giro. Tono grave. Invulnerable. |
| Aviso | 1,1 s | Las luces de la corona pulsan cada vez más rápido. Tono de aviso. |
| Ataque · abanico | 3 descargas, 0,45 s entre ellas | 3 filas fijas (y = −1,8, 0, +1,8) de 11 posiciones en X de −5 a +5, con 3 posiciones contiguas libres en las tres filas (24 disparos por descarga). El hueco cambia de sitio entre descargas. |
| Ataque · ráfaga | 5 disparos, 0,16 s entre ellos | Cada disparo apunta a donde está la nave en ese momento. Se esquiva moviéndose o con el giro. |
| Abrir | 0,35 s | Las placas se separan. Sonido de apertura. El núcleo brilla más. |
| Expuesto | 4 s | Núcleo vulnerable. |
| Cerrar | 0,35 s | Las placas vuelven. El collider del núcleo se desactiva al empezar a cerrar. |
| Pausa | 0,8 s | Respiro antes del siguiente aviso. |

- Los ataques alternan: abanico, ráfaga, abanico…
- **Furia** al bajar del 50 % de salud: aviso ×0,75, abanico de 4 descargas, ráfaga de 7 disparos. *Decisión de
  Claude: da un final de combate más intenso a coste casi nulo.* Tras la prueba, el usuario pidió verla: el
  brillo del núcleo, las luces de la corona, las franjas de la corona y el aro pasan a rojo saturado, la corona
  gira 1,8 veces más rápido y suena un rugido (`FuryRoar`).
- Disparos: abanico a 22 u/s y 15 de daño; ráfaga a 28 u/s y 10 de daño. Todos los disparos cuelgan de
  `tempRoot`.

**Duración estimada.** Un ciclo dura unos 7,5 s. Con el láser básico y un 55 % de acierto, el jugador hace unos
44 de daño por segundo, unos 176 por ventana. 1100 de salud son unas 6 ventanas, unos 50 s, más 4 s de
entrada: cerca de 60 s. Con puntería perfecta, unos 30 s. Con láser doble, menos. Valores ajustables en el
Inspector.

### Ajuste tras la tercera prueba (más difícil)

El usuario pidió un jefe más difícil: que dispare mientras el núcleo está expuesto y que las ventanas sean
más cortas y más frecuentes. Valores vigentes (sustituyen a los de la tabla anterior):

| Parámetro | Antes | Ahora |
|---|---|---|
| Aviso | 1,1 s | 0,9 s |
| Abanico (normal / furia) | 3 / 4 descargas | 2 / 3 descargas |
| Abrir y cerrar placas | 0,35 s | 0,3 s |
| Núcleo expuesto | 4 s | 2,5 s |
| Pausa | 0,8 s | 0,4 s |
| Fuego de presión durante la exposición | — | disparos sueltos dirigidos a la nave, el primero a los 0,3 s, cada 0,5 s (0,35 s en furia), 24 u/s, 10 de daño |
| Ciclo completo | ~7,8 s | ~5,2 s |

La salud del núcleo sigue en 1100. Estimación: ~50–60 s de combate (la segunda prueba duró 37 s).

### Destrucción y victoria

1. Cuando el núcleo muere (`EnemyHealth.Died`), el jefe deja de atacar, detiene el aviso y llama a
   `PlayerHealth.Protect(4f)` para que ningún disparo en vuelo dañe a la nave después de la victoria.
2. Cadena de 4 explosiones pequeñas en la corona y las placas durante 2 s, con sonido. Las placas salen
   despedidas y giran.
3. Explosión final grande y destello. `Visual` se oculta.
4. 1,5 s después se lanza `Defeated` **una sola vez**, para que la explosión se vea y se oiga aunque A limpie
   la escena al mostrar la victoria. Después el objeto se destruye.

### Si el jugador muere durante el combate

El jefe no inicia ataques nuevos mientras la nave esté destruida. A reconstruye la partida desde el checkpoint
2 y destruye el jefe junto con el resto de `tempRoot`. Al volver a la arena, A crea un jefe nuevo con la salud
completa.

### API pública (detalle en el contrato)

```csharp
public class BossController : MonoBehaviour
{
    public enum State { Waiting, Entering, Warning, Attacking, Opening, Exposed, Closing, Resting, Dying, Defeated }
    public State Current { get; }
    public float HealthFraction { get; }      // 1 → 0, salud del núcleo
    public bool Vulnerable { get; }           // núcleo expuesto
    public event System.Action Defeated;      // una vez, tras la explosión
    public void Setup(PlayerHealth player, Transform tempRoot);
}
```

### Lógica separada y testeable

- `BossPattern` (clase estática, sin `MonoBehaviour`) calcula las direcciones del abanico con su hueco y el
  orden de los huecos, y la duración de cada estado según la furia. Se prueba en EditMode sin escena.
- `BossController` avanza el ciclo con un temporizador en `Update` (no corrutinas, para que la destrucción y
  la muerte del jugador lo corten sin restos). `Update` solo llama a `Tick(Time.deltaTime)`. `Tick` es público
  (los tests viven en otro ensamblado) y permite a los tests EditMode avanzar el ciclo a mano.

### Sonidos nuevos (ToneSynth)

`BossEnter` (barrido grave ascendente), `BossWarn` (pips graves), `PlateOpen` (barrido metálico),
`PlateBlock` (golpe metálico seco), `BossExplode` (ruido descendente largo). En `Assets/Audio/Boss/`.

### Escena de prueba `LabBoss.unity`

Copia de `SampleScene` con `RunController`, `TileCreator` y `CombatWave` desactivados. Un `LabBossRunner`
detiene la nave en Z = 0 con `MoveShip.RestartAt(0, 0)`, crea el `Warden` en (0, 0, 0), llama a `Setup` y
registra en consola los cambios de estado y `Defeated`. Al morir, R recarga la escena (comportamiento de
`FlightFeedback` sin `RunController`).

### Tests EditMode

- `BossPattern`: el abanico tiene 11 − 3 direcciones, el hueco nunca sale de la fila, el hueco cambia entre
  descargas, la furia acorta el aviso.
- `BossController`: no ataca sin `Setup`; `Defeated` se lanza una vez; el núcleo empieza invulnerable.
- Builder: el prefab tiene núcleo con `EnemyHealth` 1100 y collider desactivado, dos placas con `ArmorPlate`,
  8 luces conectadas a `EnemyTelegraph`, capas correctas, y los materiales de enemigo conservan `_EMISSION`.

## Lo que queda a criterio de quien implemente

- Formas exactas de las placas y la corona, siempre que la silueta se lea sin color.
- Pequeños ajustes de tiempos y velocidades tras jugar en `LabBoss`, manteniendo unos 60 s.
- Orden de los huecos del abanico, siempre que cambie entre descargas y deje una ruta siempre alcanzable desde
  la posición anterior.
