# Fase 8 · Parte B · Entrega a A

Rama `codex/f8b-recorrido`, desde `main` @ `e0a757a`. No toca `SampleScene`, `OrbitalWorld` ni `OrbitalPreview`.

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

## Qué depende de tu decorado

| Regla | Bloques afectados hoy |
|---|---|
| Los Scouts que cruzan necesitan 20 u sin túnel ni anillos (`*Clutch*`), porque llegan a X ±6 | 05, 13, 15 y 16 |
| Las compuertas van fuera de los túneles | 07, 10 y 16 |
| Dentro de un túnel solo hay Sentry, Charger y Scouts verticales (X ±3) | 10, 13 y 16 |

`B07` conserva su patrulla dentro de la galería de `Avenue`, como se jugó en la fase 6. Los pilares de los puentes no
tienen test. Hoy quedan a unas 9 u del centro, así que hay margen.

Todos los enemigos de `B16` quedan atrás antes de Z 2400, donde `RunController` limpia la ruta.

## Comprobado y pendiente

- **Comprobado.** Tests de Edit Mode, reconstrucción sin cambios de contenido e imágenes de todas las oleadas desde `B03`
  con el decorado actual.
- **Pendiente.** Jugarlo. La dificultad, el ritmo y el recorrido con láser básico están sin probar.

`Assets/Scenes/LabOrbital.unity` ya tiene los 14 bloques enlazados para probarlos sin tocar la escena principal.
