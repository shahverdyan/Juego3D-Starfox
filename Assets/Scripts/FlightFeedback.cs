using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(PlayerHealth), typeof(MoveShip), typeof(AudioSource))]
public class FlightFeedback : MonoBehaviour
{
    [Header("HUD")]
    [SerializeField] Image shield;
    [SerializeField] Text shieldValue;
    [SerializeField] Image rollMeter;
    [SerializeField] Image damageFlash;
    [SerializeField] GameObject retryPanel;
    [SerializeField] GameObject reticle;
    [SerializeField] float retryDelay = 1.15f;

    [Header("Flight")]
    [SerializeField] GameObject modelRoot;
    [SerializeField] TrailRenderer[] trails;
    [SerializeField] ParticleSystem sparks;
    [SerializeField] ParticleSystem explosion;
    [SerializeField] ContactPulse pulse;
    [SerializeField] AudioClip hitSound;
    [SerializeField] AudioClip rollSound;
    [SerializeField] AudioClip explosionSound;

    MoveShip ship;
    PlayerHealth health;
    AudioSource sounds;
    float deathTime, flash;
    bool wasRolling;
    public bool ManagedRun { get; set; }
    public Transform TempRoot { get; set; }

    void Awake()
    {
        ship = GetComponent<MoveShip>();
        health = GetComponent<PlayerHealth>();
        sounds = GetComponent<AudioSource>();
    }

    void OnEnable()
    {
        health.Hit += OnHit;
        health.ShieldChanged += RefreshShield;
        health.Died += OnDeath;
    }

    void OnDisable()
    {
        health.Hit -= OnHit;
        health.ShieldChanged -= RefreshShield;
        health.Died -= OnDeath;
    }

    void Start() => RefreshShield();

    void RefreshShield()
    {
        shield.fillAmount = (float)health.Shield / health.MaxShield;
        shield.color = shield.fillAmount <= 0.25f ? new Color(1f, 0.32f, 0.16f) : new Color(0.1f, 0.91f, 1f);
        shieldValue.text = health.Shield.ToString("D3");
    }

    void OnHit(Vector3 point)
    {
        flash = 0.32f;
        sparks.transform.position = point;
        sparks.Play();
        if (pulse) pulse.Emit(point, new Color(1f, 0.39f, 0.12f), 0.68f, TempRoot);
        if (!health.Destroyed) sounds.PlayOneShot(hitSound);
    }

    void OnDeath()
    {
        deathTime = Time.time;
        explosion.transform.position = transform.position;
        explosion.Play();
        sounds.PlayOneShot(explosionSound);
        modelRoot.SetActive(false);
        reticle.SetActive(false);
        GetComponent<ShipAim>().enabled = false;
    }

    public void ResetFlight()
    {
        retryPanel.SetActive(false);
        modelRoot.SetActive(true);
        reticle.SetActive(true);
        wasRolling = false;
        flash = 0f;
        damageFlash.color = Color.clear;
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        explosion.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        sounds.Stop();
        foreach (var trail in trails)
        {
            trail.Clear();
            trail.time = 0.065f;
        }
    }

    void LateUpdate()
    {
        if (flash > 0f)
        {
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 1.45f);
            damageFlash.color = new Color(1f, 0.21f, 0.08f, flash);
        }

        if (health.Destroyed)
        {
            // Standalone lab scenes have no RunController.
            if (ManagedRun || Time.time - deathTime < retryDelay) return;
            retryPanel.SetActive(true);
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                SceneManager.LoadScene(gameObject.scene.buildIndex);
            return;
        }

        rollMeter.fillAmount = ship.RollCharge;
        if (ship.Rolling == wasRolling) return;
        wasRolling = ship.Rolling;
        if (wasRolling)
        {
            sounds.PlayOneShot(rollSound);
            if (pulse) pulse.Emit(transform.position, new Color(0.15f, 0.95f, 1f), 1.05f, TempRoot, transform);
        }
        foreach (var trail in trails)
            trail.time = wasRolling ? 0.23f : 0.065f;
    }
}
