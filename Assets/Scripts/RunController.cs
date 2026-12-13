using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class RunController : MonoBehaviour
{
    [Header("Route")]
    [SerializeField] MoveShip ship;
    [SerializeField] RailCamera railCamera;
    [SerializeField] TileCreator route;
    [SerializeField] Transform tempRoot;
    [SerializeField] CheckpointArch arch;
    [SerializeField, Min(1)] int firstCheckpoint = 6;
    [SerializeField, Min(2)] int secondCheckpoint = 12;

    [Header("Run")]
    [SerializeField, Min(1)] int startingLives = 3;
    [SerializeField, Min(0)] float explosionTime = 0.85f;
    [SerializeField, Min(0.01f)] float fadeTime = 0.25f;
    [SerializeField] Image fade;
    [SerializeField] Image progress;
    [SerializeField] Text sector;
    [SerializeField] Text resources;

    public int Lives { get; private set; }
    public int LastCheckpoint { get; private set; }
    public bool InArena { get; private set; }
    public bool Transitioning { get; private set; }
    public float Distance => ship.RailZ - route.StartZ(0);

    PlayerHealth health;
    PlayerWeapons weapons;
    FlightFeedback feedback;
    ShipAim aim;
    Collider hull;
    int shownLives = -1, shownLaser;

    void Start()
    {
        health = ship.GetComponent<PlayerHealth>();
        weapons = ship.GetComponent<PlayerWeapons>();
        feedback = ship.GetComponent<FlightFeedback>();
        aim = ship.GetComponent<ShipAim>();
        hull = ship.GetComponent<Collider>();
        feedback.ManagedRun = true;
        weapons.TempRoot = tempRoot;
        health.Died += OnDeath;
        Lives = startingLives;
        Rebuild(0);
    }

    void OnDestroy()
    {
        if (health) health.Died -= OnDeath;
    }

    void Update()
    {
        Keyboard keys = Keyboard.current;
        if (keys != null)
        {
            if (keys.digit0Key.wasPressedThisFrame || keys.numpad0Key.wasPressedThisFrame ||
                (Lives == 0 && !Transitioning && keys.rKey.wasPressedThisFrame)) Jump(0);
            else if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame) Jump(1);
            else if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) Jump(2);
            else if (keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame) Jump(3);
        }

        if (!Transitioning && !health.Destroyed && !InArena && ship.RailZ >= route.StartZ(route.Count))
        {
            ClearRoute();
            InArena = true;
            RefreshSector();
        }
    }

    void LateUpdate()
    {
        progress.fillAmount = Distance / (route.Count * LevelBlock.Length);
        if (shownLives == Lives && shownLaser == weapons.LaserLevel) return;
        shownLives = Lives;
        shownLaser = weapons.LaserLevel;
        resources.text = $"VIDAS  {Lives}   /   LÁSER  x{shownLaser}";
    }

    void OnDeath()
    {
        Lives--;
        StartCoroutine(Transition(LastCheckpoint, true));
    }

    void Jump(int destination)
    {
        // The last key wins even during a fade. Never resume an obsolete respawn.
        StopAllCoroutines();
        Lives = startingLives;
        StartCoroutine(Transition(destination, false));
    }

    IEnumerator Transition(int destination, bool died)
    {
        Transitioning = true;
        ship.enabled = aim.enabled = weapons.enabled = hull.enabled = false;
        if (died) yield return new WaitForSeconds(explosionTime);
        yield return FadeTo(1f);
        if (Lives == 0)
        {
            ClearRoute();
            feedback.ShowDefeat();
        }
        else
        {
            Rebuild(destination);
        }
        yield return FadeTo(Lives == 0 ? 0.65f : 0f);
        if (Lives > 0) ship.enabled = aim.enabled = weapons.enabled = hull.enabled = true;
        Transitioning = false;
    }

    IEnumerator FadeTo(float target)
    {
        Color color = fade.color;
        while (color.a != target)
        {
            color.a = Mathf.MoveTowards(color.a, target, Time.deltaTime / fadeTime);
            fade.color = color;
            yield return null;
        }
    }

    void ClearRoute()
    {
        route.Clear();
        TileCreator.ClearChildren(tempRoot);
    }

    void Rebuild(int destination)
    {
        ClearRoute();
        LastCheckpoint = Mathf.Min(destination, 2);
        InArena = destination == 3;
        int block = destination switch
        {
            1 => firstCheckpoint,
            2 => secondCheckpoint,
            3 => route.Count,
            _ => 0
        };

        ship.RestartAt(route.StartZ(block), route.StartZ(route.Count));
        health.ResetShield();
        weapons.ResetLoadout();
        ship.GetComponent<ShipVisuals>().ResetPose();
        feedback.ResetFlight();
        railCamera.Snap();
        RefreshSector();

        if (InArena) return;
        route.Begin(health, tempRoot, railCamera.transform, block);
        CreateArch(1, firstCheckpoint);
        CreateArch(2, secondCheckpoint);
    }

    void CreateArch(int index, int block)
    {
        var position = new Vector3(0, 0, route.StartZ(block));
        var checkpoint = Instantiate(arch, position, Quaternion.identity, route.transform);
        checkpoint.Configure(index);
        checkpoint.Crossed += SaveCheckpoint;
    }

    void SaveCheckpoint(int index)
    {
        if (index <= LastCheckpoint || Transitioning) return;
        LastCheckpoint = index;
        RefreshSector();
    }

    void RefreshSector()
    {
        sector.text = InArena ? "04    ARENA" : LastCheckpoint switch
        {
            1 => "02    REFINERÍA",
            2 => "03    PINZAS",
            _ => "01    CINTURÓN"
        };
    }
}
