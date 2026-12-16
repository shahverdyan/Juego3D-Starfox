# Fase 8 · Parte B · Entrega a A

Rama `codex/f8b-recorrido`, con `main` @ `b9c46e1` (8A) ya integrada. No cambia `SampleScene`, `OrbitalWorld` ni
`OrbitalPreview`.

## Qué tienes que hacer

1. Abrir `SampleScene` y ejecutar *Tools → Brecha → Link available orbital encounters*. Enlaza `B04`–`B06` y
   `B08`–`B16`. Después, guardar la escena. Hasta entonces, la partida sigue con las plantillas antiguas en esos tramos.
2. Jugar el recorrido con las teclas 0, 1 y 2, y entrar al reactor desde el bloque 16.
3. Al cambiar decorados en 8A, pasar `RouteRulesTests`. Lee los decorados enlazados en `SampleScene` y nombra el bloque
   que deja de encajar.

## Qué cambia

- **Doce bloques nuevos** en `Assets/OrbitalEncounters/Blocks`. El recorrido pasa a 70 enemigos: 50 Scouts, 12 Sentry y
  8 Charger. Son seis más que el objetivo del ROADMAP, para que Sentry y Charger no ataquen siempre solos.
- **Los Scouts vuelan de tres formas:** horizontal, diagonal y vertical. Cada oleada combina las suyas y dos Scouts de
  una oleada nunca se acercan a menos de 1,5 u. `Launch` y `Collector` se comportan igual que antes.
- **`B07`:** mismos enemigos y mismo premio, pero los dos Scouts inferiores ya no se cruzan a la misma altura.

- **Bomba y rocas.** `Bomb` y `RockHazard` son tuyos: ahora la bomba rompe las rocas de su radio con `RockHazard.Shatter`,
  que también usa el último impacto del láser.
- **Sentry.** La plataforma aparece con la torreta. Si hay una pieza `Deck` debajo, la torreta baja a la carretera y no
  hay plataforma. Se decide al aparecer, así que se adapta a tus cambios.
- **`B16`.** Sus tres primeros Scouts son verticales, porque tu `Approach` tiene un túnel entre Z 20 y 70.
- **Warden.** 1800 de vida y, en furia, dos ataques seguidos antes de abrir el núcleo, que queda expuesto 1,7 s.

## Qué depende de tu decorado

Revisado con los 16 decorados de 8A.

| Regla | Bloques afectados hoy |
|---|---|
| Los Scouts que cruzan necesitan 20 u sin túnel ni anillos (`*Clutch*`), porque llegan a X ±6 | 05, 13 y 16 |
| Las compuertas van fuera de los túneles | 07, 10 y 16 |
| Dentro de un túnel solo hay Sentry, Charger y Scouts verticales (X ±3) | 10, 13 y 16 |

`B07` conserva su patrulla dentro de la galería de `Avenue`, como se jugó en la fase 6. Los pilares de los puentes no
tienen test. Hoy quedan a unas 9 u del centro, así que hay margen.

Todos los enemigos de `B16` quedan atrás antes de Z 2400, donde `RunController` limpia la ruta.

## Comprobado y pendiente

- **Comprobado.** Tests de Edit Mode, reconstrucción sin cambios de contenido e imágenes de todas las oleadas desde `B03`
  con el decorado actual.
- **Jugado.** Una partida completa del usuario en 4:30, y otra en 4:41 con los cambios de bomba, Sentry y Warden. Las
  dos fueron con los decorados anteriores a 8A. Después volvió a jugarlo con 8A integrada y dio el visto bueno.
- **Láser básico.** Warden cae en aproximadamente 1:40 sin la mejora, unos 5:40 de partida. Se mantiene en 1800 de vida.
- **Pendiente.** `ESTADO_NIVEL.md` calcula lo que falta con el objetivo antiguo de 64. El nuevo reparto es 20, 29 y 21
  (`Goals` en `OrbitalRouteStatus`, que es tuyo).

`Assets/Scenes/LabOrbital.unity` ya tiene los 14 bloques enlazados para probarlos sin tocar la escena principal.
Es una copia: si cambias decorados en `SampleScene`, bórrala y ejecuta *Build Phase-6B Encounters*.

Los tests buscan los anillos y la carretera por el nombre de sus modelos, `Clutch` y `Deck`. Si los renombras, avisa.
