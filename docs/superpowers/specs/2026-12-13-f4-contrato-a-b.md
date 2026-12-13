# Fase 4 · Contrato A ↔ B

Fecha: 2026-12-13 · Base: `main` @ `5ec6179` · Rama de B: `codex/f4-jefe` · Diseño de B: [2026-12-13-f4b-jefe-design.md](2026-12-13-f4b-jefe-design.md)

Este documento fija cómo encaja el jefe de B (`Warden` y `BossController`) con el flujo de partida de A
(`RunController`, `GameUI`, paneles y HUD) en la fase 4 del [ROADMAP](../../../ROADMAP.md). Las firmas son
exactas: no se pueden renombrar sin avisar a la otra persona.

## 0. Reglas generales

Siguen vigentes las reglas del [contrato de F3](2026-12-13-f3-contrato-a-b.md) §0:

1. No editar YAML de escenas ni prefabs a mano.
2. A guarda `SampleScene.unity`, `ProjectSettings/*`, `InputSystem_Actions`, `RunController`, `GameUI` y los
   scripts de la nave. B guarda `Assets/Scripts/Boss/*`, `Assets/Prefabs/Boss/*`, `Assets/Audio/Boss/*`,
   `Assets/Materials/Boss/*` y `Assets/Editor/Phase4BBuilder.cs`.
3. Cada asset se versiona junto con su `.meta`.
4. Orden: B publica scripts y prefab; A conecta la escena.

## 1. El jefe (B → A)

```csharp
// Assets/Scripts/Boss/BossController.cs  (B)
public class BossController : MonoBehaviour
{
    public enum State { Waiting, Entering, Warning, Attacking, Opening, Exposed, Closing, Resting, Dying, Defeated }

    public State Current { get; }
    public float HealthFraction { get; }     // 1 → 0, salud del núcleo. Para la barra del HUD.
    public bool Vulnerable { get; }          // true mientras el núcleo está expuesto
    public event System.Action Defeated;     // una sola vez, después de la explosión final

    public void Setup(PlayerHealth player, Transform tempRoot);
}
```

Prefab: `Assets/Prefabs/Boss/Warden.prefab`.

1. A instancia el `Warden` con rotación identidad en `(0, 0, Z de la arena)`, es decir
   `route.StartZ(route.Count)` (2400), y como hijo de `tempRoot`.
2. A llama a `Setup` una sola vez, justo después de `Instantiate`:
   - `player` es la nave viva;
   - `tempRoot` es la raíz de instancias temporales del `RunController` (los disparos del jefe cuelgan de ahí).
3. A instancia el jefe **cada vez que la partida entra en la arena**: al cruzar Z = 2400 por el recorrido y
   al usar el salto 3. Las dos entradas dan el mismo combate.
4. Tras `Setup`, el jefe entra solo (4 s, invulnerable), se coloca 26 u por delante del origen del prefab y
   empieza su ciclo. A no lanza ataques ni cambia estados.
5. `Defeated` se lanza una sola vez, 1,5 s después de la explosión final, así que A puede mostrar la victoria y
   vaciar `tempRoot` en ese momento sin cortar la explosión. El jefe se destruye solo 1 s después de lanzar el
   evento, así que A no debe guardar la referencia más allá de la victoria.
6. Al morir el núcleo, el jefe llama a `PlayerHealth.Protect(4f)`: los disparos que sigan en vuelo no dañan a la
   nave durante la explosión. A no tiene que hacer nada.
7. **Si el jugador muere durante el combate**, el jefe deja de iniciar ataques. La reconstrucción normal de A
   (vaciar `tempRoot`) destruye el jefe y sus disparos. Al volver a la arena desde el checkpoint 2, A crea un
   jefe nuevo con la salud completa. Nunca se reutiliza un jefe ya preparado.
8. Destruir el jefe desde fuera es seguro en cualquier momento.
9. El núcleo y las placas son colliders en la capa `Enemy`. El láser y la bomba ya los alcanzan. No hay que
   cambiar `hitLayers` ni las máscaras de la bomba.
10. El jefe no se mueve en Z con la nave. Cuenta con que `RunController` detiene a la nave en la arena (ya lo hace
    con `MoveShip.RestartAt(z, arenaZ)`).

## 2. HUD del jefe (A)

- La barra de salud del jefe lee `HealthFraction` mientras existe un `BossController` vivo y se oculta cuando no
  hay jefe.
- Opcional: resaltar la barra mientras `Vulnerable` es `true`.

## 3. Lo que B deja hecho

- `Warden.prefab` con su corona, placas, núcleo, colliders, puntos de salida, salud, sonidos y efectos ya
  conectados. A solo lo asigna en el Inspector del `RunController` (o donde decida).
- Escena de prueba `Assets/Scenes/LabBoss.unity`, fuera de la compilación.
- Corrección del brillo de los materiales. El commit `dd27ef3` guardó los materiales de enemigo sin
  `_EMISSION`, pero la causa era de B: el builder los marcaba como no emisivos y la validación de materiales de
  URP apagaba la emisión al abrir el editor (sin destellos de impacto, ojos ni brillos). B lo corrige en
  `BuilderKit` y regenera los materiales de F2, F3 y F4. A no tiene que hacer nada.

## 4. Checklist de integración (A, en Unity)

- [ ] El `RunController` tiene una referencia al prefab `Warden` y lo instancia según §1.1–§1.3.
- [ ] `Defeated` lleva al panel de victoria; el HUD muestra la salud del jefe (§2).
- [ ] Entrar a la arena por el recorrido y por la tecla 3 da el mismo combate, sin restos de oleadas.
- [ ] Morir contra el jefe con vidas devuelve al checkpoint 2 y, al volver, el jefe tiene la salud completa.
- [ ] Gastar la última vida contra el jefe muestra la derrota; reintentar empieza desde cero.
- [ ] Esc desde el combate vuelve al menú sin dejar el jefe ni sus disparos.
- [ ] Consola sin errores.

## 5. Prompt para A (Codex)

> Lee `docs/superpowers/specs/2026-12-13-f4-contrato-a-b.md` y `ROADMAP.md` (Fase 4). Implementa la parte A
> de la fase 4 cumpliendo el contrato.
> - Amplía `RunController` con menú, juego, jefe, transición, victoria, derrota y créditos, y crea `GameUI`.
> - Instancia `Assets/Prefabs/Boss/Warden.prefab` al entrar en la arena (recorrido o salto 3), como hijo de
>   `tempRoot`, y llama a `Setup(player, tempRoot)`. Muestra la victoria con `BossController.Defeated` y la
>   salud del jefe con `HealthFraction` (§1, §2).
> - No modifiques `Assets/Scripts/Boss/*`, `Assets/Prefabs/Boss/*`, `Assets/Scripts/Enemies/*`,
>   `Assets/Scripts/Level/*`, `Assets/Scripts/Pickups/*` ni sus prefabs. Si necesitas algo de B, escríbelo
>   como petición.
> - No edites YAML de escenas ni prefabs. Detalla las conexiones del Editor y las pruebas del §4.
