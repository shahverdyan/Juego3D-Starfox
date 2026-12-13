using UnityEngine;

public class TileDestroy : MonoBehaviour
{
    Transform view, ship;
    Collider[] obstacles;
    int remaining;

    public void Track(Transform cameraTransform, Transform player)
    {
        view = cameraTransform;
        ship = player;
        obstacles = GetComponentsInChildren<Collider>();
        // Keep only hazards in the active prefix. Wave and pickup triggers have their own lifetimes.
        remaining = 0;
        for (int i = 0; i < obstacles.Length; i++)
        {
            var obstacle = obstacles[i];
            if (obstacle.TryGetComponent<RockHazard>(out _) || obstacle.TryGetComponent<SolidHazard>(out _))
                obstacles[remaining++] = obstacle;
        }
    }

    void FixedUpdate()
    {
        if (ship && remaining > 0) RetirePassedHazards(ship.position.z);
    }

    public void RetirePassedHazards(float shipZ)
    {
        // The visual children shrink after passage, but their parent colliders keep their full size.
        for (int i = remaining - 1; i >= 0; i--)
        {
            var obstacle = obstacles[i];
            if (obstacle && shipZ <= obstacle.transform.position.z) continue;
            if (obstacle) obstacle.enabled = false;
            obstacles[i] = obstacles[--remaining];
        }
    }

    void LateUpdate()
    {
        if (view && view.position.z > transform.position.z + LevelBlock.Length + 10f)
            Destroy(gameObject);
    }
}
