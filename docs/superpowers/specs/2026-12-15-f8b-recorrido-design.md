# Fase 8 · Parte B · Encuentros del recorrido completo

Fecha: 2026-12-15 · Base: `main` @ `e0a757a` · Rama: `codex/f8b-recorrido`

## Intención

Doce de los 16 tramos siguen usando las plantillas de la fase 3 repetidas. Esta fase les da encuentros propios para que
el recorrido sea variado, suba de dificultad y llegue a 70 enemigos, seis más que el objetivo
inicial del [ROADMAP](../../../ROADMAP.md), por decisión del usuario.
Los Scouts dejan de cruzarse a la misma altura, porque al juntarse en el centro son un blanco fácil.

## Objetivos, no objetivos y antiobjetivos

- **Objetivos.** Crear `B04`–`B06` y `B08`–`B16`. Dar a los Scouts trayectorias
  horizontales, diagonales y verticales, con un patrón distinto según la oleada. Corregir `B07`.
- **No objetivos.** Decorado, arena, jefe y `SampleScene`, que son de A. Vida, daño, cadencia y velocidad de disparo.
- **Antiobjetivos.** Ataques inevitables, pasos que exijan Shift, daño inmediato al reaparecer, enemigos que
  atraviesen paredes u obstáculos y ajustes a mano que se pierdan al reconstruir.

## Enfoques considerados

**Construcción de los bloques**

1. **Componer cada bloque en `EncounterBuilder` (elegido).** Es el método de `B03` y `B07`. Se puede reconstruir y probar.
2. **Editar los prefabs a mano.** Los tests reconstruyen los bloques y borrarían los cambios.
3. **Reutilizar plantillas reflejadas.** Es más rápido, pero mantiene la repetición que se quiere quitar.

**Movimiento de los Scouts**

1. **Combinar trayectorias horizontales, diagonales y verticales, variando en cada oleada (decisión del usuario).**
2. **Serpentear cada uno en su lado.** Se propuso y el usuario prefirió conservar el cruce.
3. **Esquivar al ser apuntado.** Puede resultar injusto con el láser básico.

## Scouts

- Cada hueco de oleada (`WaveTrigger.Slot`) gana dos datos: `climb`, la altura que el Scout sube o baja, y `holdSide`, que
  lo mantiene en su X. Sus valores por defecto, 0 y desactivado, dan el cruce horizontal actual. Las oleadas existentes
  no cambian.
- **Horizontal:** cruza sin cambiar de altura. **Diagonal:** cruza con `climb`. **Vertical:** `holdSide` con `climb`, sube
  o baja en su lado sin cruzar ni inclinarse hacia los lados.
- La altura sigue la misma curva que el desplazamiento lateral. La altura final queda entre −2,1 y 2,1.
- El aviso, el disparo único y la duración no cambian. Sentry y Charger ignoran los dos datos.
- Dos Scouts de la misma oleada mantienen **al menos 1,5 u** de separación durante toda la trayectoria.
- `B07` tiene dos Scouts que se cruzan a la misma altura (Y −0,9). Se corrige con una diagonal, sin cambiar el número de
  enemigos ni el premio. `B03` y los bloques de A (`Launch` y `Collector`) ya cruzan a alturas distintas y no se tocan.

### Patrones

| Patrón | Movimiento |
|---|---|
| Dos alturas | Dos horizontales desde lados opuestos, uno arriba y otro abajo |
| Diagonal y horizontal | Uno cambia de altura mientras el otro cruza recto |
| Vertical y horizontal | Uno sube o baja en su lado mientras el otro cruza |
| Persecución | Dos horizontales desde el mismo lado, a distinta altura y uno más retrasado |
| Diagonales paralelas | Dos desde el mismo lado con la misma inclinación, uno encima del otro |
| Doble vertical | Uno a cada lado, uno sube y el otro baja |
| Tres alturas | Tres horizontales escalonados, con el central desde el lado opuesto |
| Trío mixto | Un horizontal, una diagonal y un vertical |
| Trío vertical | Tres verticales, a la izquierda, en el centro y a la derecha, siempre a distinta altura |

| Oleada (bloque · Z) | Patrón | Oleada (bloque · Z) | Patrón |
|---|---|---|---|
| 04 · 105 | Dos alturas | 11 · 95 | Diagonales paralelas |
| 05 · 86 | Diagonal y horizontal | 11 · 125 | Vertical y horizontal |
| 05 · 126 | Vertical y horizontal | 12 · 95 | Dos alturas |
| 06 · 96 | Persecución | 13 · 124 | Diagonal y horizontal |
| 07 · 64 | Dos horizontales y una diagonal | 14 · 115 | Persecución |
| 08 · 118 | Tres alturas | 15 · 62 | Vertical y horizontal |
| 09 · 95 | Trío mixto | 15 · 115 | Diagonales paralelas |
| 10 · 147 | Doble vertical | 16 · 22 | Trío vertical |

**Acompañantes.** Seis ataques de Sentry o Charger llevan además un Scout, para que no estén siempre solos:

| Oleada (bloque · Z) | Acompaña a | Trayectoria |
|---|---|---|
| 09 · 50 | Sentry | Horizontal |
| 10 · 75 | Charger, en el túnel | Vertical |
| 11 · 65 | Segundo Charger | Diagonal |
| 12 · 40 | Sentry | Diagonal |
| 15 · 84 | Segundo Charger | Horizontal |
| 16 · 95 | Charger, a la salida del túnel | Vertical |

El primer Sentry (`B04`) y el primer Charger (`B06`) siguen solos para que se aprenda su ataque. El Charger de `B13`
también, porque llega justo después del checkpoint 2.

Dos oleadas seguidas nunca usan el mismo patrón. Cuando un patrón se repite más adelante, se cambian el lado de entrada
o el sentido de subida.

## Encuentros

Z es local al bloque. Las oleadas aparecen cuando la nave está 29 u antes de su Z.

| Bloque | Scout | Sentry | Charger | Oleadas (Z) | Obstáculos (Z) | Premio |
|---|---:|---:|---:|---|---|---|
| 04 | 2 | 2 | – | Sentry 45 · Sentry y 2 Scouts 105 | Mineral 70 | Bomba, primer Sentry |
| 05 | 4 | 1 | – | Sentry 62 · 2 Scouts 86 · 2 Scouts 126 | Mineral 24 y 72 | Láser, justo antes del mineral de su lado |
| 06 | 2 | – | 1 | Charger 70 · 2 Scouts 96 | Mineral 24 · compuerta 140 | Escudo |
| 08 | 3 | 1 | – | Sentry 92 · 3 Scouts 118 | Compuerta alta 30 y baja 62 | – |
| 09 | 4 | 2 | – | Sentry y Scout 50 · Sentry y 3 Scouts 95 | – | – |
| 10 | 3 | – | 1 | Charger y Scout 75 · 2 Scouts 147 | Compuerta baja 20 y alta 126 | Bomba |
| 11 | 5 | – | 2 | Charger 45 · Charger y Scout 65 · 2 Scouts 95 · 2 Scouts 125 | – | – |
| 12 | 3 | 2 | – | Sentry y Scout 40 · Sentry y 2 Scouts 95 | – | Escudo |
| 13 | 2 | – | 1 | Charger 70 · 2 Scouts 124 | – | Láser, en el Charger |
| 14 | 2 | 2 | – | Sentry 75 · Sentry y 2 Scouts 115 | Mineral 25, 45 y 84 | – |
| 15 | 5 | 1 | 2 | Charger 30 · Sentry y 2 Scouts 62 · Charger y Scout 84 · 2 Scouts 115 | – | – |
| 16 | 4 | 1 | 1 | 3 Scouts 22 · Sentry 70 · Charger y Scout 95 | Compuerta 130 | Escudo |
| **Nuevos** | **39** | **12** | **8** | | | |

Con los 11 Scouts de `Launch`, `Collector`, `B03` y `B07`, el recorrido suma 50 Scouts, 12 Sentry y 8 Charger: 70.
Las Z son un punto de partida. Se pueden ajustar tras jugar si se cumplen las reglas siguientes.

## Reglas de colocación

- **Espacio de los Scouts.** Avanzan unas 20 u mientras cruzan y acaban en X ±6. Entre su Z y 20 u después no puede haber
  túnel, compuerta ni mineral. Tampoco puede haber compuertas en las 20 u anteriores.
- **Túneles.** Su pared interior está a unas 6,4 u del centro. Dentro solo se usan Sentry, Charger y Scouts verticales, que
  no salen de X ±3. Las compuertas van fuera. El test lee los túneles (`gallery`) del decorado enlazado en `SampleScene`, así que avisa si A los mueve. `B07`
  queda fuera de esta regla porque ya se ha jugado en su posición actual. Se revisará en imágenes.
- **Anillos de `Foundry`.** Los Scouts de `B05` evitan los anillos de Z 47 y 109.
- **Reaparición.** En `B13` no aparece nada hasta 35 u después del arco, es decir, 3,5 s, como en `B07`.
- **Entrada a la arena.** `RunController` borra los enemigos vivos en Z 2400. Todos los de `B16` deben haber quedado atrás
  antes de ese punto.
- **Densidad.** Nunca más de cinco enemigos a la vez, también en las uniones y aunque no se destruya ninguno.
- **Paso libre.** Cada fila de mineral deja al menos 1 u de posiciones libres con el movimiento de meteoros de A.
- **Scout y Sentry separados.** Ningún Scout aparece dentro de la Sentry de su oleada ni la atraviesa.
- **Sentry a la vista.** Ningún mineral la tapa cuando empieza su aviso.

## Verificación

- **Tests de Edit Mode.** Contrato de los 14 bloques, recuento por bloque y total, separación de los Scouts, las reglas
  anteriores, patrón de cada oleada, movimiento idéntico con los valores por defecto y reconstrucción sin cambios en los archivos.
- **Imágenes.** Cada tramo renderizado con su decorado.
- **Prueba jugable del usuario en `LabOrbital`.** Por sectores, y al final un recorrido completo solo con láser básico.

## Orden y entrega

Primero las trayectorias de los Scouts y `B07`. Después los sectores 1, 2 y 3, cada uno con sus tests y su prueba jugable.
La entrega a A explica cómo enlazar los bloques con *Link available orbital encounters* y qué reglas dependen de su decorado.

## Ampliación tras la primera prueba (2026-12-15)

El usuario completó una partida en 4:30. A petición suya:

- **Bomba.** Rompe todas las rocas de su radio (4,5 u), con los mismos fragmentos que el láser. No afecta a compuertas.
- **Plataforma de Sentry.** Aparece a la vez que la torreta, porque antes la delataba. Si el decorado tiene carretera
  (`Deck`) en ese punto, la torreta se apoya en ella y no hay plataforma.
- **Warden.** Vida de 1100 a 1800. En furia hace dos ataques seguidos, abanico y ráfaga, cada uno con su aviso, antes de
  abrir las placas. Tras una segunda partida de 4:41, el núcleo queda expuesto 1,7 s en lugar de 2,5 s.

## Integración de 8A (2026-12-16)

- **`B16`.** El decorado `Approach` abre con un túnel entre Z 20 y 70. Los tres Scouts de Z 22 pasan a ser verticales,
  porque dos de ellos cruzaban a 0,4 u de la pared.
- **`LabOrbital`.** Se regenera con los 16 decorados de 8A y la cámara del reactor.

## Queda a criterio de quien implementa

Las X e Y de cada enemigo y roca, el valor de cada `climb`, el tipo de compuerta donde la tabla no lo indica y los nombres
de las funciones, siempre dentro de las reglas anteriores.
