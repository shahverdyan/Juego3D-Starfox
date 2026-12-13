using System;
using UnityEngine;

// Test harness for LabBlocks.unity (outside the build): lays the block templates in a row the way A's fixed
// route will, so B's content can be flown without A's RunController. Logs each checkpoint crossing.
public class LabBlockRunner : MonoBehaviour
{
    [Serializable]
    public struct Entry
    {
        public LevelBlock block;
        public bool mirror;
        [Range(0, 2)] public int checkpointBefore;
    }

    [SerializeField] PlayerHealth player;
    [SerializeField] CheckpointArch arch;
    [SerializeField] Entry[] entries = new Entry[0];
    [SerializeField] float startZ = 15f;

    void Start()
    {
        Transform tempRoot = new GameObject("TempRoot").transform;
        float z = startZ;
        foreach (Entry entry in entries)
        {
            if (entry.checkpointBefore > 0 && arch)
            {
                CheckpointArch gate = Instantiate(arch, new Vector3(0f, 0f, z), Quaternion.identity);
                gate.Configure(entry.checkpointBefore);
                gate.Crossed += index => Debug.Log($"LabBlocks: checkpoint {index} crossed");
            }
            if (entry.block)
            {
                LevelBlock block = Instantiate(entry.block, new Vector3(0f, 0f, z), Quaternion.identity);
                block.Setup(player, tempRoot, entry.mirror);
            }
            z += LevelBlock.Length;
        }
    }
}
