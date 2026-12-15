# Brecha de Cobalto · Estado del nivel

[Roadmap y objetivos de 8B](ROADMAP.md#fase-8--recorrido-completo-y-densidad) · [Entrega de 6B y 7B](docs/superpowers/specs/2026-12-15-f6b-encuentros-handoff.md) · [Escena jugable](Assets/Scenes/SampleScene.unity)

## Cómo leer el recorrido

**A** construye el decorado y enlaza las entregas en la escena. **B** diseña los encuentros. Un tramo puede tener decorado propio y seguir usando una oleada provisional.

- **Construido** indica que el tramo tiene un prefab de decorado activo con malla que no se repite en otra posición. **Repetido** señala un decorado compartido.
- **Plantilla** identifica el encuentro provisional. **Disponible** indica que el prefab numerado existe, pero falta conectarlo. **Enlazado** confirma que la escena lo usa sin espejo. Launch y Collector se conservan.
- Los segundos corresponden al vuelo continuo. Se cuentan las apariciones programadas, aunque una oleada se active antes del límite del tramo. Manta pertenece a la familia Scout. Warden se cuenta aparte.

## Recorrido guardado en SampleScene

<!-- ruta:inicio -->

**16 tramos de 15 s** · 40 enemigos comunes · 52 meteoros peligrosos · 10 compuertas.

**Integración** · 16 de 16 tramos con decorado propio · 2 de 14 encuentros nuevos enlazados.

### 1. Cinturón minero

| Tramo | Segundos | Escenario | Decorado A | Enemigos | Meteoros | Puertas | Encuentro B |
|---|---|---|---|---|---:|---:|---|
| 01 | 0–15 | Pista de lanzamiento | Construido | 4 Manta | 2 | 1 | Launch |
| 02 | 15–30 | Anillos y galería azul | Construido | 2 Manta | 2 | 2 | Collector |
| 03 | 30–45 | Cañón de meteoros | Construido | 2 Scout | 12 | 0 | Enlazado B03 |
| 04 | 45–60 | Muelles de extracción | Construido | 4 Scout | 0 | 0 | Plantilla · BlockDrones |
| 05 | 60–75 | Maquinaria minera | Construido | 2 Scout | 12 | 0 | Plantilla · BlockRocks |
| 06 | 75–90 | Puente de acceso a la ciudad | Construido | 4 Scout | 0 | 0 | Plantilla · BlockDrones |

### 2. Ciudad orbital y refinería · checkpoint 1

| Tramo | Segundos | Escenario | Decorado A | Enemigos | Meteoros | Puertas | Encuentro B |
|---|---|---|---|---|---:|---:|---|
| 07 | 90–105 | Avenida orbital | Construido | 3 Scout | 0 | 1 | Enlazado B07 |
| 08 | 105–120 | Conductos y puentes | Construido | 4 Scout | 0 | 0 | Plantilla · BlockDrones |
| 09 | 120–135 | Plaza de carga | Construido | 1 Sentry | 0 | 2 | Plantilla · BlockGate |
| 10 | 135–150 | Túnel de luces | Construido | 2 Scout | 12 | 0 | Plantilla · BlockRocks |
| 11 | 150–165 | Panorámica de los observatorios | Construido | 1 Sentry | 0 | 2 | Plantilla · BlockGate |
| 12 | 165–180 | Torres de refrigeración | Construido | 4 Scout | 0 | 0 | Plantilla · BlockDrones |

### 3. Reactor · checkpoint 2

| Tramo | Segundos | Escenario | Decorado A | Enemigos | Meteoros | Puertas | Encuentro B |
|---|---|---|---|---|---:|---:|---|
| 13 | 180–195 | Colector ámbar | Construido | 1 Charger, 1 Scout | 0 | 0 | Plantilla · BlockCharge |
| 14 | 195–210 | Instalación averiada | Construido | 1 Sentry | 0 | 2 | Plantilla · BlockGate |
| 15 | 210–225 | Corredor de emergencia | Construido | 1 Charger, 1 Scout | 0 | 0 | Plantilla · BlockCharge |
| 16 | 225–240 | Entrada al reactor | Construido | 2 Scout | 12 | 0 | Plantilla · BlockRocks |

**Arena desde el segundo 240** · Construida (ReactorChamber) · Warden.

### Densidad de enemigos

| Zona | Actuales | Objetivo 8B | Faltan |
|---|---:|---:|---:|
| Cinturón minero | 18 | 20 | 2 |
| Ciudad orbital y refinería | 15 | 25 | 10 |
| Reactor | 7 | 19 | 12 |
| **Total** | **40** | **64** | **24** |

<!-- ruta:fin -->

## Revisión de la entrega

- **6A, 7A, 6B y 7B** integradas en main hasta la PR #12. B03 sustituye BlockRocks y B07 sustituye BlockGate. Los dos conservan el entorno de A. La patrulla de B07 tiene el premio de láser. El láser que antes daba la plantilla del 03 ya no está en ese tramo.
- **8A** integrada en main (PR #13). Hay un escenario por tramo y una cámara independiente para el jefe. La revisión de dificultad queda abierta hasta enlazar 8B.
- **8B** en la rama `codex/f8b-recorrido`, con los encuentros 04–06 y 08–16 construidos y comprobados con los decorados de 8A. Falta enlazarlos en la escena con *Tools → Brecha → Link available orbital encounters*. Hasta entonces, las tablas de arriba siguen contando las plantillas. El recorrido pasa a 70 enemigos (20, 29 y 21 por sector), seis más que el objetivo de 64. El láser puede recuperarse en 07 y en 13. Detalles en la [entrega de 8B](docs/superpowers/specs/2026-12-15-f8b-recorrido-handoff.md).
- **9** pendiente de la integración completa, el perfilado y la prueba en ejecutable.

| Tramos | Avance de A | Siguiente comprobación al jugar |
|---|---|---|
| 01–02 | Salida y galería aprobadas como referencia | Conservar el acceso al primer láser y comprobar la transición a B03. |
| 03–05 | Cañón, muelles y maquinaria. Zigzag de B03 superado sin daño en prueba automática. | Revisar el margen de reacción al entrar al cañón y al encontrar el primer Sentry de 8B. |
| 06–07 | Nuevo puente de entrada, avenida y B07. Puerta del segundo 103,5 superada sin daño. | Probar la recuperación del láser al destruir la patrulla tras reaparecer. |
| 08–10 | Viaducto, plaza y galería azul | Mantener huecos legibles al salir del túnel con las oleadas de B. |
| 11–12 | Panorámica nueva con dos observatorios y tráfico, seguida de torres de refrigeración | Vigilar contraste y tiempo de reacción del Charger previsto en 11. |
| 13–14 | Colector y nueva instalación averiada con bobinas rotas | Verificar espacio al reaparecer en el checkpoint 2 y visibilidad de la torreta. |
| 15–16 | Corredor de emergencia y aproximación con vista del reactor | Reservar espacio de maniobra y despejar la última entrada antes de Warden. |
| Arena | Cámara independiente con tres turbinas en contrarrotación | Probar el combate hasta la victoria y verificar que se leen los ataques en modo furia. |

## Pruebas de 8A · 15 de diciembre

- Unity 6000.5.0f1 en una copia aislada de la escena de juego. Pasaron las 291 pruebas de Edit Mode.
- Vuelo automático a 1280 × 720 y 1280 × 800. Se comprobaron la carga de los 16 decorados, la continuidad de la cámara del reactor al entrar en combate, los saltos 1–3, las dos reapariciones y la limpieza al salir con Esc.
- En 16:10 se desactivó la protección de prueba para las cuatro filas de B03 y la puerta de B07. Ambas se cruzaron con el escudo a 100 y sin Shift. La puerta requiere corregir la altura antes de cruzarla. Los paneles se retiran hacia los bordes después del paso.
- El resto del recorrido automático usó protección. Quedan la partida manual sin ayudas, la victoria contra Warden, el equilibrio tras 8B y la medición del rendimiento.

## Mantenimiento

Al guardar SampleScene, importar prefabs o recompilar scripts en el Editor, Unity recalcula el bloque entre marcas. También se puede usar **Tools → Brecha → Actualizar estado del nivel**. En batch se ejecuta `-executeMethod OrbitalRouteStatus.Refresh`.

La tabla de revisión recoge decisiones y pruebas manuales. Actualizarla cuando cambie el diseño o se valide un tramo. Incluir el archivo en la misma PR que los cambios. La escena de laboratorio de B es una copia independiente y puede tener una versión anterior del decorado.
