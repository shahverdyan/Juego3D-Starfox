# Brecha de Cobalto

Rail shooter en 3D inspirado en Star Fox 64, hecho en Unity para Videojocs (FIB, UPC, curso 2026/27).
Una nave de rescate cruza un cinturón minero, una ciudad orbital y un reactor hasta enfrentarse al jefe, Warden.

**Autores:** Cristian Alexander Conrado Ozonian y Aleks Shahverdyan.

## Abrir y jugar

1. Abrir la carpeta con Unity `6000.5.0f1`. La primera importación reconstruye `Library`.
2. Abrir [SampleScene](Assets/Scenes/SampleScene.unity), la única escena de la compilación, y pulsar Play.

| Entrada | Acción |
|---|---|
| WASD | Mover la nave |
| Ratón | Apuntar |
| Clic izquierdo / derecho | Láser / bomba |
| Shift | Barrel roll, con un instante de invulnerabilidad |
| 0, 1, 2, 3 | Ir al inicio, a los dos checkpoints o al jefe |
| Esc | Volver al menú |
| R | Nueva partida tras ganar o perder |

## Dónde está cada cosa

| Carpeta | Contenido |
|---|---|
| `Assets/Scripts` | Código del juego |
| `Assets/OrbitalWorld` | Decorado, cielo y movimiento de los obstáculos |
| `Assets/OrbitalEncounters` | Encuentros de los bloques 3 a 16 |
| `Assets/Editor` | Generadores de prefabs y sonidos, y pruebas |
| `ArtSource` | Fuentes de los modelos de Blender |

Las pruebas se ejecutan en *Window → General → Test Runner → EditMode*. Regeneran prefabs, así que conviene
guardar los cambios antes.

## Música

- Menú y recorrido: [Through Space](https://opengameart.org/content/through-space), de Maxstack, con licencia
  [CC BY-SA 3.0](http://creativecommons.org/licenses/by-sa/3.0/).
- Warden: [Final/Boss Battle #1](https://opengameart.org/content/finalboss-battle-1), de nene, con licencia
  [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).

## Documentación

- [Memoria](docs/memoria/memoria.docx)
- [Plan de desarrollo y lista de entrega](ROADMAP.md)
- [Estado del nivel, tramo a tramo](ESTADO_NIVEL.md)
- [Guía para cambiar sonidos, música y modelos](docs/asset-guide.md)
