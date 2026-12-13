using UnityEngine;

// A 150 u stretch of the fixed level: rocks, gates, beacons and its own waves. A instantiates it at
// (0, 0, start + i * 150) and calls Setup once; from then on the block runs itself
// (contract: docs/superpowers/specs/2026-12-13-f3-contrato-a-b.md §2).
public class LevelBlock : MonoBehaviour
{
    public const float Length = 150f;

    public bool IsSetUp { get; private set; }

    // Reflection across the YZ plane (x -> -x) applied to a rotation.
    public static Quaternion MirrorX(Quaternion q) => new Quaternion(q.x, -q.y, -q.z, q.w);

    public void Setup(PlayerHealth player, Transform tempRoot, bool mirror)
    {
        if (IsSetUp) return;
        IsSetUp = true;

        if (mirror)
        {
            foreach (Transform child in transform)
            {
                Vector3 p = child.localPosition;
                child.localPosition = new Vector3(-p.x, p.y, p.z);
                child.localRotation = MirrorX(child.localRotation);
            }
        }

        foreach (RockHazard rock in GetComponentsInChildren<RockHazard>(true)) rock.Track(player.transform);
        foreach (SolidHazard solid in GetComponentsInChildren<SolidHazard>(true)) solid.Track(player.transform);
        foreach (WaveTrigger wave in GetComponentsInChildren<WaveTrigger>(true)) wave.Arm(player, tempRoot, mirror);
    }
}
