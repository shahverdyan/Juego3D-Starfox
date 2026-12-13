using UnityEngine;

public class TileDestroy : MonoBehaviour
{
    Transform view;

    public void Track(Transform cameraTransform) => view = cameraTransform;

    void LateUpdate()
    {
        if (view && view.position.z > transform.position.z + LevelBlock.Length + 10f)
            Destroy(gameObject);
    }
}
