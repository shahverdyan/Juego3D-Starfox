using UnityEngine;

public class TileDestroy : MonoBehaviour
{
    Transform view;
    MoveShip ship;
    Collider[] obstacles;
    int remaining;

    public void Track(Transform cameraTransform, MoveShip player)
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
        if (ship && ship.isActiveAndEnabled && remaining > 0) RetirePassedHazards(ship.RailZ);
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
        // The camera and the rendered ship can both lag behind a teleport.
        float end = transform.position.z + LevelBlock.Length;
        if (ship && ship.isActiveAndEnabled && ship.RailZ > end && view && view.position.z > end + 10f)
            Destroy(gameObject);
    }
}
