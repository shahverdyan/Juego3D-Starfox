# Fase 5 · Parte B · Respuesta audiovisual compartida

Fecha: 2026-12-13 · Base: `main` @ `754a835` · Rama: `codex/f5-feedback` · Meta: miércoles 16

## Intención

El apartado «Interactividad y arte» del enunciado vale 4 puntos y penaliza que una entidad desaparezca o
reaccione sin respuesta. En la fase 5 no se añaden mecánicas. Todo lo que B mantiene (enemigos, premios,
obstáculos, checkpoints y jefe) tiene que responder con partícula y sonido a cada interacción con el jugador.
La revisión del código de B encontró cinco huecos.

| Hueco | Situación actual |
|---|---|
| Choque con roca, pilar o compuerta | Solo `PlayerHealth.TakeDamage`. Las chispas y el golpe los pone la nave (`FlightFeedback`, A). El obstáculo no muestra pulso en el punto de contacto ni suena. |
| Impacto en enemigo | Destello y sacudida (`EnemyHitReaction`) y chispa del láser (A), pero ningún sonido. |
| Muerte de enemigo | `EnemyHealth` instancia `Combat/TargetBreak.prefab` (A, F2). Su `AudioSource` no tiene clip, así que la explosión es muda. |
| Embestida o contacto de un enemigo | Hace daño y el enemigo sigue sin ninguna respuesta propia. |
| Lógica repetida | Hay un `ImpactFeedback` solo para el jefe y `EnemyHitReaction` anuncia que se unificará en F5. |

> **Corrección durante la implementación (2026-12-13).** Dos huecos de la tabla eran falsos. En Unity 6 el
> clip de un `AudioSource` se guarda en `m_Resource`, no en `m_audioClip`, y la revisión inicial solo miró el
> segundo campo. `TargetBreak` ya reproduce `Breakup.wav` al morir un enemigo, y cada impacto del láser crea
> `PulseHit`, que reproduce `PulseImpact.wav`. Por eso se descartan `EnemyBreak` y `EnemyExplode.wav`, y los
> enemigos siguen con `TargetBreak`. Se mantiene el tic `EnemyHit`, a volumen bajo, porque es lo único que
> distingue un impacto que daña a un enemigo de un disparo que da en una roca.

## Objetivos, no objetivos y antiobjetivos

- **Objetivos.** Cerrar los cinco huecos con un único componente ligero, `ImpactFeedback`. Mantener
  deterministas los sonidos y prefabs generados. Repasar la mezcla y los materiales de B. Dejar escrita la
  prueba completa en otra máquina.
- **No objetivos.** Las respuestas de la nave, el HUD, la cámara, los menús y la build son de A. No hay
  mecánicas, enemigos ni patrones del jefe nuevos.
- **Antiobjetivos.** Un gestor global de efectos o audio (el ROADMAP lo descarta), sacudidas que desplacen la
  puntería, efectos que tapen la retícula y cambios de comportamiento o de daño en lo que ya pasó las pruebas
  de F2 a F4.

## Enfoques considerados

1. **`ImpactFeedback` compartido y ligero (elegido por el usuario).** Un componente que reproduce un efecto y
   un sonido en un punto. Se dispara solo con los impactos de `EnemyHealth` y lo llaman a mano los obstáculos
   y los contactos de enemigos. `EnemyHitReaction` conserva el destello y la sacudida. Una sola pieza
   probada, que se monta con los builders existentes.
2. **Parches en cada script.** Algo más rápido, pero la misma lógica quedaría repetida cinco veces, justo lo
   que el ROADMAP pide extraer.
3. **Gestor global.** Descartado por el ROADMAP.

## Diseño

### `ImpactFeedback` (se mueve y se generaliza)

`Assets/Scripts/Boss/ImpactFeedback.cs` pasa a `Assets/Scripts/Feedback/ImpactFeedback.cs` con `git mv` del
`.meta`, así que el GUID se mantiene y el `Warden` no pierde la referencia.

```csharp
public class ImpactFeedback : MonoBehaviour
{
    [SerializeField] ParticleSystem effect;      // opcional, se instancia fuera de la jerarquía
    [SerializeField] AudioSource voice;          // opcional; sin ella, PlayClipAtPoint
    [SerializeField] AudioClip clip;
    [SerializeField] Vector2 pitch = new(0.95f, 1.1f);
    [SerializeField, Range(0f, 1f)] float volume = 1f;
    [SerializeField, Min(0f)] float minInterval = 0.05f;

    public int Hits { get; }                     // respuestas reproducidas (se usa en tests)
    public void Play(Vector3 point);             // efecto + sonido, como mucho una vez por minInterval
}
```

- Se quita `[RequireComponent(typeof(EnemyHealth))]`. En `Awake`, si hay un `EnemyHealth` en el mismo
  objeto, se suscribe a `Hit` como ahora. Si no lo hay, solo responde a `Play`.
- Con `minInterval` (0,05 s), una bomba que alcanza varias veces la misma pieza o un contacto en el mismo
  paso no apilan sonidos.
- El núcleo del jefe sigue funcionando igual: mismos campos, mismo comportamiento con `minInterval` = 0 y
  mismos tests.

### Dónde se monta

| Entidad | Disparo | Efecto | Sonido |
|---|---|---|---|
| Scout, Charger y Sentry | Automático con `EnemyHealth.Hit` | Ninguno (la chispa del láser es de A) | `EnemyHit.wav`, golpe metálico corto, en el `AudioSource` del enemigo |
| Contacto de cualquier enemigo con la nave | `EnemyBehaviour.OnTriggerEnter` cuando `TakeDamage` devuelve `true` | `HazardSpark` | `HazardHit.wav` |
| `RockHazard` (rocas 6, 7 y 11) | `OnTriggerEnter` cuando `TakeDamage` devuelve `true` | `HazardSpark` en el punto de contacto | `HazardHit.wav` (golpe grave con ruido) con `PlayClipAtPoint` |
| `SolidHazard` (compuertas y pilares) | `Touch` cuando `TakeDamage` devuelve `true` | `HazardSpark` | `HazardHit.wav` |
| Muerte de enemigo | `EnemyHealth.destructionEffect` | `EnemyBreak.prefab`, las partículas de `TargetBreak` | `EnemyExplode.wav` con `playOnAwake` en el propio efecto |
| Núcleo del jefe | Como ahora | `CoreSpark` | `CoreHit.wav` |

`EnemyBehaviour` llama a un `ImpactFeedback` distinto para el contacto (campo `contactFeedback`, en un hijo
`ContactFeedback`), porque el del raíz ya responde a los disparos que recibe con otro sonido.

Cuando el giro evita el daño, `TakeDamage` devuelve `false` y los obstáculos no responden. El sonido de
desvío de la nave se le pide a A (ver Peticiones).

### Recursos nuevos (generados y deterministas)

- **Sonidos con `ToneSynth`.** `Assets/Audio/Enemies/EnemyHit.wav` (0,08 s, 700 → 350 Hz con algo de ruido),
  `EnemyExplode.wav` (0,7 s, 200 → 50 Hz con mucho ruido) y `Assets/Audio/Level/HazardHit.wav` (0,2 s,
  180 → 70 Hz con ruido). Se generan en `ToneSynth.WriteAll` y `LevelSounds.WriteAll`.
- **`Assets/Prefabs/Enemies/EnemyBreak.prefab`.** Lo crea `Phase2BBuilder` copiando las partículas de
  `TargetBreak` (sin modificarlo) y añadiendo el clip con `playOnAwake`, `spatialBlend` 0,6 y volumen 0,8. El
  sistema dura 1,3 s y se destruye solo, así que el clip de 0,7 s suena entero.
- **`Assets/Prefabs/Level/HazardSpark.prefab`.** Lo crea `Phase3BBuilder`. Un destello amarillo que crece y se
  apaga en 0,15 s (el pulso) y de 12 a 18 chispas cortas con `IonSpark.mat`. Su tamaño en pantalla es pequeño
  para no tapar la retícula.

### Builders

- `Phase2BBuilder`: `EnemyBreak`, `ImpactFeedback` en el raíz de los tres enemigos y el hijo
  `ContactFeedback`.
- `Phase3BBuilder`: `HazardSpark`, `ImpactFeedback` en compuertas y pilares y, mediante
  `PrefabUtility.LoadPrefabContents` (API del Editor, sin editar YAML), en `RockHazard6/7/11`. Este paso va
  antes de construir los bloques. Los bloques contienen instancias de esos prefabs, así que heredan el cambio.
- `Phase4BBuilder`: solo la ruta nueva del script, sin cambios en el jefe.
- Reconstruir dos veces deja los archivos idénticos, como en F2 a F4.

### Mezcla y arte (revisión, sin código nuevo salvo valores)

- Volúmenes de partida: avisos 0,8, disparos enemigos 0,55, impacto en enemigo 0,5, golpe de obstáculo 0,7 y
  explosión 0,8. Se ajustan por oído en la prueba jugable y el builder fija los valores finales.
- Comprobar en `LabBlocks` y `LabBoss` que las siluetas se distinguen sin color y que cian, naranja y amarillo
  mantienen su significado (cian para el jugador y la ruta, naranja para las amenazas, amarillo para los
  sólidos).

### Pruebas

- **EditMode, nuevas.**
  - `ImpactFeedback`: `Play` instancia el efecto y cuenta un impacto; `minInterval` agrupa las llamadas
    seguidas; se suscribe solo cuando hay `EnemyHealth`; funciona sin `voice`.
  - Obstáculos: un golpe con daño suma `Hits` y un golpe estando protegido no.
  - Enemigos: el contacto con daño responde una vez.
  - Builders: cada enemigo tiene su `ImpactFeedback` con clip y el hijo de contacto; `EnemyBreak` tiene clip y
    `playOnAwake`; compuertas, pilares y las tres rocas tienen `ImpactFeedback` con `HazardSpark`.
- **EditMode, existentes.** Toda la suite tiene que seguir pasando (147 tests en F4 B).
- **Jugable (usuario, Editor).** `LabBlocks`: chocar con roca, pilar y compuerta, con y sin giro; destruir los
  tres enemigos; dejarse embestir. `LabBoss`: sin regresiones.
- **Otra máquina (B, sobre la build de A).** Derrota, victoria, reintento, créditos, Esc, saltos 0–3 y dos
  partidas seguidas. Se apunta qué se probó y qué falló.

## Peticiones a A (contrato breve de F5)

1. Sonido de desvío en `FlightFeedback` cuando un golpe llega durante el giro (el ROADMAP lo pide en game
   feel). B puede generar el clip si A lo quiere.
2. Aviso: B añade a `RockHazard.cs` un campo opcional `feedback` y una llamada tras el daño, y añade el
   componente a los prefabs `RockHazard6/7/11` desde el builder. No cambia el daño ni la interfaz.
3. `TargetBreak` sigue mudo para lo que A use con él (las dianas de práctica). B ya no lo usa.

## Lo que queda a criterio del constructor

- Los parámetros exactos de las partículas de `HazardSpark` y de la forma de onda de los tres sonidos.
- Si `ContactFeedback` es un hijo o un segundo componente referenciado. Se recomienda el hijo, para que
  `GetComponent` no se confunda.
