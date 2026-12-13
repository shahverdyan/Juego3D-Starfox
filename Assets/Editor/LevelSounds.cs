using System.IO;
using UnityEditor;

// The project's own short level sounds (pickups and checkpoint), built from ToneSynth sweeps.
public static class LevelSounds
{
    public const string Folder = "Assets/Audio/Level";
    public const string CollectPath = Folder + "/PickupCollect.wav";
    public const string NoEffectPath = Folder + "/PickupNoEffect.wav";
    public const string CheckpointPath = Folder + "/Checkpoint.wav";
    public const string HazardHitPath = Folder + "/HazardHit.wav";

    public static void WriteAll(string folder)
    {
        Directory.CreateDirectory(folder);
        // Collect: two rising chirps, a bright confirmation.
        Write(Path.Combine(folder, "PickupCollect.wav"), 0.45f,
            Sweep(0.09f, 660f, 990f), Sweep(0.09f, 990f, 1320f));
        // No effect (at a cap or without receiver): a short falling blip.
        Write(Path.Combine(folder, "PickupNoEffect.wav"), 0.4f, Sweep(0.12f, 440f, 330f));
        // Checkpoint: rising C-E-G.
        Write(Path.Combine(folder, "Checkpoint.wav"), 0.45f,
            Sweep(0.12f, 523f, 523f), Sweep(0.12f, 659f, 659f), Sweep(0.12f, 784f, 784f));
        // Ship against a rock, beam or pillar: a low thud with grit.
        Write(Path.Combine(folder, "HazardHit.wav"), 0.6f, ToneSynth.Sweep(0.2f, 180f, 70f, 0.002f, 0.12f, 0.5f, ToneSynth.Rate));
        AssetDatabase.Refresh();
    }

    static float[] Sweep(float seconds, float from, float to) =>
        ToneSynth.Sweep(seconds, from, to, 0.004f, 0.04f, 0f, ToneSynth.Rate);

    static void Write(string path, float gain, params float[][] notes) => ToneSynth.WriteWav(path, gain, notes);
}
