using UnityEngine;

// Test harness for LabBoss.unity (outside the build): holds the ship at Z = 0, the way A's RunController holds
// it at the arena, and spawns the Warden in front of it. Logs every state change and the victory.
public class LabBossRunner : MonoBehaviour
{
    [SerializeField] PlayerHealth player;
    [SerializeField] BossController warden;

    float startTime;

    void Start()
    {
        player.GetComponent<MoveShip>().RestartAt(0f, 0f);
        RailCamera rail = FindFirstObjectByType<RailCamera>();
        if (rail) rail.Snap();

        Transform tempRoot = new GameObject("TempRoot").transform;
        BossController boss = Instantiate(warden, Vector3.zero, Quaternion.identity, tempRoot);
        boss.StateChanged += state => Debug.Log($"LabBoss: {Time.time - startTime:F1}s {state} (core {boss.HealthFraction:P0})");
        boss.Defeated += () => Debug.Log($"LabBoss: Defeated after {Time.time - startTime:F1}s");
        startTime = Time.time;
        boss.Setup(player, tempRoot);
    }
}
