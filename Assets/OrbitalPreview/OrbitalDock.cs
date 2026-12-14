using UnityEngine;

// The scenery stays loaded while crossing the block boundary so the skyline never pops in.
public sealed class OrbitalDock : MonoBehaviour
{
    [SerializeField] MoveShip pilot;
    [SerializeField] Transform scenery;
    [SerializeField] Transform[] rotors;
    [SerializeField] Transform dust;

    static readonly int PilotPosition = Shader.PropertyToID("_DockPilot");

    void LateUpdate()
    {
        bool inDock = pilot.gameObject.activeInHierarchy && pilot.RailZ < LevelBlock.Length * 2 + 12;
        if (scenery.gameObject.activeSelf != inDock)
            scenery.gameObject.SetActive(inDock);
        if (!inDock) return;
        var pos = pilot.transform.position;
        Shader.SetGlobalVector(PilotPosition, pos);
        for (int i = 0; i < rotors.Length; ++i)
            rotors[i].localRotation = Quaternion.Euler(0, 0, (i % 2 == 0 ? 1 : -1) * (pos.z * .9f + 14 * i));
        dust.position = new Vector3(0, 0, pos.z + 24);
    }

    void OnDisable() => Shader.SetGlobalVector(PilotPosition, Vector4.zero);
}
