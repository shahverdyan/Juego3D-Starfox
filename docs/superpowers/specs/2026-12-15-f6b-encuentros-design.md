# Fase 6 · Parte B · Enemigos orbitales y primeros encuentros

Fecha: 2026-12-15 · Base: `main` @ `43441dd` · Rama: `codex/f6-encuentros`

## Intención

La fase 6A ya puso en `SampleScene` la nave Swift, el cielo y el decorado orbital. Los enemigos y el jefe siguen
hechos con cubos, esferas y cilindros de Unity, así que desentonan con el entorno. En esta fase pasan a tener
mallas del mismo estilo que los modelos de A, y se entregan los dos primeros encuentros para probar la conexión
entre las dos partes.

El usuario decidió usar los modelos de A (Manta y los minerales `Ore0` y `Ore1`) e incluir ya el jefe. El ROADMAP
dejaba la malla de Warden para 7B, por lo que hay que avisar a A del cambio de orden.

## Objetivos, no objetivos y antiobjetivos

- **Objetivos.** Scout con la malla Manta. Mallas nuevas para Sentry, Charger y Warden. `B03.prefab` y
  `B07.prefab` listos para que A los enlace. Todo reproducible desde un script de Blender y los builders de Unity.
- **No objetivos.** Los bloques B04–B06 y B08–B16, los premios, los pilares, el arco de checkpoint y el
  reequilibrio. Corresponden a 7B y 8B. Tampoco se guarda `SampleScene`, que es de A.
- **Antiobjetivos.** Cambiar vida, daño, tiempos, patrones o volúmenes de colisión de los enemigos. Perder la
  lectura de los avisos de ataque. Dejar retoques a mano que se borren al pasar los tests.

## Enfoques considerados

1. **Actualizar los prefabs existentes (elegido por el usuario).** Los builders de las fases 2B y 4B montan las
   mallas nuevas en lugar de las primitivas. Se conservan los GUID, así que todos los bloques y la arena cambian a
   la vez sin reenlazar enemigos. Hay que adaptar los tests que miran las formas antiguas.
2. **Variantes orbitales aparte.** No toca lo anterior, pero solo `B03` y `B07` mostrarían los enemigos nuevos, y A
   tendría que reenlazar el jefe.

## Modelos

`ArtSource/Encounters/encounters.py` genera los FBX en `Assets/OrbitalEncounters/Models/` con Blender 5.3.1 en
línea de comandos. Sigue las convenciones de [dock.py](../../../ArtSource/Orbital/dock.py): coordenadas de vuelo,
caras planas, color de vértice, emisión en la componente Y de UV y la misma paleta. `dock.py` ejecuta toda su
exportación al cargarse, así que se copian sus funciones de modelado en lugar de importarlo. Los FBX de A no se
vuelven a exportar.

Los enemigos comparten el lenguaje de Manta: casco oscuro, placas azul grisáceo y rojo escarlata, y luces cálidas.
El cian queda para el jugador y la ruta. Cada silueta debe distinguirse sin depender del color.

| Enemigo | Piezas | Lectura en vuelo |
|---|---|---|
| Scout | `Manta.fbx` de A | Ala delta ancha y baja |
| Sentry | `SentryBase`, `SentryHead` | Torreta alta anclada a un pedestal, con dos cañones paralelos |
| Charger | `ChargerHull`, `ChargerPincer` (reflejada) | Cuerpo compacto y blindado con dos pinzas hacia el jugador |
| Warden | `WardenBeam` ×8, `WardenStripe` ×8, `WardenShell`, `WardenRim`, `WardenPlate` ×2, `WardenCore` | Corona giratoria de ocho brazos, dos placas que cubren el núcleo |

Las piezas que el código mueve o ilumina siguen separadas:

- **Ojos de los tres enemigos y puntas de la corona.** Siguen siendo esferas con su material actual, porque
  `EnemyTelegraph` pinta en ellas el aviso.
- **Núcleo del jefe.** Malla facetada del mismo radio, 1,1 u, con el material `BossCore`.
- **Franjas y aro del jefe.** Mallas nuevas con los materiales actuales `StripeYellow` y `EnemyIvory`. En la
  furia, `BossController` cambia su color base, y el sombreador de A no tiene esa propiedad.
- **El resto** usa `Assets/OrbitalWorld/Alloy.mat`, sin modificarlo. Su `_EmissionColor` admite el destello de
  impacto. No se usa `Enamel`, que lleva fija la galería de la prueba en Z 218–266.

## Montaje en Unity

- `BuilderKit` gana una función para colocar una malla FBX por nombre, sin collider y con el giro local de 180° en Y.
- `Phase2BBuilder` y `Phase4BBuilder` sustituyen las primitivas. Se mantienen los nombres que usa el código
  (`Visual`, `Head`, `Eye`, `Crown`, `TipN`, `PlateL`, `PlateR`, `Core`), los puntos de disparo, la capa y los
  volúmenes de colisión.
- Las mallas se ajustan a los volúmenes actuales. La base de Sentry debe caber entera en su caja, y las placas
  cerradas deben tapar el núcleo sin rendijas.
- Los prefabs `Launch`, `Collector` y `MantaScout` de A no se tocan.

## Encuentros

`Assets/OrbitalEncounters/Editor/EncounterBuilder.cs` añade el menú *Tools → Brecha → Build Phase-6B Encounters*.
Genera los obstáculos comunes y los bloques. Cada bloque lleva `LevelBlock` en la raíz, sin decorado ni balizas.

| Prefab | Contenido |
|---|---|
| `Blocks/B03` | Cuatro filas de mineral en Z 25, 45, 65 y 85, alternando el lado bloqueado. Oleada de dos Scouts en Z 122, a alturas distintas |
| `Blocks/B07` | Sin peligros hasta Z 35. Tres Scouts en triángulo en Z 64, el primero con `LaserUpgrade`. Compuerta en Z 135, tras la galería de `Avenue` (Z 60–110) |

`B07` empieza en el checkpoint 1. Su oleada se activa en Z local 35, es decir, 3,5 s después de cruzar el arco o de
reaparecer. Las posiciones son un punto de partida y se ajustan tras la prueba jugable.

**Laboratorio.** El mismo builder crea `Assets/Scenes/LabOrbital.unity`, copia de `SampleScene` fuera de la lista de
compilación, y enlaza los bloques con `OrbitalEncounterLinks.Bind`, la función de A. Así se prueba la partida real,
con decorado, arcos, teclas 0–3 y jefe, sin guardar la escena principal.

## Verificación

- **Tests de Edit Mode.** Prefabs sin referencias ni mallas perdidas. Volúmenes, vida y tiempos iguales a los de
  antes. Base de Sentry dentro de su caja. Placas del jefe cubriendo el núcleo. Bloques con raíz `LevelBlock`,
  oleadas con Z entre 0 y 150, paso libre en cada fila de mineral y margen de entrada en `B07`. Reconstruir no cambia
  ningún archivo ni toca `SampleScene`.
- **Renders.** Imágenes de los modelos desde Blender para que el usuario las revise antes de montarlos.
- **Prueba jugable del usuario en `LabOrbital`.** Segundos 25–40, tecla 1, Esc y combate completo con el jefe desde
  la tecla 3. Comprobar que los avisos, los destellos de impacto y la furia se ven sobre los fondos azul y ámbar.

## Entrega a A

Un documento de handoff con el comando de enlace de A, el cambio de orden de Warden y lo que falte. Se actualizan
la sección 10 de `docs/asset-guide.md` y sus referencias a líneas de los builders que hayan cambiado.

## Queda a criterio de quien implementa

La forma exacta y el número de caras de cada modelo, los nombres de las funciones auxiliares y las posiciones finas
de los encuentros, siempre dentro de los volúmenes y márgenes anteriores.

## Ampliación (2026-12-15)

A petición del usuario, las compuertas, los postes, el arco de checkpoint, las balizas y los premios reciben también
mallas orbitales, montadas por `Phase3BBuilder` sobre los prefabs existentes. `OreHazard0/1` viven ahora en
`Assets/Prefabs/Level` y los bloques usan `GateHigh` directamente, sin una copia orbital aparte. Cada Sentry se apoya en
una plataforma del bloque, que `Phase3BBuilder.Wave` añade de forma automática.
