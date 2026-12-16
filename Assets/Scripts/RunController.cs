using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class RunController : MonoBehaviour
{
    public enum State { Menu, Credits, Transition, Flight, Boss, Victory, Defeat }

    [Header("Route")]
    [SerializeField] MoveShip ship;
    [SerializeField] RailCamera railCamera;
    [SerializeField] TileCreator route;
    [SerializeField] Transform tempRoot;
    [SerializeField] CheckpointArch arch;
    [SerializeField, Min(1)] int firstCheckpoint = 6;
    [SerializeField, Min(2)] int secondCheckpoint = 12;
    [SerializeField] BossController warden;
    [SerializeField] GameUI ui;

    [Header("Run")]
    [SerializeField, Min(1)] int startingLives = 3;
    [SerializeField, Min(0)] float explosionTime = 0.85f;
    [SerializeField, Min(0.01f)] float fadeTime = 0.25f;

    public State Current { get; private set; }
    public int Lives { get; private set; }
    public int LastCheckpoint { get; private set; }
    public bool Transitioning => Current == State.Transition;
    public float Distance => ship.RailZ - route.StartZ(0);

    PlayerHealth health;
    PlayerWeapons weapons;
    FlightFeedback feedback;
    ShipAim aim;
    Collider hull;
    BossController boss;

    void Start()
    {
        health = ship.GetComponent<PlayerHealth>();
        weapons = ship.GetComponent<PlayerWeapons>();
        feedback = ship.GetComponent<FlightFeedback>();
        aim = ship.GetComponent<ShipAim>();
        hull = ship.GetComponent<Collider>();
        feedback.ManagedRun = true;
        feedback.TempRoot = tempRoot;
        weapons.TempRoot = tempRoot;
        health.Died += OnDeath;
        ui.ConfigureRoute(firstCheckpoint, secondCheckpoint, route.Count);
        ShowScreen(State.Menu);
    }

    void OnDestroy()
    {
        if (health) health.Died -= OnDeath;
        if (boss) boss.Defeated -= OnVictory;
    }

    void Update()
    {
        Keyboard keys = Keyboard.current;
        if (keys != null)
        {
            if (keys.escapeKey.wasPressedThisFrame && Current != State.Menu)
            {
                ReturnToMenu();
                return;
            }
            if (keys.digit0Key.wasPressedThisFrame || keys.numpad0Key.wasPressedThisFrame ||
                ((Current == State.Defeat || Current == State.Victory) && keys.rKey.wasPressedThisFrame)) Jump(0);
            else if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame) Jump(1);
            else if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) Jump(2);
            else if (keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame) Jump(3);
        }

        if (Current != State.Flight) return;
        // Crossing the rail coordinate is authoritative even if a trigger event was missed.
        SaveCheckpoint(CheckpointAt(ship.RailZ));
        if (ship.RailZ >= route.StartZ(route.Count))
        {
            ClearRoute(keepArena: true);
            EnterArena();
        }
    }

    void LateUpdate()
    {
        if (ship.gameObject.activeSelf)
            ui.Refresh(Lives, weapons.LaserLevel, health.Shield, weapons.Bombs,
                Distance / (route.Count * LevelBlock.Length), boss, !Transitioning);
    }

    public void Play() => Jump(0);
    public void Credits() => ShowScreen(State.Credits);
    public void ReturnToMenu() => ShowScreen(State.Menu);

    void SetControls(bool active)
    {
        ship.enabled = aim.enabled = weapons.enabled = hull.enabled = active;
        Cursor.visible = !active && !Transitioning;
    }

    void ShowScreen(State state)
    {
        StopAllCoroutines();
        Current = state;
        SetControls(false);
        ClearRoute();
        ship.gameObject.SetActive(false);
        ui.ShowScreen(state);
    }

    void OnDeath()
    {
        if (Current != State.Flight && Current != State.Boss) return;
        Lives--;
        // A hit can arrive during physics, before Update has observed a checkpoint crossing.
        StartCoroutine(Transition(CheckpointAt(ship.RailZ), true));
    }

    public int CheckpointAt(float z) => z >= route.StartZ(secondCheckpoint) ? 2 :
        z >= route.StartZ(firstCheckpoint) ? 1 : 0;

    void OnVictory()
    {
        // Warden sends this only after its final explosion has finished.
        if (Current == State.Boss) ShowScreen(State.Victory);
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
        Current = State.Transition;
        SetControls(false);
        ui.LockButtons();
        if (died) yield return new WaitForSeconds(explosionTime);
        yield return ui.FadeTo(1f, fadeTime);
        if (Lives == 0)
        {
            ShowScreen(State.Defeat);
            yield break;
        }

        Rebuild(destination);
        yield return ui.FadeTo(0f, fadeTime);
        if (destination == 3) EnterArena();
        else
        {
            Current = State.Flight;
            if (died) ui.Announce(Lives == 1 ? "ÚLTIMA VIDA" : $"{Lives} VIDAS", "Escudo y bombas restaurados");
            else if (destination == 0) ui.Announce("CINTURÓN", "Esquiva las rocas o usa Shift justo antes del impacto");
        }
        SetControls(true);
    }

    void ClearRoute(bool keepArena = false)
    {
        if (boss) boss.Defeated -= OnVictory;
        boss = null;
        route.Clear(keepArena);
        TileCreator.ClearChildren(tempRoot);
    }

    void Rebuild(int destination)
    {
        ClearRoute();
        LastCheckpoint = Mathf.Min(destination, 2);
        int block = destination switch
        {
            1 => firstCheckpoint,
            2 => secondCheckpoint,
            3 => route.Count,
            _ => 0
        };

        ui.ShowFlight(LastCheckpoint);
        ship.gameObject.SetActive(true);
        ship.RestartAt(route.StartZ(block), route.StartZ(route.Count));
        health.ResetShield();
        weapons.ResetLoadout();
        ship.GetComponent<ShipVisuals>().ResetPose();
        feedback.ResetFlight();
        railCamera.Snap();

        if (destination == 3)
        {
            route.PrepareArena();
            return;
        }
        route.Begin(health, tempRoot, railCamera.transform, block);
        if (destination < 2) CreateArch(1, firstCheckpoint);
        CreateArch(2, secondCheckpoint);
    }

    void EnterArena()
    {
        Current = State.Boss;
        LastCheckpoint = 2;
        var origin = new Vector3(0, 0, route.StartZ(route.Count));
        boss = Instantiate(warden, origin, Quaternion.identity, tempRoot);
        boss.Setup(health, tempRoot);
        boss.Defeated += OnVictory;
        ui.ShowSector(3);
        ui.Announce("WARDEN", "Dispara al núcleo cuando se abran las placas");
    }

    void CreateArch(int index, int block)
    {
        var position = new Vector3(0, 0, route.StartZ(block));
        var checkpoint = Instantiate(arch, position, Quaternion.identity, route.transform);
        checkpoint.Configure(index);
    }

    void SaveCheckpoint(int index)
    {
        if (index <= LastCheckpoint || Current != State.Flight) return;
        LastCheckpoint = index;
        ui.ShowSector(index);
        ui.Announce($"PUNTO DE CONTROL  {index} / 2", index == 1
            ? "Refinería   /   Busca el hueco entre las vigas"
            : "Reactor   /   Esquiva las embestidas");
    }
}
