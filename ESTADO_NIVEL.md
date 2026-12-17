# Brecha de Cobalto · Estado del nivel

[Roadmap y objetivos de 8B](ROADMAP.md#fase-8--recorrido-completo-y-densidad) · [Entrega de 6B y 7B](docs/superpowers/specs/2026-12-15-f6b-encuentros-handoff.md) · [Escena jugable](Assets/Scenes/SampleScene.unity)

## Cómo leer el recorrido

**A** construye el decorado y enlaza las entregas en la escena. **B** diseña los encuentros. Un tramo puede tener decorado propio y seguir usando una oleada provisional.

- **Construido** indica que el tramo tiene un prefab de decorado activo con malla que no se repite en otra posición. **Repetido** señala un decorado compartido.
- **Plantilla** identifica el encuentro provisional. **Disponible** indica que el prefab numerado existe, pero falta conectarlo. **Enlazado** confirma que la escena lo usa sin espejo. Launch y Collector se conservan.
- Los segundos corresponden al vuelo continuo. Se cuentan las apariciones programadas, aunque una oleada se active antes del límite del tramo. Manta pertenece a la familia Scout. Warden se cuenta aparte.

## Recorrido guardado en SampleScene

<!-- ruta:inicio -->

**16 tramos de 15 s** · 71 enemigos comunes · 56 meteoros peligrosos · 10 compuertas.

**Integración** · 16 de 16 tramos con decorado propio · 14 de 14 encuentros nuevos enlazados.

### 1. Cinturón minero

| Tramo | Segundos | Escenario | Decorado A | Enemigos | Meteoros | Puertas | Encuentro B |
|---|---|---|---|---|---:|---:|---|
| 01 | 0–15 | Pista de lanzamiento | Construido | 4 Manta | 4 | 1 | Launch |
| 02 | 15–30 | Anillos y galería azul | Construido | 2 Manta | 4 | 2 | Collector |
| 03 | 30–45 | Cañón de meteoros | Construido | 2 Scout | 16 | 0 | Enlazado B03 |
| 04 | 45–60 | Muelles de extracción | Construido | 2 Sentry, 2 Scout | 6 | 0 | Enlazado B04 |
| 05 | 60–75 | Maquinaria minera | Construido | 1 Sentry, 4 Scout | 8 | 0 | Enlazado B05 |
| 06 | 75–90 | Puente de acceso a la ciudad | Construido | 1 Charger, 2 Scout | 6 | 1 | Enlazado B06 |

### 2. Ciudad orbital y refinería · checkpoint 1

| Tramo | Segundos | Escenario | Decorado A | Enemigos | Meteoros | Puertas | Encuentro B |
|---|---|---|---|---|---:|---:|---|
| 07 | 90–105 | Avenida orbital | Construido | 3 Scout | 0 | 1 | Enlazado B07 |
| 08 | 105–120 | Conductos y puentes | Construido | 1 Sentry, 3 Scout | 0 | 2 | Enlazado B08 |
| 09 | 120–135 | Plaza de carga | Construido | 2 Sentry, 4 Scout | 0 | 0 | Enlazado B09 |
| 10 | 135–150 | Túnel de luces | Construido | 2 Charger, 3 Scout | 0 | 2 | Enlazado B10 |
| 11 | 150–165 | Panorámica de los observatorios | Construido | 2 Charger, 5 Scout | 0 | 0 | Enlazado B11 |
| 12 | 165–180 | Torres de refrigeración | Construido | 2 Sentry, 3 Scout | 0 | 0 | Enlazado B12 |

### 3. Reactor · checkpoint 2

| Tramo | Segundos | Escenario | Decorado A | Enemigos | Meteoros | Puertas | Encuentro B |
|---|---|---|---|---|---:|---:|---|
| 13 | 180–195 | Colector ámbar | Construido | 1 Charger, 2 Scout | 0 | 0 | Enlazado B13 |
| 14 | 195–210 | Instalación averiada | Construido | 2 Sentry, 2 Scout | 12 | 0 | Enlazado B14 |
| 15 | 210–225 | Corredor de emergencia | Construido | 2 Charger, 1 Sentry, 5 Scout | 0 | 0 | Enlazado B15 |
| 16 | 225–240 | Entrada al reactor | Construido | 4 Scout, 1 Sentry, 1 Charger | 0 | 1 | Enlazado B16 |

**Arena desde el segundo 240** · Construida (ReactorChamber) · Warden.

### Densidad de enemigos

| Zona | Actuales | Objetivo 8B | Faltan |
|---|---:|---:|---:|
| Cinturón minero | 20 | 20 | 0 |
| Ciudad orbital y refinería | 30 | 30 | 0 |
| Reactor | 21 | 21 | 0 |
| **Total** | **71** | **71** | **0** |

<!-- ruta:fin -->

## Revisión de la entrega

- **6A, 7A, 6B y 7B** integradas en main hasta la PR #12. B03 sustituye BlockRocks y B07 sustituye BlockGate. Los dos conservan el entorno de A. La patrulla de B07 tiene el premio de láser. El láser que antes daba la plantilla del 03 ya no está en ese tramo.
- **8A** integrada en main (PR #13). Hay un escenario por tramo y una cámara independiente para el jefe.
- **8B** integrada en main (PR #14). Los 14 encuentros están enlazados en la escena de juego de 9A. El láser puede recuperarse en 07 y en 13. Detalles en la [entrega de 8B](docs/superpowers/specs/2026-12-15-f8b-recorrido-handoff.md).
- **9A** integrada en main (PR #15). Se usa `SampleScene` para jugar y compilar. El HUD, las reapariciones y el acceso al reactor se comparten con el laboratorio.
- **Ajustes tras 9A** integrados en main (PR #16). Hay 50 Scout y Manta de 50 puntos de vida, 12 Sentry de 125 y 9 Charger de 100. Warden conserva su vida. Los alados cambian de dirección cada 2 s y siguen moviéndose al ser adelantados. En pasos estrechos se desplazan 0,75 unidades dentro de su carril.
- **Láser** corregido en main (PR #17). El trazo sigue el punto de impacto del enemigo y los dos haces del láser doble alcanzan las puntas de las alas de un Scout inclinado. El 17 de diciembre pasaron las 481 pruebas de Edit Mode con este código.
- **Música** nueva en `SampleScene`, con `MusicPlayer` en la cámara. Una pista para menú y recorrido y otra para Warden. Probado en Play Mode el cambio al entrar en la arena, morir, salir con Esc y ganar, y la vuelta a empezar de la pista del nivel. Pasaron 484 pruebas de Edit Mode.

| Tramos | Avance de A | Siguiente comprobación al jugar |
|---|---|---|
| 01–02 | Salida y galería aprobadas como referencia | Conservar el acceso al primer láser y comprobar la transición a B03. |
| 03–05 | Cañón, muelles y maquinaria. Zigzag de B03 superado sin daño en prueba automática. | Revisar el margen de reacción al entrar al cañón y al encontrar el primer Sentry de 8B. |
| 06–07 | Nuevo puente de entrada, avenida y B07. Puerta del segundo 103,5 superada sin daño. | Probar la recuperación del láser al destruir la patrulla tras reaparecer. |
| 08–10 | Viaducto, plaza y túnel de luces. Los Charger de B10 aparecen a los 139,6 y 141,8 s. Solo el primero lleva bomba. | En 9B comprobar con láser básico el margen para esquivar la segunda embestida y pasar la compuerta del segundo 147,6. |
| 11–12 | Panorámica nueva con dos observatorios y tráfico, seguida de torres de refrigeración | Vigilar contraste y tiempo de reacción del Charger previsto en 11. |
| 13–14 | Plataforma y conductos hasta el túnel de entrada al reactor. Instalación averiada con bobinas rotas. | Revisar a mano el primer Charger y el contraste de la torreta. |
| 15–16 | Corredor de emergencia y aproximación con vista del reactor | Reservar espacio de maniobra y despejar la última entrada antes de Warden. |
| Arena | Cámara independiente con tres turbinas en contrarrotación | Probar el combate hasta la victoria y verificar que se leen los ataques en modo furia. |

## Meteoros tras 9A · 16 de diciembre

Los tramos 01–06 y 14 pasan de 37 a 56 meteoros en total. El cañón alterna la altura de la primera roca de cada grupo. Los muelles y el puente tienen una pareja adicional separada del grupo principal. El tamaño visible coincide con el radio de colisión y se mantienen los 6 o 7 impactos para romper una roca.

Pasaron 480 pruebas de Edit Mode. En `SampleScene` se probaron los campos desde Inicio y CP 2 con enemigos activos. Con esquivas automáticas, sin disparar ni usar Shift, hubo cero contactos con meteoros y compuertas. Los enemigos sí hicieron daño. En la prueba de control se mantuvo X en el centro y se restauró el escudo para registrar todos los contactos. Hubo 12 choques con meteoros. En 9B conviene probar a mano las transiciones entre grupos en el cañón y al entrar en los muelles.

## Pruebas de enemigos tras 9A · 16 de diciembre

Pasaron 473 pruebas de Edit Mode. En un vuelo automático en `SampleScene` con protección y sin disparar se registraron los 71 enemigos con la vida prevista antes de llegar a Warden. Los 50 alados invirtieron el movimiento lateral al menos dos veces y siguieron desplazándose después de los 3 s. Las dos embestidas de B10 se separaron 2,2 s. Queda por valorar la dificultad sin protección en 9B.

## Pruebas de 9A · 16 de diciembre

Se regeneraron los encuentros de B sin diferencias y se conectaron los doce que faltaban en la escena de juego. Al comparar ambas escenas, el contenido coincide. Pasaron las 469 pruebas de Edit Mode, incluidos los límites de los checkpoints, la posición física y visual al reaparecer y el retroceso de la barra. Las pruebas de vuelo siguientes se hicieron en `SampleScene`.

| Muerte simulada | Reaparición con vidas | Posición de la barra | Decorado cargado al reaparecer |
|---|---|---:|---|
| Cinturón, Z 610 | Inicio · Z 0 | 0 % | LaunchDeck |
| Refinería, Z 1312 | CP 1 · Z 900 | 37,5 % | Avenue |
| Reactor, Z 2301 | CP 2 · Z 1800 | 75 % | AmberIntake |
| Arena, Z 2400 | CP 2 · Z 1800 | 75 % | AmberIntake |

El vuelo automático cruzó los dos arcos sin atajos. Se verificaron la posición de la cámara y el bloque activo al restaurarse el escudo, el retroceso del indicador, la entrada a la arena desde 16 y desde 3, la victoria con láser básico, la derrota al agotar vidas, el reinicio con R, los saltos 0–3 y Esc. La nave usó protección durante el vuelo entre las muertes provocadas. La dificultad queda pendiente de una partida manual.

**Regresión de reaparición en Inicio, CP 1 y CP 2.** Tras una colisión lejos del último checkpoint, la interpolación podía devolver la nave y la cámara hacia el lugar de la muerte durante varios fotogramas. El juego descargaba el primer bloque recién creado y dejaba hasta 150 unidades de vuelo vacío. La primera prueba, que comprobaba el bloque al restaurar el escudo, no detectaba su desaparición posterior.

El fundido mantiene la nave en el checkpoint sin interpolación hasta devolver el control. La carga, la descarga y la retirada de colisiones se guían por la posición física de la nave durante el vuelo. La plataforma de CP 2 se conserva hasta la entrada del túnel.

Se repitieron 12 muertes por colisión en `SampleScene` con frecuencias simuladas de 30 a 360 FPS durante la transición. Antes del cambio desaparecía el bloque en 5 de 12 pruebas, incluidas las tres a 360 FPS. Después se mantuvo el bloque correcto en las 12 durante los primeros 12 segundos, sin cargas prematuras. Las capturas y los registros están en `Builds/F9A/Reaparicion/`.

| Captura en el Editor | Avenida · 66 fotogramas | Warden · 159 fotogramas |
|---|---:|---:|
| 1280 × 720 | 6,66 ms | 6,30 ms |
| 1280 × 800 | 4,70 ms | 5,46 ms |

Tiempos medios del hilo principal medidos con ProfilerRecorder en modo batch con renderizado a textura. Son muestras de sesiones distintas. El rendimiento del ejecutable debe medirse por separado.

Unity 6000.5.0f1 generó una build limpia de Windows x64 con cero errores y cero avisos. El ZIP local con la corrección de reapariciones está en `Builds/Brecha-de-Cobalto-9A-Respawn-Win64.zip` y las capturas e informes en `Builds/F9A/Reaparicion/`. Git ignora ambos destinos.

**Pendiente para el equipo** · Partida manual sin ayudas en la build de Windows, revisión del rendimiento en el segundo PC y ajustes de audio, efectos y dificultad de 9B. La build anterior no incluye los cambios de los PR #16 y #17, así que hay que generar otra.

## Pruebas de 8A · 15 de diciembre

- Unity 6000.5.0f1 en una copia aislada de la escena de juego. Pasaron las 291 pruebas de Edit Mode.
- Vuelo automático a 1280 × 720 y 1280 × 800. Se comprobaron la carga de los 16 decorados, la continuidad de la cámara del reactor al entrar en combate, los saltos 1–3, las dos reapariciones y la limpieza al salir con Esc.
- En 16:10 se desactivó la protección de prueba para las cuatro filas de B03 y la puerta de B07. Ambas se cruzaron con el escudo a 100 y sin Shift. La puerta requiere corregir la altura antes de cruzarla. Los paneles se retiran hacia los bordes después del paso.
- El resto del recorrido automático usó protección. Quedan la partida manual sin ayudas, la victoria contra Warden, el equilibrio tras 8B y la medición del rendimiento.

## Mantenimiento

Al guardar SampleScene, importar prefabs o recompilar scripts en el Editor, Unity recalcula el bloque entre marcas. También se puede usar **Tools → Brecha → Actualizar estado del nivel**. En batch se ejecuta `-executeMethod OrbitalRouteStatus.Refresh`.

La tabla de revisión recoge decisiones y pruebas manuales. Actualizarla cuando cambie el diseño o se valide un tramo. Incluir el archivo en la misma PR que los cambios. La escena de laboratorio de B es una copia independiente y puede tener una versión anterior del decorado.
