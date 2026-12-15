# Fase 6 · Parte B · Entrega a A

Rama `codex/f6-encuentros`, desde `main` @ `43441dd`, con tu fase 7A y tus meteoros destructibles (`d5ac5b6`) ya integrados. No modifica `OrbitalWorld` ni `OrbitalPreview`. En `SampleScene` solo cambian
los enlaces de `B03` y `B07`, hechos con tu herramienta.

## Qué cambia

- **Scout, Sentry, Charger y Warden** tienen mallas orbitales. Son los mismos prefabs, con los mismos GUID, así que la
  ruta y la arena los muestran sin reenlazar nada. Vida, daño, tiempos y volúmenes de colisión no cambian.
- **Warden se adelanta.** El ROADMAP dejaba su malla para 7B. Con las piezas siguientes, las mallas de 7B quedan hechas.
- **`B03` y `B07`** están en `Assets/OrbitalEncounters/Blocks`.
- **Compuertas, postes, arco de checkpoint, balizas y premios** también tienen mallas orbitales, sobre los mismos
  prefabs. Los volúmenes que hacen daño no cambian. Las rocas grises de los bloques son ahora tu mineral.
- **Cada Sentry tiene suelo.** Una plataforma sin collider forma parte del bloque y sigue ahí al destruir la torreta. Su
  base llega a tus cubiertas con la superficie en Y −4,7 y, donde no hay cubierta, flota sobre propulsores.
- **Las plantillas antiguas ya no llevan rocas ni balizas de fondo.** El fondo es tu decorado.
- **Material.** Los cascos usan tu `Alloy.mat` sin modificarlo. Si cambias ese sombreador, conserva `_EmissionColor`,
  porque con él se ve el destello de impacto.

## Contraste de amenazas (7B)

- **El rojo queda reservado para las amenazas.** Los disparos eran de un amarillo pálido, como tus lámparas y estrellas.
  Ahora son rojos, algo mayores y con más estela. El radio que hace daño (0,25) no cambia. Conviene que el decorado
  no use rojo brillante cerca del volumen de vuelo.
- **Scout y Charger llevan bordes luminosos rojos**, para separarlos de los túneles oscuros. El Scout los añade sobre tu
  Manta, que no cambia. El núcleo de Warden es naranja, no amarillo.
- **`B03` con tus meteoros en movimiento.** La roca interior es más pequeña (radio 1,1) para dejar al menos una unidad
  de paso en cada fila durante todo el barrido. Un test lo comprueba con los ajustes de `SampleScene`: si subes `drift`
  o los tamaños y falla, la fila se ha cerrado demasiado.

## Explosiones nuevas

- **Bomba.** Tu `PulseBomb` apunta ahora a `Assets/Prefabs/Combat/BombBlast.prefab`. Es lo único que cambia en él. El
  efecto conserva tu sonido y lanza sus partículas como `PulseWave`, que queda solo como plantilla del generador. La esfera violeta se detiene en
  el radio que hace daño (4,5), es translúcida y dura 0,75 s.
- **Warden.** Al morir pierde los ocho brazos uno a uno, se contrae hacia el núcleo y estalla a los 2 s. `Defeated`
  llega 1,5 s después, como antes. Los restos no tienen colisión y se borran solos.
- Se generan con *Tools → Brecha → Build explosions*. Los enemigos normales conservan `TargetBreak`.

## Qué tienes que hacer

1. `B03` y `B07` ya están enlazados en `SampleScene` en esta rama. Si tienes cambios tuyos en la escena sin subir,
   avisa antes de integrarla.
2. Jugar los segundos 25–40, la tecla 1 y Esc.

## Decisiones que conviene revisar

- La compuerta de `B07` está en Z local 135. La galería de `Avenue` ocupa Z 60–110.
- `B07` no tiene peligros hasta Z local 35. La patrulla aparece a los 3,5 s de cruzar el arco.
- Al enlazar `B03` se pierde el `LaserUpgrade` que daba `BlockRocks` en ese tramo. El primer láser está en `Launch` y el
  siguiente en `B07`.

`Assets/Scenes/LabOrbital.unity` es una copia de `SampleScene` con los dos bloques enlazados, fuera de la compilación.
Para actualizarla con tu última escena, borrarla y ejecutar *Build Phase-6B Encounters*.

## Comprobado y pendiente

- **Comprobado.** Tests de Edit Mode, reconstrucción sin cambios en los archivos e imágenes de los modelos y los dos
  tramos renderizadas en Unity.
- **Contraste.** Imágenes fijas en `AmberIntake`, `LightGallery`, `Foundry` y `Refinery`.
- **Pendiente.** Jugar con los disparos nuevos y los meteoros en movimiento, y medir el rendimiento en la avenida.
