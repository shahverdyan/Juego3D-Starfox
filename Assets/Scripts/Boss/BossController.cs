using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The Warden: enters, then loops warning → attack (fan / burst, alternating; both in fury) → plates open → core exposed →
// plates close → rest, until its core dies. Then the meltdown: blasts tear the crown off arm by arm, everything is
// drawn into the core, one final blast, and one Defeated event.
// A instantiates it at the arena and calls Setup once (contract: docs/superpowers/specs/2026-12-13-f4-contrato-a-b.md).
// The cycle runs on a plain timer in Tick (no coroutines), so destruction or a dead player cut it cleanly
// and EditMode tests can drive it by hand.
[DisallowMultipleComponent]
public class BossController : MonoBehaviour
{
    public enum State { Waiting, Entering, Warning, Attacking, Opening, Exposed, Closing, Resting, Dying, Defeated }

    [Header("Parts")]
    [SerializeField] EnemyHealth core;
    [SerializeField] Collider coreCollider;
    [Tooltip("Left plate first. They slide outwards in X to expose the core.")]
    [SerializeField] Transform[] plates = new Transform[0];
    [SerializeField] Transform crown;
    [SerializeField] Transform visual;
    [SerializeField] EnemyTelegraph telegraph;
    [SerializeField] Transform[] muzzles = new Transform[0];
    [SerializeField] EnemyShot shotPrefab;

    [Header("Audio and effects")]
    [SerializeField] AudioSource voice;
    [SerializeField] AudioClip enterClip;
    [SerializeField] AudioClip openClip;
    [SerializeField] AudioClip shotClip;
    [SerializeField] AudioClip explodeClip;
    [SerializeField] AudioClip furyClip;
    [SerializeField] ParticleSystem explosionEffect;
    [Tooltip("Takes the place of the destroyed core until the final blast.")]
    [SerializeField] GameObject overloadEffect;
    [SerializeField] ParticleSystem finalEffect;
    [Tooltip("Spawned at a muzzle when it fires; at most once per muzzle per volley.")]
    [SerializeField] ParticleSystem muzzleFlash;

    [Header("Entry")]
    [SerializeField] float entryFrom = 140f;
    [SerializeField] float holdZ = 26f;
    [SerializeField, Min(0.1f)] float entryTime = 4f;

    [Header("Cycle")]
    [SerializeField, Min(0.1f)] float warnTime = 0.9f;
    [SerializeField, Min(0.05f)] float plateTime = 0.3f;
    [SerializeField, Min(0f)] float plateTravel = 1.6f;
    [SerializeField, Min(0.5f)] float exposedTime = 2.5f;
    [SerializeField, Min(0f)] float restTime = 0.4f;
    [SerializeField, Min(0f)] float attackRecovery = 0.3f;
    [SerializeField, Range(0f, 1f)] float furyAt = 0.5f;
    [Tooltip("Attacks, each with its warning, before the core opens in fury. One when calm.")]
    [SerializeField, Min(1)] int furyAttacks = 2;
    [Tooltip("Fury recolours the core's resting glow and the crown lights.")]
    // Saturated, moderate intensities: a strong orange and a strong red both bloom to white.
    [SerializeField, ColorUsage(false, true)] Color furyCoreColor = new Color(1f, 0.05f, 0.03f) * 2.2f;
    [SerializeField, ColorUsage(false, true)] Color furyTipColor = new Color(1f, 0.05f, 0.03f) * 2f;
    [SerializeField, ColorUsage(false, true)] Color furyWarnColor = new Color(1f, 0.05f, 0.03f) * 8f;
    [Tooltip("Trim (crown stripes, rim) repainted red in fury.")]
    [SerializeField] Renderer[] furyRenderers = new Renderer[0];
    [SerializeField] Color furyTrimColor = new Color(0.85f, 0.08f, 0.05f);
    [SerializeField, ColorUsage(false, true)] Color furyTrimGlow = new Color(1f, 0.05f, 0.03f) * 1.2f;
    [SerializeField, Min(1f)] float furySpin = 1.8f;
    [Tooltip("The core's resting glow is multiplied by this while it is exposed.")]
    [SerializeField, Min(1f)] float exposedGlow = 1.8f;

    [Header("Fan")]
    [SerializeField, Min(0.05f)] float fanGap = 0.45f;
    [SerializeField, Min(1f)] float fanSpeed = 22f;
    [SerializeField, Min(1)] int fanDamage = 15;

    [Header("Burst")]
    [SerializeField, Min(0.02f)] float burstGap = 0.16f;
    [SerializeField, Min(1f)] float burstSpeed = 28f;
    [SerializeField, Min(1)] int burstDamage = 10;

    [Header("Pressure fire (while the core is exposed: keep moving while aiming)")]
    [SerializeField, Min(0f)] float pressureDelay = 0.3f;
    [SerializeField, Min(0.05f)] float pressureGap = 0.5f;
    [SerializeField, Min(0.05f)] float furyPressureGap = 0.35f;
    [SerializeField, Min(1f)] float pressureSpeed = 24f;
    [SerializeField, Min(1)] int pressureDamage = 10;

    [Header("Destruction")]
    [SerializeField, Min(0.1f)] float dyingTime = 2f;
    [Tooltip("Seconds between the final blast and Defeated, so the blast is seen and heard before A reacts.")]
    [SerializeField, Min(0f)] float victoryDelay = 1.5f;
    [SerializeField, Min(1)] int explosions = 4;
    [Tooltip("Crown arms in the order of the lights. Each blast tears one off.")]
    [SerializeField] Transform[] arms = new Transform[0];
    [SerializeField, Min(0f)] float protectTime = 4f;

    [Header("Crown")]
    [SerializeField] float idleSpin = 20f;
    [SerializeField] float alertSpin = 120f;

    public State Current { get; private set; } = State.Waiting;
    public bool Vulnerable => Current == State.Exposed;
    public bool Fury => !coreDead && HealthFraction <= furyAt;
    public int ShotsFired { get; private set; }
    public float HealthFraction =>
        coreDead ? 0f : initialHealth <= 0 ? 1f : !core ? 0f : (float)core.Health / initialHealth;

    public event Action Defeated;
    public event Action<State> StateChanged;

    PlayerHealth player;
    Transform tempRoot;
    Vector3 spawn;
    Vector3[] plateRest = new Vector3[0];
    EnemyHitReaction coreReaction;
    Color calmCore;
    float timer, warnDuration, clock;
    float[] lastFlash = new float[0];
    GameObject overload;
    int initialHealth, attacksDone, fired, total, gapStart, gapDirection, nextMuzzle, blasts, pressureFired;
    bool coreDead, nextIsFan = true, fan, furyShown, finalBlast;


    bool PlayerDown => !player || player.Destroyed;

    public void Setup(PlayerHealth player, Transform tempRoot)
    {
        if (Current != State.Waiting) return;
        this.player = player;
        this.tempRoot = tempRoot;
        spawn = transform.position;
        // 0 if the core has not woken yet (inactive parent): read again on the first Tick.
        initialHealth = core ? core.Health : 0;
        coreReaction = core ? core.GetComponent<EnemyHitReaction>() : null;
        calmCore = coreReaction ? coreReaction.RestColor : Color.black;
        if (core) core.Died += OnCoreDied;
        if (coreCollider) coreCollider.enabled = false;

        lastFlash = new float[muzzles.Length];
        for (int i = 0; i < lastFlash.Length; i++) lastFlash[i] = float.NegativeInfinity;
        plateRest = new Vector3[plates.Length];
        for (int i = 0; i < plates.Length; i++) plateRest[i] = plates[i].localPosition;

        transform.position = spawn + Vector3.forward * entryFrom;
        Play(enterClip);
        Enter(State.Entering);
    }

    void Update() => Tick(Time.deltaTime);

    void OnDestroy()
    {
        if (core) core.Died -= OnCoreDied;
    }

    public void Tick(float dt)
    {
        if (Current == State.Waiting || Current == State.Defeated) return;
        if (initialHealth <= 0 && core) initialHealth = core.Health;
        timer += dt;
        clock += dt;
        Spin(dt);
        if (!furyShown && Fury) ShowFury();

        switch (Current)
        {
            case State.Entering:
                float k = Mathf.Clamp01(timer / entryTime);
                transform.position = spawn + Vector3.forward * Mathf.Lerp(entryFrom, holdZ, Mathf.SmoothStep(0f, 1f, k));
                if (k >= 1f)
                {
                    if (PlayerDown) Enter(State.Resting);
                    else BeginWarning();
                }
                break;
            case State.Warning:
                if (PlayerDown) Pause();
                else if (timer >= warnDuration) BeginAttack();
                break;
            case State.Attacking:
                Attack();
                break;
            case State.Opening:
                SetPlates(timer / plateTime);
                if (timer >= plateTime)
                {
                    if (coreCollider) coreCollider.enabled = true;
                    pressureFired = 0;
                    Enter(State.Exposed);
                    CoreGlow();
                }
                break;
            case State.Exposed:
                PressureFire();
                if (timer >= exposedTime)
                {
                    if (coreCollider) coreCollider.enabled = false;
                    Enter(State.Closing);
                    CoreGlow();
                }
                break;
            case State.Closing:
                SetPlates(1f - timer / plateTime);
                if (timer >= plateTime) Enter(State.Resting);
                break;
            case State.Resting:
                if (!PlayerDown && timer >= restTime) BeginWarning();
                break;
            case State.Dying:
                Die(dt);
                break;
        }
    }

    public void OnCoreDied()
    {
        if (!this) return; // destroyed from outside while the core was still alive
        if (Current == State.Dying || Current == State.Defeated) return;
        coreDead = true;
        if (telegraph) telegraph.Stop();
        if (coreCollider) coreCollider.enabled = false;
        if (player) player.Protect(protectTime);
        blasts = 0;
        finalBlast = false;
        if (overloadEffect) overload = Instantiate(overloadEffect, transform.position, Quaternion.identity, transform);
        Enter(State.Dying);
    }

    void Enter(State next)
    {
        Current = next;
        timer = 0f;
        StateChanged?.Invoke(next);
    }

    void ShowFury()
    {
        furyShown = true;
        CoreGlow();
        if (telegraph) telegraph.SetPalette(furyTipColor, furyWarnColor);
        MaterialPropertyBlock block = null;
        Emission.Paint(furyRenderers, furyTrimGlow, ref block, furyTrimColor);
        Play(furyClip);
    }

    // Resting glow of the core: calm or fury colour, brighter while exposed.
    void CoreGlow()
    {
        if (!coreReaction) return;
        Color baseGlow = furyShown ? furyCoreColor : calmCore;
        coreReaction.RestColor = Current == State.Exposed ? baseGlow * exposedGlow : baseGlow;
    }

    void BeginWarning()
    {
        warnDuration = BossPattern.WarnTime(warnTime, Fury);
        if (telegraph) telegraph.Warn(warnDuration);
        Enter(State.Warning);
    }

    void Pause()
    {
        if (telegraph) telegraph.Stop();
        attacksDone = 0;
        Enter(State.Resting);
    }

    void BeginAttack()
    {
        fan = nextIsFan;
        nextIsFan = !nextIsFan;
        total = fan ? BossPattern.FanVolleys(Fury) : BossPattern.BurstShots(Fury);
        fired = 0;
        float playerX = player.transform.position.x;
        gapStart = BossPattern.FirstGapStart(playerX);
        gapDirection = playerX >= 0f ? -1 : 1;
        Enter(State.Attacking);
        Attack();
    }

    void Attack()
    {
        if (PlayerDown)
        {
            Pause();
            return;
        }

        float interval = fan ? fanGap : burstGap;
        // At most one shot or volley per frame: after a hitch they still arrive spaced.
        if (fired < total && timer >= fired * interval - 1e-4f)
        {
            if (fan) FireVolley();
            else FireAtPlayer();
            fired++;
        }
        if (fired >= total && timer >= (total - 1) * interval + attackRecovery)
        {
            if (++attacksDone < (Fury ? furyAttacks : 1))
            {
                BeginWarning();
                return;
            }
            attacksDone = 0;
            Play(openClip);
            Enter(State.Opening);
        }
    }

    void FireVolley()
    {
        Vector2 centre = transform.position;
        var targets = new List<Vector2>();
        foreach (float row in BossPattern.RowsY)
            for (int slot = 0; slot < BossPattern.Slots; slot++)
                if (!BossPattern.InGap(slot, gapStart)) targets.Add(new Vector2(BossPattern.SlotX(slot), row));

        int[] lights = BossPattern.ShareLights(targets.Select(t => t - centre).ToArray(),
            muzzles.Select(m => (Vector2)m.position - centre).ToArray());
        for (int i = 0; i < targets.Count; i++)
        {
            Vector3 target = new Vector3(targets[i].x, targets[i].y, player.transform.position.z);
            Fire(muzzles.Length > 0 ? muzzles[lights[i]] : transform, target, fanSpeed, fanDamage);
        }
        gapStart = BossPattern.NextGapStart(gapStart, ref gapDirection);
        Play(shotClip);
    }

    void FireAtPlayer() => FireAtPlayer(burstSpeed, burstDamage);

    void FireAtPlayer(float speed, int damage)
    {
        Transform muzzle = muzzles.Length > 0 ? muzzles[nextMuzzle++ % muzzles.Length] : transform;
        Fire(muzzle, player.transform.position, speed, damage);
        Play(shotClip);
    }

    // Single aimed shots while the core is open, so the player cannot stand still and aim.
    void PressureFire()
    {
        if (PlayerDown) return;
        float gap = Fury ? furyPressureGap : pressureGap;
        if (timer >= pressureDelay + pressureFired * gap - 1e-4f && pressureDelay + pressureFired * gap < exposedTime)
        {
            FireAtPlayer(pressureSpeed, pressureDamage);
            pressureFired++;
        }
    }

    void Fire(Transform muzzle, Vector3 target, float speed, int damage)
    {
        EnemyShot shot = Instantiate(shotPrefab, muzzle.position, Quaternion.identity, tempRoot);
        shot.Launch(target - muzzle.position, speed, damage);
        ShotsFired++;
        Flash(muzzle);
    }

    void Flash(Transform muzzle)
    {
        int index = Array.IndexOf(muzzles, muzzle);
        if (!muzzleFlash || index < 0 || clock - lastFlash[index] < 0.05f) return;
        lastFlash[index] = clock;
        Instantiate(muzzleFlash, muzzle.position, Quaternion.identity, tempRoot);
    }

    void SetPlates(float k)
    {
        float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k));
        for (int i = 0; i < plates.Length; i++)
        {
            if (!plates[i]) continue;
            float side = plateRest[i].x < 0f ? -1f : 1f;
            plates[i].localPosition = plateRest[i] + Vector3.right * (side * plateTravel * open);
        }
    }

    void Spin(float dt)
    {
        if (!crown || Current == State.Dying) return;
        bool alert = Current == State.Entering || Current == State.Warning || Current == State.Attacking;
        float spin = (alert ? alertSpin : idleSpin) * (furyShown ? furySpin : 1f);
        crown.Rotate(0f, 0f, spin * dt, Space.Self);
    }

    void Die(float dt)
    {
        // Plates tumble away while the crown is torn off arm by arm.
        for (int i = 0; i < plates.Length; i++)
        {
            if (!plates[i]) continue;
            float side = plateRest[i].x < 0f ? -1f : 1f;
            plates[i].localPosition += new Vector3(side * 3f, 1.5f, 1f) * dt;
            plates[i].Rotate(140f * dt, 0f, side * 220f * dt, Space.Self);
        }

        while (blasts < explosions && timer >= BossPattern.BlastTime(blasts, explosions) * dyingTime)
        {
            int light = BossPattern.BlastLight(blasts, muzzles.Length);
            Vector3 point = light < muzzles.Length && muzzles[light] ? muzzles[light].position : transform.position;
            Blast(explosionEffect, point);
            voice.PlayVaried(explodeClip, 0.95f, 1.25f, 0.4f);
            if (light < arms.Length) TearOff(arms[light], 5f, 1.2f);
            blasts++;
        }
        // The breath before the final blast: what is left shrinks into the core.
        if (visual) visual.localScale = Vector3.one * (1f - 0.25f * Mathf.InverseLerp(BossPattern.Collapse, 1f, timer / dyingTime));
        if (timer < dyingTime) return;

        if (!finalBlast)
        {
            finalBlast = true;
            Blast(finalEffect, transform.position);
            voice.PlayVaried(explodeClip, 0.55f, 0.6f, 1f); // same blast, much deeper
            foreach (Transform arm in arms) TearOff(arm, 11f, 1.6f);
            foreach (Transform plate in plates) TearOff(plate, 9f, 1.6f);
            if (visual) visual.gameObject.SetActive(false);
            if (overload) overload.SetActive(false);
        }
        if (timer < dyingTime + victoryDelay) return;

        Enter(State.Defeated);
        Defeated?.Invoke();
        if (Application.isPlaying) Destroy(gameObject, 1f);
    }

    void Blast(ParticleSystem effect, Vector3 point)
    {
        if (effect) Instantiate(effect, point, Quaternion.identity, tempRoot);
    }

    // Throws a part away from the core and a little towards the camera, and leaves it outside the boss's hierarchy.
    void TearOff(Transform part, float speed, float life)
    {
        if (!part || !part.IsChildOf(transform)) return;
        Vector3 away = part.position - transform.position;
        away.z = 0f;
        away = away.sqrMagnitude > 1e-4f ? away.normalized : Vector3.up;
        Wreckage.Launch(part, away * speed + Vector3.back * (speed * 0.7f), new Vector3(-away.y, away.x, 0.6f) * 200f, life, tempRoot);
    }

    void Play(AudioClip clip) => voice.PlayVaried(clip, 1f, 1f);
}
