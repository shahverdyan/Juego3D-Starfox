# Fase 6 · Parte B · Entrega a A

Rama `codex/f6-encuentros`, desde `main` @ `43441dd`, con tu fase 7A (`e63455f`) ya integrada. No modifica `SampleScene`, `OrbitalWorld` ni `OrbitalPreview`.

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

## Qué tienes que hacer

1. Abrir `SampleScene` y ejecutar *Tools → Brecha → Link available orbital encounters*.
2. Comprobar que la consola indica dos encuentros actualizados, `B03` y `B07`, y guardar la escena.
3. Jugar los segundos 25–40, la tecla 1 y Esc.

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
- **Pendiente.** Prueba jugable, lectura de avisos y furia en movimiento, y rendimiento en la avenida.
