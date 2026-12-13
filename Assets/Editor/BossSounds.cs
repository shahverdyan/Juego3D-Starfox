using System;
using System.IO;
using UnityEditor;

// The Warden's own sounds, built from ToneSynth sweeps (no third-party audio). Deterministic bytes.
public static class BossSounds
{
    public const string Folder = "Assets/Audio/Boss";
    public const string EnterPath = Folder + "/BossEnter.wav";
    public const string WarnPath = Folder + "/BossWarn.wav";
    public const string OpenPath = Folder + "/PlateOpen.wav";
    public const string BlockPath = Folder + "/PlateBlock.wav";
    public const string ExplodePath = Folder + "/BossExplode.wav";
    public const string CoreHitPath = Folder + "/CoreHit.wav";
    public const string FuryPath = Folder + "/FuryRoar.wav";
    const int Rate = 44100;

    public static void WriteAll(string folder)
    {
        Directory.CreateDirectory(folder);
        // Enter: a deep rising rumble while the Warden flies in.
        Write(folder, "BossEnter.wav", 0.6f, ToneSynth.Sweep(1.6f, 55f, 220f, 0.2f, 0.3f, 0.15f, Rate));
        // Warn: three low pips, the last one higher, like the drones' warning but heavier.
        float[] pip = ToneSynth.Sweep(0.07f, 330f, 330f, 0.003f, 0.03f, 0f, Rate);
        float[] lockPip = ToneSynth.Sweep(0.07f, 440f, 440f, 0.003f, 0.03f, 0f, Rate);
        var warn = new float[(int)(0.29f * Rate)];
        Array.Copy(pip, 0, warn, 0, pip.Length);
        Array.Copy(pip, 0, warn, (int)(0.11f * Rate), pip.Length);
        Array.Copy(lockPip, 0, warn, Math.Min((int)(0.22f * Rate), warn.Length - lockPip.Length), lockPip.Length);
        Write(folder, "BossWarn.wav", 0.5f, warn);
        // Plates opening: a metallic rising slide.
        Write(folder, "PlateOpen.wav", 0.5f, ToneSynth.Sweep(0.35f, 180f, 720f, 0.01f, 0.08f, 0.2f, Rate));
        // Blocked hit: a short dry knock.
        Write(folder, "PlateBlock.wav", 0.55f, ToneSynth.Sweep(0.12f, 260f, 140f, 0.002f, 0.08f, 0.45f, Rate));
        // Explosion: a long falling roar of noise.
        Write(folder, "BossExplode.wav", 0.7f, ToneSynth.Sweep(1.2f, 160f, 40f, 0.005f, 0.9f, 0.7f, Rate));
        // Core hit: a bright rising zap, the opposite of the plates' dull knock.
        Write(folder, "CoreHit.wav", 0.45f, ToneSynth.Sweep(0.1f, 900f, 1600f, 0.002f, 0.06f, 0.05f, Rate));
        // Fury: a rising roar when the core drops below half.
        Write(folder, "FuryRoar.wav", 0.65f, ToneSynth.Sweep(0.9f, 90f, 330f, 0.05f, 0.3f, 0.25f, Rate));
        AssetDatabase.Refresh();
    }

    static void Write(string folder, string name, float gain, float[] samples)
    {
        for (int i = 0; i < samples.Length; i++) samples[i] *= gain;
        File.WriteAllBytes(Path.Combine(folder, name), ToneSynth.Encode(samples, Rate));
    }
}
