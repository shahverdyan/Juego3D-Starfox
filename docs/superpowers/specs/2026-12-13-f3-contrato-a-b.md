# Fase 3 · Contrato A ↔ B

Fecha: 2026-12-13 · Base: `main` @ `ff326cf` · Rama de B: `codex/f3-contenido` · Diseño de B: [2026-12-13-f3b-contenido-design.md](2026-12-13-f3b-contenido-design.md)

Este documento fija cómo encajan el código de A (recorrido fijo, `RunController` y nave) y el de B (bloques,
premios y checkpoints) en la fase 3 del [ROADMAP](../../../ROADMAP.md). Las firmas son exactas: no se pueden
renombrar sin avisar a la otra persona.

## 0. Reglas generales

1. No editar YAML de escenas ni prefabs a mano. Las escenas y prefabs se modifican desde Unity.
2. A guarda `SampleScene.unity`, `ProjectSettings/*`, `InputSystem_Actions` y los scripts de la nave. B
   guarda `Assets/Scripts/Pickups/*`, `Assets/Scripts/Level/*`, `Assets/Scripts/Enemies/*`,
   `Assets/Prefabs/{Pickups,Level,Enemies}/*` y `Assets/Editor/Phase*Builder.cs`.
3. Cada asset se versiona junto con su `.meta`.
4. Orden de publicación:
   1. B publica los scripts compartidos de este contrato;
   2. B publica los prefabs;
   3. A conecta la escena.

## 1. Lo que A añade a la nave

B publica este archivo. A no lo modifica.

```csharp
// Assets/Scripts/Pickups/PickupReceivers.cs  (B)
public interface IShieldReceiver { bool Restore(int amount); }
public interface ILaserReceiver  { bool UpgradeLaser(); }
```

A los implementa:

```csharp
// Assets/Scripts/PlayerHealth.cs  (A)
public class PlayerHealth : MonoBehaviour, IShieldReceiver
{
    public bool Restore(int amount) { /* ... */ }
}

// Assets/Scripts/PlayerWeapons.cs  (A)
public class PlayerWeapons : MonoBehaviour, ILaserReceiver
{
    public int LaserLevel { get; }      // 1 = simple, 2 = doble
    public bool UpgradeLaser() { /* ... */ }
}
```

Reglas que el código de A ha de cumplir:

1. `Restore(amount)`:
   - suma `amount` a `Shield` sin pasar de `MaxShield` y devuelve `true` si el escudo subió;
   - devuelve `false` y no cambia nada si `amount <= 0`, si `Destroyed` o si el escudo ya está lleno;
   - no activa `Protected` ni lanza `Hit`.
   - la barra de escudo del HUD (`FlightFeedback`) refleja el nuevo valor. Hoy solo se refresca al recibir
     `Hit`, así que A añade un evento o una llamada para que se actualice también al curar.
2. `UpgradeLaser()`:
   - pasa `LaserLevel` de 1 a 2 y devuelve `true`;
   - con nivel 2 o con la nave destruida, devuelve `false` y no cambia nada.
3. Con `LaserLevel == 2`, `FireLaser` dispara dos trazos paralelos desde dos bocas separadas lateralmente.
   Cada trazo hace su propio raycast y aplica `laserDamage` por separado.
4. Al reaparecer o reiniciar:
   - el escudo vuelve a `MaxShield`;
   - las bombas vuelven a `startingBombs`;
   - `LaserLevel` vuelve a 1.

   Hoy `Shield` y `Bombs` solo se inicializan en `Awake` y `Died` se lanza una vez. A decide si reaparecer
   reutiliza la nave con un método de reinicio o la vuelve a instanciar. Los premios de B solo usan los
   métodos de §1 y `PlayerWeapons.AddBomb()`.
5. `PlayerWeapons.AddBomb()` se mantiene tal como está (ya existe).
6. El láser de A ya excluye la capa `Pickup` (`hitLayers`). Mantenerlo así.

Hasta que A implemente §1, los premios de escudo y láser se recogen con su animación y su sonido, pero no
tienen efecto. No dan error.

## 2. Bloques de nivel (B → A)

```csharp
// Assets/Scripts/Level/LevelBlock.cs  (B)
public class LevelBlock : MonoBehaviour
{
    public const float Length = 150f;
    public void Setup(PlayerHealth player, Transform tempRoot, bool mirror);
}
```

Prefabs en `Assets/Prefabs/Level/`: `BlockRocks`, `BlockDrones`, `BlockGate` y `BlockCharge`.

1. Un bloque mide 150 u en Z y empieza en su Z local 0. A lo instancia con rotación identidad en
   `(0, 0, salida + i * 150)`.
2. A llama a `Setup` una sola vez, justo después de `Instantiate`:
   - `player` es la nave viva;
   - `tempRoot` es la raíz de instancias temporales del `RunController`;
   - `mirror` refleja X.
3. El bloque lanza sus oleadas por sí mismo cuando el jugador se acerca. A no lanza oleadas ni llama a
   `RockHazard.Track` en los bloques.
4. Todo lo temporal que crea un bloque cuelga de `tempRoot`: enemigos, sus disparos (`shotParent`) y los
   premios que sueltan. Para reconstruir, A destruye los bloques y todos los hijos de `tempRoot`. No queda nada
   más vivo.
5. **Los bloques son de un solo uso.** `Setup` solo actúa la primera vez. Las oleadas disparadas no vuelven a
   salir. Las rocas y vigas ya pasadas quedan contraídas (sin collider útil). Todo lo que sigue al jugador
   apunta al jugador que se pasó a `Setup`. Por eso **toda reaparición y todo salto 0–3** tienen que:
   1. destruir los bloques actuales y vaciar `tempRoot`;
   2. volver a instanciar los bloques **desde el prefab**, nunca clonando un bloque ya preparado, porque se
      reflejaría dos veces;
   3. llamar a `Setup` con el jugador vivo.

   Da igual que A reutilice la nave o la vuelva a crear. Reaparecer sin reconstruir deja un nivel vacío y
   compuertas invisibles, y no da ningún error.
6. Destruir un bloque desde fuera es seguro en cualquier momento. Los enemigos ya lanzados se limpian solos
   cuando quedan atrás.
7. Destruir un bloque cuando su final queda más de 10 u por detrás de la cámara es tarea de A (lo que ahora
   hace `TileDestroy`).
8. El bloque contiene todo el corredor de sus 150 u: rocas, compuertas, balizas y decorado. El recorrido
   fijo **no** coloca `Tile1–4` ni otras rocas al azar en los bloques.
9. Los primeros 20 u de cada bloque son seguros. Reaparecer o saltar a un inicio de bloque da 2 s sin peligro.
10. Composición sugerida (`'` = `mirror: true`). A decide la definitiva:

   | Sector | Bloques (6 / 6 / 4) |
   |---|---|
   | S1 · cinturón | Rocks, Drones, Rocks', Drones', Rocks, Drones' |
   | S2 · refinería | Gate, Drones, Gate', Rocks, Gate, Drones' |
   | S3 · pinzas | Charge, Gate', Charge', Rocks |

   Con salida en Z = 0, S2 empieza en 900, S3 en 1800 y la arena en 2400. Cuadra con la tabla de saltos del
   ROADMAP.

## 3. Checkpoints (B → A)

```csharp
// Assets/Scripts/Level/CheckpointArch.cs  (B)
public class CheckpointArch : MonoBehaviour
{
    public int Index { get; }
    public event System.Action<int> Crossed;
    public void Configure(int index);   // 1 o 2
}
```

Prefab: `Assets/Prefabs/Level/CheckpointArch.prefab`.

1. A instancia el arco dos veces, en Z = salida + 900 y salida + 1800, con X = Y = 0, y llama a
   `Configure(1)` y `Configure(2)`.
2. `Crossed(index)` se lanza una sola vez por instancia, cuando el Rigidbody del jugador vivo entra en el
   trigger. A se suscribe y guarda ese checkpoint como el último válido.
3. El arco ya trae su respuesta (luz, onda y tono). Si A quiere un aviso en el HUD, puede usar el mismo evento.
4. Los arcos no dañan. Sus pilares quedan fuera del espacio de vuelo.
5. Al reconstruir (§2.5), A puede destruir y volver a crear los arcos o conservarlos. Un arco ya cruzado no
   vuelve a avisar.

## 4. Enemigos y premios (información)

- B añade `EnemyBehaviour.SetShotParent(Transform)` en esta fase. La petición 3 de F2 la cubre el bloque, que la llama
  con `tempRoot`. A no tiene que hacer nada.
- Las oleadas fijas sustituyen a `CombatWave`. A desactiva o retira `CombatWave` de `SampleScene` al conectar
  el recorrido fijo.
- Los premios usan la capa `Pickup` y un `SphereCollider` trigger, y detectan al jugador por su Rigidbody, como
  `RockHazard`.

## 5. Checklist de integración (A, en Unity)

- [ ] `PlayerHealth` implementa `IShieldReceiver` y `PlayerWeapons` implementa `ILaserReceiver`, según §1.
- [ ] El recorrido fijo instancia los bloques de §2.10 y llama a `Setup`.
- [ ] Hay dos `CheckpointArch` configurados y suscritos.
- [ ] La reconstrucción vacía `tempRoot`.
- [ ] Recoger `SupplyRing` sube el escudo 30 sin pasar de 100. Recoger `LaserUpgrade` produce dos trazos, y
      al morir vuelve a uno. `BombCell` respeta el máximo de 5.
- [ ] Morir, reaparecer y saltar 2 → 0 → 3 → 1 no deja enemigos, disparos ni premios duplicados.
- [ ] Consola sin errores.

## 6. Prompt para A (Codex)

> Lee `docs/superpowers/specs/2026-12-13-f3-contrato-a-b.md` y `ROADMAP.md` (Fase 3). Implementa la parte A
> de la fase 3 cumpliendo el contrato.
> - En la nave, implementa `IShieldReceiver` y `ILaserReceiver` en `PlayerHealth` y `PlayerWeapons`, con el
>   láser doble y su pérdida al morir (§1).
> - Convierte `TileCreator`/`TileDestroy` en un recorrido fijo de bloques `LevelBlock` (§2).
> - Crea `RunController` con 3 vidas, transición, reaparición en el último checkpoint (§3) y saltos 0–3.
> - No modifiques `Assets/Scripts/Pickups/*`, `Assets/Scripts/Level/*` ni `Assets/Scripts/Enemies/*`, ni sus
>   prefabs. Si necesitas un cambio en ellos, escríbelo como petición a B.
> - No edites YAML de escenas ni prefabs. Detalla las conexiones del Editor y las pruebas del §5.
