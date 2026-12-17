# Brecha de Cobalto · Plan de desarrollo

**17 de diciembre · Plan vigente.** Fases 1–8 y 9A integradas en `main` (PR #1–#17), incluidos los ajustes de enemigos, meteoros y láser. El juego está completo. La música nueva está montada. Quedan las pruebas de 9B y la [entrega](#margen-y-entrega). Consulta el [estado del nivel por tramos y las pruebas de 9A](ESTADO_NIVEL.md) y el [reparto de las fases 8 y 9](#rediseño-orbital). Las primeras secciones conservan la historia del proyecto.

**Meta del miércoles 16 de diciembre de 2026** — Una partida completa de unos cinco minutos, jugable en el ejecutable, con victoria, derrota y vuelta a empezar. El jueves 17 queda como margen de verificación. El viernes 18 se reserva para pulido menor, vídeo y entrega.

Alcance de los 8 puntos de juego del [enunciado, pp. 1–3](docs/Exercici3D-2026_27-Q1.pdf). La parte básica y la interactividad con arte pesan 4 puntos cada una. Sin objetivos, reglas y posibilidad de recomenzar tras ganar o perder se arriesga un cero. Los fallos descuentan y se penalizan las desapariciones y reinicios bruscos. Implementar código propio a partir de la base de laboratorio. No incorporar código de Internet ni scripts de paquetes de arte.

## Qué hay en AsteroidRunner

Inspección de archivos, sin ejecutar Play. Los valores siguientes describen la base. Las cifras de diseño de las fases son puntos de partida ajustables.

| Área | Estado comprobado y consecuencia |
|---|---|
| Proyecto | Unity `6000.5.0f1`, URP 17.5.0, Input System 1.19.0 y uGUI. [SampleScene](Assets/Scenes/SampleScene.unity) es la única escena de compilación. Mantenerla y usar paneles para las tres pantallas. |
| Jugador | `Ship` parte en Z = −9. Tiene Rigidbody dinámico sin gravedad, rotaciones bloqueadas, BoxCollider de una unidad, modelo hijo `ship` y cámara hija. [MoveShip](Assets/Scripts/MoveShip.cs) avanza a 10 u/s, mueve X a 7 u/s, limita X a ±2 y recarga ante cualquier colisión. Girar la raíz desviaría el avance y la cámara. |
| Entrada | La acción local de `MoveShip` solo enlaza A/D y solo lee X. [InputSystem_Actions](Assets/InputSystem_Actions.inputactions) ya incluye `Player/Move` con WASD y `Attack` con clic izquierdo. `Look` lee desplazamiento del puntero. Para la mira interesa su posición absoluta. `Previous/Next` ya usan 1 y 2, evitar enlazarlos al juego. |
| Recorrido | [TileCreator](Assets/Scripts/TileCreator.cs) crea diez tramos aleatorios desde Z = 15, separados 10 u, y mantiene unos 100 u por delante de la cámara. [TileDestroy](Assets/Scripts/TileDestroy.cs) los elimina 10 u por detrás. Es infinito y no reconstruye una sección al retroceder. |
| Geometría | [Models](Assets/Models) contiene `ship.fbx` y `asteroid6/7/11.fbx` de pocos polígonos. En [Prefabs](Assets/Prefabs), cada `Tile1–4` combina tres rocas visuales cerca de Y = 0 y tres instancias de `Asteroid.prefab` con renderer oculto y BoxCollider. Los prefabs numerados solo llevan la malla y su renderer. Mover una roca suelta deja una colisión invisible. |
| Imagen y sonido | Cuatro materiales, tres texturas de roca y `cubemap.png`. La cámara usa `SkyboxMat` y tiene la única pista, `Mesmerizing Galaxy Loop.mp3`, con reproducción automática y Loop desmarcado. Hay luz direccional y Global Volume con Bloom, Vignette y Tonemapping. Faltan efectos de sonido, HUD, enemigos, ítems, jefe y flujo de partida. |

## Dirección de arte y lista de producción

Una nave de rescate atraviesa un cinturón de extracción, cruza una refinería orbital y desactiva el núcleo que controla sus drones. El mismo pórtico pasa de baliza aislada a estructura industrial y acaba rodeando al jefe. Así cambia el paisaje sin construir una ciudad. Mantener caras planas, metal grafito, cantos marfil y luces pequeñas. Cian indica al jugador y la ruta, naranja indica amenazas y franjas amarillas señalan sólidos. Distinguir siluetas incluso sin color.

**Importaciones 3D imprescindibles — ninguna.** B puede montar las piezas con primitivas en Prefab Mode. Para suavizar el acabado basta un único módulo octogonal biselado en Blender, opcional. Escala de referencia de una unidad para el cuerpo de la nave. Quitar los colliders automáticos de las piezas visuales y dejar solo los volúmenes jugables.

| Prefab que falta | Construcción rápida y lectura en vuelo | Uso |
|---|---|---|
| `Scout` | Cuña estrecha con dos aletas inclinadas y una luz central | Cruza de lado a lado, dispara una vez y sale. |
| `Charger` | Cápsula con dos pinzas frontales y ojo pulsante | Sigue con retraso, fija la posición y embiste en recta. |
| `Sentry` | Pedestal sobre roca, cabeza giratoria y dos bloques paralelos | Permanece anclada, apunta, avisa y suelta una ráfaga. |
| `Warden` | Núcleo esférico, dos placas móviles y corona de ocho vigas reutilizadas | El jefe abre las placas para exponer el núcleo. La corona anuncia el ataque. |
| `SupplyRing` | Aro de ocho barras verdes con signo + | Restaura 30 de escudo hasta el máximo. |
| `LaserUpgrade` | Dos chevrones cian en un rombo | Pasa de láser simple a doble hasta perder la nave. |
| `BombCell` | Cápsula violeta con dos bandas claras | Añade una bomba hasta el límite. |
| `RockHazard` y `Gate` | Una de las tres mallas existentes con volumen ajustado y un pórtico de vigas rayadas con abertura desplazada | Dos esquivas distintas. Unas rocas obligan a desplazarse lateralmente y las compuertas a cambiar de altura. |
| `Beacon`, `CheckpointArch` y fondo | Repetir viga, baliza y roca a varias escalas, conservar cubemap. Arco doble iluminado para los dos checkpoints | Los pilares próximos dañan. El paso central del checkpoint y los elementos lejanos son seguros. |
| Disparos y efectos | Trazo corto luminoso, esfera violeta expansiva, orbes naranjas y cuatro Particle Systems reutilizables para chispas, explosión, estela y recogida | Variar color, escala y duración. Ningún efecto debe tapar la retícula. |

Preparar sonidos cortos propios o con permiso de uso para láser, bomba, aviso enemigo, impacto, rotura, giro, recogida, checkpoint, interfaz, victoria y derrota. Variar tono y volumen de forma moderada. Conservar la música a menor volumen y activar su bucle.

## Qué aplicar de las siete presentaciones

| Lectura | Decisión práctica y límite |
|---|---|
| [IA, 26–38](docs/IA.pdf) | Trayectorias fijas, seguimiento gradual y patrones con temporizador. Estados simples para jefe y partida. Las rutas están diseñadas y el jugador avanza por un raíl, así que A*, NavMesh y máquinas jerárquicas no resuelven un problema actual. |
| [Física, 5–7, 10 y 19–29](docs/fisica.pdf) | Separar detectar el contacto de aplicar daño. Paso fijo, cajas y esferas, capas y barrido entre posiciones para proyectiles rápidos. Evitar rebotes que saquen del raíl, mallas de colisión detalladas y partición espacial propia. |
| [Partículas, 3–9](docs/particules.pdf) y [billboards, 4–7 y 15](docs/billboards.pdf) | Combinar destello breve con chispas de vida y velocidad variables que pierden opacidad. Usar partículas orientadas a cámara para brillos pequeños. Limitar transparencias superpuestas. Prescindir de físicas por partícula y shaders propios. |
| [Visibilidad, 14–21](docs/visibilitat.pdf), [LOD, 6–7 y 13–16](docs/lod.pdf) y [portales, 2–11](docs/portals.pdf) | Conservar una ventana de tramos activos y el descarte de objetos fuera de cámara de Unity. Revisar apariciones bruscas a distancia. En un corredor abierto de mallas ligeras sobran los portales, la visibilidad precalculada por celdas y varias versiones de cada malla. Optimizar solo si el Profiler muestra un problema. |

El criterio de **game feel** viene del enunciado. Dar tiempo para leer el peligro, confirmar la acción al instante y mostrar su consecuencia. Por ejemplo, el ojo del dron pulsa y emite un tono, luego fija rumbo y permite esquivar. Si acierta, saltan partículas y el HUD acusa el daño. Si se esquiva con un giro, se oye el desvío y el escudo permanece intacto.

## Antes de pedir la fase 1

- [ ] La persona que haga la fase 1 abre el proyecto con Unity `6000.5.0f1` en su equipo. Esperar a que terminen las importaciones, abrir `Assets/Scenes/SampleScene.unity` y comprobar la consola.
- [ ] Hacer una prueba de referencia en Play sin guardar cambios. Comprobar avance, A/D, aparición de rocas, cámara, música y recarga al chocar. Si algo falla, conservar el primer error completo para el prompt.
- [ ] Trabajar en una sola rama, por ejemplo `codex/f1-vuelo`, y separar los cambios locales del IDE. No hace falta importar modelos ni crear objetos antes de empezar.

## Organización del equipo

La fase 1 la completa **una sola persona** en una rama, incluida la escena de prueba, el montaje y la validación. El reparto A/B comienza en la fase 2 desde el commit de vuelo probado.

- **A · integración y jugador.** Única persona que guarda `SampleScene.unity`, `ProjectSettings`, `InputSystem_Actions` y los componentes de la nave. Integra referencias entre objetos de escena.
- **B · contenido.** Mantiene prefabs de mundo, enemigos, ítems, jefe y elementos visuales del HUD, además de materiales, audio y efectos. Prueba en Prefab Mode o en `Assets/Scenes/LabB.unity` fuera de la compilación. Los prefabs reciben referencias de escena al crearse o al integrarlos A.
- Desde la fase 2, usar ramas cortas por persona y fase, por ejemplo `codex/f2-combate` y `codex/f2-enemigos`. Acordar nombres y datos al comenzar. Publicar primero los componentes compartidos con sus `.meta`, después los prefabs de B y por último las conexiones de A. Probar tras integrar y partir de ese commit para la fase siguiente.
- Editar escenas y prefabs en Unity. Evitar cambios manuales de YAML y sobrescrituras de prefabs desde la escena. Usar `[SerializeField]` privado para referencias y valores de ajuste. Mantener los nombres serializados existentes o migrarlos desde el Inspector. Versionar cada asset con su `.meta`. Dejar fuera archivos locales del IDE, Library y Temp.
- Cada fase se pide por separado con el texto al final de su sección. Se considera cerrada al pasar su prueba jugable con la consola sin errores ni referencias perdidas. Si falla, resolver la regresión antes de ampliar alcance.

## Fase 1 · Sábado 12 · Pilotaje, cámara y daño · Una persona

**Objetivo jugable.** Sentir el desplazamiento en profundidad al volar entre rocas. Con W+D la nave sube hacia la derecha, levanta el morro y baja el ala derecha. La cámara acompaña con una inclinación menor y el horizonte se ladea. Al soltar las teclas se nivela suavemente y conserva la posición alcanzada en X/Y. El ratón mantiene el control de la mira durante la maniobra.

**Orden de trabajo para una persona**

1. **Vuelo.** Adaptar `MoveShip`. Leer WASD en Update y mover el Rigidbody en FixedUpdate. W sube, S baja y A/D desplazan lateralmente. Admitir las cuatro diagonales con la misma velocidad máxima que en un eje. Aplicar aceleración y frenada breves, limitar X/Y, anular la velocidad que empuja contra un límite y mantener el avance por +Z mundial.
2. **Animación de la nave.** Crear `ShipVisuals`. A partir de la velocidad transversal, inclinar las alas hacia el giro, subir o bajar el morro y orientarlo ligeramente hacia el lado de avance. Combinar los tres movimientos en diagonal y suavizar las inversiones. Con Shift, sumar una vuelta de 360° en un pivote separado. Mantener la raíz física y el collider alineados con el raíl.
3. **Cámara y profundidad.** Crear `RailCamera` en LateUpdate. Seguir Z y parte de X/Y para que la nave se desplace dentro del encuadre. Inclinar la cámara en el mismo sentido que las alas, con menor amplitud y un pequeño retraso. El escenario permanece fijo. La cámara ignora la vuelta de 360° y recupera la horizontal al terminar el desplazamiento lateral. Usar rocas próximas, balizas intermedias y fondo distante para que se aprecie el paralaje.
4. **Puntería.** Crear `ShipAim`. Proyectar el cursor desde la cámara ya actualizada hasta un punto frontal. Orientar un pivote de apuntado hacia ese punto y limitar su contribución visual para que siga leyéndose el movimiento de vuelo. Mantener la retícula en coordenadas de pantalla. En F2 el disparo usará ese mismo punto aunque la nave esté inclinada.
5. **Daño y reintento.** Crear `PlayerHealth` con escudo, protección breve y evento de destrucción. Sustituir la recarga al chocar por daño de contacto. Montar una roca reutilizable, barra de escudo, estela, chispas, sonido de impacto y explosión independiente. Permitir reintento con R tras la animación hasta tener el flujo de F3.

**Checklist de Editor**

- [ ] En `Ship`, configurar Rigidbody cinemático, sin gravedad, interpolado, y BoxCollider ajustado. Asignar `Player/Move`, posición del puntero y Shift sin duplicar la acción local. Probar avance 10 u/s, velocidad transversal 7 u/s, X ±4 e Y ±2,5.
- [ ] Montar `Ship → AimPivot → FlightPivot → RollPivot → ship` conservando la escala y orientación original del modelo. Separar `Main Camera` de `Ship`. Conectar cámara, pivotes, retícula y barra de escudo en un Canvas de pantalla.
- [ ] Exponer los ajustes con `[SerializeField]`. Empezar con 30° de alabeo de la nave, 15° de cabeceo, 8° de giro lateral del morro y 6° de alabeo de cámara. Probar seguimiento del 50 % en X/Y y suavizado de 0,10 s en la nave y 0,18 s en cámara. Ajustar distancia y campo de visión para ver la nave completa en las cuatro esquinas.
- [ ] En los tramos de prueba, colocar rocas altas y bajas y dos filas de balizas laterales. Crear `RockHazard` con malla y volumen trigger en la misma raíz, sin duplicar cajas. Usar capas Player y Hazard. Las balizas de referencia quedan fuera del espacio jugable.
- [ ] Probar escudo 100, golpe 25, giro de 0,4 s con 0,25 s invulnerable y 1 s de recarga. Asignar efectos y sonidos. Verificar que la cámara y el audio sobreviven a la destrucción.

**Prueba de salida.** Recorrer las ocho direcciones. Pasar de W+D a S+A y soltar. Comprobar que se invierten morro y alas, que el horizonte acompaña menos que la nave y que ambos vuelven suavemente a nivel sin recentrar la posición. Las balizas cercanas deben cruzar la pantalla más rápido que el fondo. Apuntar al lado opuesto y pulsar Shift junto al borde. La mira queda bajo el cursor, la cámara evita la vuelta completa y la nave permanece dentro del encuadre. Cruzar la misma roca con y sin protección. Debe descontar 0 o 25 una sola vez. Tras cuatro golpes separados, comprobar explosión y reintento.

> Ejecuta solo la fase 1 de ROADMAP.md para una persona. Prioriza el vuelo en ocho direcciones, la animación 3D de la nave y la cámara que acompaña el giro. Integra puntería, barrel roll y daño. Dame una única secuencia de montaje en Unity y detalla las pruebas verificadas. No edites YAML de escenas ni prefabs.

## Fase 2 · Domingo 13 · Combate y tres enemigos

**Objetivo jugable.** Destruir tres amenazas distinguibles con el botón izquierdo y gastar bombas con el derecho mientras se esquivan disparos y embestidas.

**Scripts y reparto**

- **A** crea `PlayerWeapons`, `Bomb` y `EnemyHealth`. Resolver primero el punto visible desde la mira y después comprobar el trayecto desde la nave para que una roca cercana bloquee el tiro. Láser instantáneo con trazo visible. Bomba con detonación por contacto o alcance y daño de área una vez por enemigo. Exponer cadencia, alcance, daño, radio y existencias.
- **B** crea `EnemyBehaviour` con tres modos configurables y `EnemyShot` con barrido por paso y caducidad. Monta los tres prefabs de la tabla. Recibir el objetivo al aparecer. Reutilizar salud, alarma, impacto y explosión. Probar los tres patrones en una secuencia corta y repetible.

**Checklist de Editor**

- [ ] A crea las capas Enemy, EnemyShot y Pickup. Conecta `Attack`, botón derecho, origen de tiro, cámara, máscaras, trazo, bomba, sonidos y contador. Iniciar con tres bombas y fijar máximo cinco. Excluir jugador, ítems y VFX de la consulta del láser. Incluir triggers de obstáculos.
- [ ] B coloca volúmenes simples, pivotes, puntos de salida, salud y efectos. Usa Rigidbody cinemático para los enemigos móviles con contacto. Ajusta duración de aviso, velocidad y pausas para que se puedan esquivar. Los disparos enemigos solo dañan al jugador.
- [ ] A integra una oleada de prueba frente a la nave, con las tres siluetas a diferente altura. Probar que el audio y las partículas terminan aunque se retire la entidad.

**Prueba de salida.** Distinguir cruce, seguimiento con embestida y ráfaga fija sin leer nombres. Acertar con la mira en los bordes, fallar tras una roca y destruir dos enemigos con una bomba. Al llegar a cero, el clic derecho indica falta de carga. El giro evita también daño enemigo.

> Ejecuta solo la fase 2 de ROADMAP.md sobre la fase 1 integrada. Reutiliza la mira y el sistema de daño. Entrega los scripts de combate y los tres comportamientos, los ajustes de prefabs y las pruebas de salida. No edites YAML de escenas ni prefabs.

## Fase 3 · Lunes 14 · Recorrido, checkpoints y recompensas

**Objetivo jugable.** Cruzar tres sectores con dos checkpoints, recoger los tres tipos de premio, perder vidas y continuar desde el punto correcto. Llegar a la arena final sin generación infinita.

| Tecla | Distancia desde la salida | Tiempo a 10 u/s | Contenido |
|---|---:|---:|---|
| 0 | 0 | 0:00 | Cinturón, rocas, exploradores y primera mejora |
| 1 | 900 | 1:30 | Checkpoint 1, refinería, compuertas y torretas |
| 2 | 1800 | 3:00 | Checkpoint 2, pinzas, oleadas mixtas y recuperación |
| 3 | 2400 | 4:00 | Arena despejada y entrada del jefe en F4 |

**Scripts y reparto**

- **A** adapta `TileCreator` y `TileDestroy` para un recorrido fijo. Medir distancia desde la Z de salida, no desde la cámara. Componer 16 bloques de 150 u con patrones repetibles de 15 tramos de 10 u, huecos incluidos. Mantener solo los cercanos. Activar oleadas al cruzar su distancia, no al precargar geometría. Crear `RunController` para progreso, 3 vidas totales, muerte, transición, reaparición y saltos 0–3. Al llegar a la arena detener solo Z y esperar al jefe.
- **B** crea `Pickup` y configura un premio opcional en enemigos seleccionados mediante su evento de muerte. El objeto queda por delante y dentro de los límites de vuelo. Garantizar ejemplos tempranos sin depender del azar. Montar compuerta, balizas, arcos y variaciones de tiles. Preparar los bloques con descansos y rutas transitables en X/Y.

**Checklist de Editor**

- [ ] A conecta en `RunController` al jugador, cámara, generador y una raíz para instancias temporales. Configura los cuatro destinos y la lista de bloques. Reutiliza una sola operación de reconstrucción para saltos y reaparición. Retirar antes tramos, proyectiles, ítems, oleadas y temporizadores anteriores. Recolocar la cámara sin interpolar desde la posición previa.
- [ ] B monta cuatro plantillas de 15 segundos con balizas de entrada y salida. Alternar esquiva de rocas, cruce de drones, compuerta con centinela y embestida con recuperación. A combina 6, 6 y 4 bloques por sector. Variar la altura o reflejar la distribución al repetir. Reservar un carril libre de obstáculos en cada oleada.
- [ ] B sitúa el trigger de cada checkpoint a todo el ancho y alto, con señal visual y sonora. Deja dos segundos de margen seguro al reaparecer. Ajusta cajas solo a los sólidos de la compuerta y pilares. Comprueba los accesos entre dos bloques consecutivos.
- [ ] B conecta los tres premios con SphereCollider trigger, giro, partículas y sonido. A enlaza escudo, nivel de láser y bombas. Recoger una sola vez, respetar topes y perder el láser doble al morir.
- [ ] A conecta contador de vidas y transición. Al morir, bloquear control, mostrar explosión, descontar una vida y fundir. Con vidas, restaurar escudo y carga inicial de bombas en el último checkpoint o inicio. Sin vidas, mostrar derrota y reintento desde cero. El salto 3 conserva el segundo checkpoint como último válido.

**Prueba de salida.** Recorrer los 2400 u en unos cuatro minutos sin morir. Morir antes y después de cada arco. Usar 2 → 0 → 3 → 1 sin duplicados. Comprobar los tres efectos de recogida, la pérdida de mejora y una derrota completa. Llegar al final todavía no concede victoria.

> Ejecuta solo la fase 3 de ROADMAP.md. Convierte el generador existente en un nivel finito, integra vidas, recompensas, checkpoints y saltos 0–3. Explica cómo montar los bloques y verificar que reaparecer reconstruye la partida. No edites YAML de escenas ni prefabs.

## Fase 4 · Martes 15 · Jefe y partida completa

**Objetivo jugable.** Entrar desde el menú, superar el nivel venciendo al jefe o perder todas las vidas, volver a jugar y acceder a créditos. Esta noche debe existir un primer ejecutable completo.

**Scripts y reparto**

- **A** amplía `RunController` con menú, juego, jefe, transición, victoria, derrota y créditos. Crea `GameUI` y configura el Canvas de escena con los elementos de B. El HUD refleja escudo, vidas, bombas, láser, retícula y salud del jefe. Esc vuelve al menú desde el juego. Bloquear disparos y avance fuera de la partida. Reiniciar valores, cursor y temporizadores al volver a jugar.
- **B** crea `BossController` y `Warden`. Estados de entrada, aviso, ataque, núcleo expuesto y destrucción. Alternar abanico con hueco y ráfaga dirigida, reutilizando `EnemyShot`. Animar las placas y señalizar los impactos bloqueados. Ajustar salud y ventanas para unos 60 s de combate con láser básico. Emitir una sola victoria tras la explosión.

**Checklist de Editor**

- [ ] A monta paneles Menú, Jugar y Créditos en la misma escena, más victoria y derrota con botones Reintentar y Menú. Conectar botones y HUD, un EventSystem con InputSystemUIInputModule y un único AudioListener. Activar Loop y ajustar música frente a efectos.
- [ ] B conecta corona, placas, núcleo, colliders, puntos de emisión, salud y efectos. A asigna el prefab a la arena y enlaza su derrota. Confirmar que entrar por recorrido o tecla 3 da el mismo combate sin restos de oleadas.
- [ ] A conserva solo `SampleScene` en la lista de compilación. Generar y ejecutar una primera build de escritorio. B comprueba créditos, lectura de los ataques y que la pelea se puede ganar sin bombas ni mejoras.

**Prueba de salida.** Completar Menú → Créditos → Menú → Jugar → jefe → victoria → nueva partida. Morir contra el jefe con vidas devuelve al checkpoint 2. Al gastar la última, comprobar derrota y reinicio desde cero. Repetir Esc desde vuelo y jefe. Ningún clic de interfaz consume munición.

> Ejecuta solo la fase 4 de ROADMAP.md. Integra el jefe, los paneles y el cierre de partida con el flujo existente. Detalla las conexiones del Editor y las pruebas del ejecutable. No edites YAML de escenas ni prefabs.

## Fase 5 · Miércoles 16 · Interactividad, arte y cierre

**Objetivo jugable.** Completar una partida de unos cinco minutos sin instrucciones externas, con cada interacción reconocible por su animación, partículas y sonido. Dejar una versión candidata reproducible.

**Scripts y reparto**

- **A** revisa `MoveShip`, `ShipAim`, `PlayerHealth`, `PlayerWeapons`, `RunController` y `GameUI` en los puntos donde falte respuesta. Ajusta cámara, retícula, tiempos y dificultad. Corrige regresiones y genera la build candidata.
- **B** revisa `EnemyBehaviour`, `Pickup`, `BossController` y sus prefabs. Unifica materiales, siluetas, partículas y mezcla. Si se repite la lógica, extrae un componente ligero `ImpactFeedback` con referencias a partículas, animación y sonido. Evitar introducir un gestor global a última hora.

**Checklist de Editor y ejecutable**

- [ ] Disparo, bomba y giro muestran trazo o estela, impulso visual y sonido. Al recibir daño se ven chispas, destello de escudo y cambio inmediato de barra. No hay sacudidas que desplacen la puntería.
- [ ] Impactar en roca, pilar o compuerta produce chispas, pulso en el punto de contacto y golpe audible. Cruzar un checkpoint enciende el arco con una onda, tono y aviso breve.
- [ ] Cada enemigo y el jefe anticipan el ataque, reaccionan al impacto y explotan con sonido al caer. Cada premio gira, se contrae al recogerlo, libera partículas y actualiza el HUD. La muerte del jugador respeta la transición antes de reaparecer.
- [ ] Revisar brillo sobre el cubemap, contraste, tamaños de texto, mezcla y aparición de tramos. Probar 16:9 y 16:10. Comprobar con Profiler el momento de mayor densidad. Reducir primero partículas y decorado si falta rendimiento.
- [ ] A cronometra una partida normal completa sin atajos. B prueba en otra máquina la derrota, victoria, reintento, créditos, Esc, saltos 0–3 y dos partidas seguidas. Intercambiar pruebas tras corregir errores. Guardar el commit y ejecutable que pasaron la revisión.

**Prueba de salida.** Dos recorridos completos, uno por persona, y una derrota reproducible. Sin bloqueos, referencias rotas, daños invisibles, rutas imposibles ni reinicios súbitos. Si falta tiempo, recortar variaciones de fondo y patrones extra del jefe. Conservar todos los requisitos y las respuestas audiovisuales.

> Ejecuta solo la fase 5 de ROADMAP.md. Audita la partida frente a los 8 puntos, corrige fallos y completa el feedback pendiente. Distingue las pruebas ejecutadas de las que requieren el Editor o la segunda máquina. No edites YAML de escenas ni prefabs.

## Rediseño orbital

### Punto de partida y reparto

La [prueba de 30 segundos](Assets/OrbitalPreview/Generated/DiqueOrbital.unity) es la referencia visual aprobada. El destino es [SampleScene](Assets/Scenes/SampleScene.unity), única escena de compilación. A y B integran en `main`, con una copia de la versión anterior en una rama de respaldo. Antes de trabajar, sincronizar con el remoto. Subir entregas pequeñas y probadas con sus `.meta`. Conservar los cambios del compañero y evitar los pushes forzados.

| Responsable | Archivos propios | Resultado |
|---|---|---|
| A · entorno e integración | `Assets/OrbitalWorld/`, `ArtSource/World/`, `TileCreator.cs`, `SampleScene.unity`, pruebas de integración y, si hace falta, `RunController.cs` | Nave y menú, cielo dinámico, arquitectura, iluminación por tramo, reactor, asociación de encuentros y ejecutable |
| B · encuentros | `Assets/OrbitalEncounters/`, `ArtSource/Encounters/`, pruebas propias y generadores B si hacen falta | Mallas y comportamiento de enemigos, jefe, obstáculos con daño, oleadas, premios y equilibrio |

Solo A guarda la escena principal. B prueba en laboratorio. Ambos pueden reutilizar los FBX, los materiales y el código de [Dique Orbital](Assets/OrbitalPreview/Editor/OrbitalPreviewBuilder.cs). Mantener intactos el prototipo y [su fuente Blender](ArtSource/Orbital/dock.py). El modelado usa color de vértice, emisión en la componente Y de UV y un giro local de 180° en Y al montar la malla. Generar los cambios con el Editor de Unity, sin editar YAML a mano. Los tests regeneran contenido de B, así que cualquier variante debe sobrevivir a una reconstrucción.

### Fase 6 · Identidad y sistemas

- **6A.** Llevar Swift, menú, planeta, luz y los dos tramos aprobados a SampleScene. Cargar el decorado por bloque y mantener el cielo en toda la ruta. Eliminar la dependencia del corte de la prueba en Z 312 y de una única galería en Z fija. Preparar 03 y 07 para probar la conexión con B. Conservar los encuentros existentes hasta que llegue su sustituto.
- **6B.** Reutilizar Manta como Scout. Preparar Sentry y Charger y un generador reproducible de encuentros. Entregar primero `Assets/OrbitalEncounters/Blocks/B03.prefab` y `B07.prefab`, cada uno con `LevelBlock` en la raíz y sin decorado de A. Conservar avisos, puntos de disparo, colisiones y reacciones al impacto. Revisar la [guía de assets](docs/asset-guide.md).
- **Primera integración.** Probar los segundos 25–40, la tecla 1 y Esc. A conecta por número las entregas disponibles. A crea la arquitectura sin colliders. B coloca la compuerta completa con sus soportes y los obstáculos que hacen daño. `RunController` ya crea los arcos de checkpoint.

**Fondo y velocidad de 6A.** Estrellas lejanas casi fijas con centelleo, nebulosas lentas, planeta con nubes y cambio aparente de escala, estrellas próximas con expansión radial desde el punto de fuga y partículas 3D con estelas cortas al pasar. El desplazamiento real de la nave debe producir paralaje al girar, subir y bajar. Acentuar brevemente el giro con Shift, atenuar en túneles y ciudad, recuperar la intensidad al salir al espacio y parar el avance en el jefe. Evitar confundir partículas con proyectiles. Reiniciar sin ráfagas al saltar, morir o volver del menú.

### Fase 7 · Construcción del mundo

- **7A.** Modelar variantes de edificios, puentes, conductos y galerías. Priorizar luces secuenciales, mineral giratorio y maquinaria en movimiento. Añadir radares, tráfico lejano, vapor, fragmentos o descargas donde ayuden a leer el lugar. Mantener libre el volumen de vuelo y de cámara.
- **7B.** Terminar compuertas, obstáculos, premios y mallas de Warden. Conservar las placas móviles, el núcleo y las señales de ataque. Contrastar las amenazas con los fondos azul y ámbar.

### Fase 8 · Recorrido completo y densidad

**8A** compone los 16 tramos, transiciones y la cámara del reactor. **8B** distribuye oleadas, obstáculos y recompensas. Con el segundo Charger del túnel de luces añadido tras 9A, el recorrido tiene **71 enemigos sin muertes, más Warden**. Son apariciones programadas, ajustables tras jugar. La [tabla de seguimiento](ESTADO_NIVEL.md) recoge los recuentos de la escena guardada y las comprobaciones pendientes.

| Sector | Bloques | Scouts | Sentry | Charger | Total |
|---|---|---:|---:|---:|---:|
| Cinturón minero | 01–06 | 16 | 3 | 1 | 20 |
| Ciudad orbital y refinería | 07–12 | 21 | 5 | 4 | 30 |
| Reactor | 13–16 | 13 | 4 | 4 | 21 |
| Total | 01–16 | 50 | 12 | 9 | 71 |

Probar 2–5 enemigos simultáneos durante el combate, intercalando respiros. Alternar formaciones triangulares, entradas laterales, cruces diagonales, torretas en edificios, emboscadas tras túneles y embestidas escalonadas. Reservar los pasos estrechos para maniobrar. Evitar ataques inevitables, huecos que exijan Shift y daño inmediato al reaparecer. El tráfico de fondo queda fuera del recuento. Ofrecer láser recuperable tras ambos checkpoints y verificar el recorrido con láser básico.

**Contrato.** 150 unidades por tramo, avance de 10 u/s, X ±4 e Y ±2,5. El bloque NN empieza en Z = 150 × (NN − 1). Encuentros en Z local de 0 a menos de 150, sin espejo en los bloques nuevos. Los dos primeros conservan Launch y Collector. B entrega B03–B16 en la misma carpeta, con dos cifras. Una oleada con alcance 29 se activa 2,9 s antes de su Z. Comprobar también las uniones. La arena en Z 2400 necesita entorno independiente porque se descarga el último bloque.

| Bloque | Inicio | A · Lugar | B · Encuentro |
|---|---|---|---|
| 01 | 0:00 | Pista y salida al mineral | Conservar el primer bloque aprobado |
| 02 | 0:15 | Anillos suspendidos y galería azul | Conservar el segundo bloque aprobado |
| 03 | 0:30 | Cañón abierto hacia el planeta | Zigzag entre rocas y dos Scouts |
| 04 | 0:45 | Muelles de extracción | Presentar Sentry y ofrecer bomba |
| 05 | 1:00 | Maquinaria minera | Elegir ruta segura o premio y patrulla |
| 06 | 1:15 | Puente a la ciudad | Roca, puerta y escudo antes del arco |
| 07 | 1:30 | Checkpoint 1 en Z 900 y avenida | Margen de entrada y patrulla con láser |
| 08 | 1:45 | Conductos y puentes | Cambios de altura y pausa para apuntar |
| 09 | 2:00 | Plaza de carga con tráfico | Combinar Sentry y Scouts dejando una salida |
| 10 | 2:15 | Túnel con luces secuenciales | Paso bajo y alto, premio intermedio |
| 11 | 2:30 | Panorámica de la ciudad | Charger seguido de Scouts |
| 12 | 2:45 | Torres de refrigeración | Combate corto y escudo antes del arco |
| 13 | 3:00 | Checkpoint 2 en Z 1800 y colector ámbar | Margen de entrada, láser y embestida |
| 14 | 3:15 | Instalación averiada | Mineral y Sentry sin amenazas ocultas |
| 15 | 3:30 | Luces de emergencia | Pico de dificultad con ataques escalonados |
| 16 | 3:45 | Vista anticipada del reactor | Última maniobra y suministro, despejar la entrada |
| Arena | 4:00 | Cámara del reactor y anillos | Warden, apertura de placas y destrucción |

### Fase 9 · Integración y verificación

**9A · Escena y progreso.** Abrir `Assets/Scenes/SampleScene.unity`, la única escena de la build. El indicador inferior sigue a la nave entre Inicio, CP 1, CP 2 y Warden. Con vidas disponibles se reaparece al comienzo del sector. Una muerte en la arena devuelve al CP 2. Ver las [pruebas y las tareas manuales pendientes](ESTADO_NIVEL.md#pruebas-de-9a--16-de-diciembre).

El martes 15 se empieza por 6A y 6B y se solapa el modelado de 7. El miércoles 16 se completa el recorrido por sectores. Si hay que recortar, conservar las mecánicas y simplificar variantes de edificios o el cuerpo del jefe. El jueves 17, **9A** verifica cámara, rendimiento y build limpia. **9B** ajusta audio, efectos y equilibrio en otro PC. El viernes 18 queda para grabación y entrega.

- [ ] Cada persona completa una partida sin atajos. Anotar tiempos muertos, peligros ilegibles y daños inesperados. Recontar las oleadas reales.
- [x] Probar en Play Mode los saltos 0–3, Esc, R, muerte en los tres sectores y en la arena, victoria, derrota y reinicio.
- [x] Verificar el reactor desde el bloque 16 y desde 3. Revisar 16:9 y 16:10, el Profiler en la avenida y Warden, y el arranque en Windows fuera del Editor.
- [x] Pasar Edit Mode tras regenerar y confirmar que los 14 encuentros nuevos están enlazados.
- [x] Cambiar la música general y añadir una para Warden, con sus autores en los créditos y en la memoria.
- [x] Comprobar en OpenGameArt la licencia de la música de Warden (CC BY 4.0 o 3.0, usamos la 4.0).
- [ ] Generar una build nueva. La última documentada es anterior a los PR #16 y #17.
- [ ] Revisar en la partida manual las estelas al teletransportarse, posibles colisiones invisibles, materiales y rendimiento de la build en el segundo PC.

## Margen y entrega

- **Jueves 17** — Sin nuevas mecánicas. Verificar que el commit candidato abre desde una copia limpia y que el ejecutable funciona fuera del Editor. Repetir las pruebas afectadas por cualquier corrección. Ensayar los saltos para capturar la demo.
- **Viernes 18** — Solo pulido menor verificado, grabación y entrega. Para `demo.avi` de un minuto y máximo 150 MB, dedicar 5 s a menú y créditos, 15 s a controles y obstáculos, 15 s a enemigos y premios, 10 s a checkpoint y reaparición, 15 s a jefe, victoria y reinicio. Usar cortes y las teclas 0–3.

### Lista de entrega

Un ZIP con el nombre de un integrante (`NomCognoms.zip`), según el [enunciado](docs/Exercici3D-2026_27-Q1.pdf):

- [x] `info.txt` con los nombres del grupo.
- [ ] `memoria.pdf`, exportada de [memoria.docx](docs/memoria/memoria.docx) sin notas en amarillo.
- [ ] Carpeta `Binari` con el ejecutable y sus recursos, probada en otro PC.
- [ ] Carpeta `Projecte` compilable, sin `Library` y sin assets importados que no se usen.
- [ ] `demo.avi` de un minuto y 150 MB como máximo, grabado con la música definitiva.
