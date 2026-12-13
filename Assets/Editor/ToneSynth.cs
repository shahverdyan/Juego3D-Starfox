using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Generates the project's own short enemy sounds (no third-party audio).
public static class ToneSynth
{
    public const string Folder = "Assets/Audio/Enemies";
    public const string WarnPath = Folder + "/EnemyWarn.wav";
    public const string ChargerWarnPath = Folder + "/ChargerWarn.wav";
    public const string ShotPath = Folder + "/EnemyShot.wav";
    public const string ShotHitPath = Folder + "/EnemyShotHit.wav";
    public const string EnemyHitPath = Folder + "/EnemyHit.wav";
    public const string EnemyExplodePath = Folder + "/EnemyExplode.wav";
    const int Rate = 44100;

    [MenuItem("Tools/Brecha/Generate Enemy Sounds")]
    public static void Generate() => WriteAll(Folder);

    public static void WriteAll(string folder)
    {
        Directory.CreateDirectory(folder);
        // Warning (Scout, Sentry): target-lock pips, the last one higher.
        float[] pip = Sweep(0.05f, 1320f, 1320f, 0.003f, 0.025f, 0f, Rate);
        float[] lockPip = Sweep(0.08f, 1760f, 1760f, 0.003f, 0.04f, 0f, Rate);
        var warn = new float[(int)(0.3f * Rate)];
        Array.Copy(pip, 0, warn, 0, pip.Length);
        Array.Copy(pip, 0, warn, (int)(0.09f * Rate), pip.Length);
        Array.Copy(lockPip, 0, warn, (int)(0.18f * Rate), lockPip.Length);
        Write(Path.Combine(folder, "EnemyWarn.wav"), warn, 0.45f);
        Write(Path.Combine(folder, "ChargerWarn.wav"), Rev(0.8f, 110f, 520f), 0.55f);
        Write(Path.Combine(folder, "EnemyShot.wav"), Sweep(0.12f, 900f, 300f, 0.004f, 0.05f, 0.1f, Rate), 0.55f);
        Write(Path.Combine(folder, "EnemyShotHit.wav"), Sweep(0.18f, 300f, 80f, 0.003f, 0.1f, 0.35f, Rate), 0.6f);
        // Hit on an enemy hull: a short metallic tick.
        Write(Path.Combine(folder, "EnemyHit.wav"), Sweep(0.08f, 700f, 350f, 0.002f, 0.05f, 0.25f, Rate), 0.5f);
        // Enemy destroyed: a falling burst of noise.
        Write(Path.Combine(folder, "EnemyExplode.wav"), Sweep(0.7f, 200f, 50f, 0.005f, 0.5f, 0.7f, Rate), 0.7f);
        AssetDatabase.Refresh();
    }

    static void Write(string path, float[] samples, float gain)
    {
        for (int i = 0; i < samples.Length; i++) samples[i] *= gain;
        File.WriteAllBytes(path, Encode(samples, Rate));
    }

    // Frequency sweep with linear attack/release envelope and optional noise mix.
    public static float[] Sweep(float seconds, float fromHz, float toHz, float attack, float release,
        float noise, int sampleRate)
    {
        int n = Mathf.RoundToInt(seconds * sampleRate);
        var samples = new float[n];
        var random = new System.Random(1234);
        double phase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sampleRate;
            float k = n > 1 ? (float)i / (n - 1) : 0f;
            float hz = Mathf.Lerp(fromHz, toHz, k);
            phase += 2 * Math.PI * hz / sampleRate;
            float tone = (float)Math.Sin(phase);
            float hiss = (float)(random.NextDouble() * 2 - 1);
            float env = Mathf.Min(1f, attack > 0f ? t / attack : 1f, release > 0f ? (seconds - t - 1f / sampleRate) / release : 1f);
            samples[i] = Mathf.Clamp(Mathf.Lerp(tone, hiss, noise) * Mathf.Max(0f, env), -1f, 1f);
        }
        return samples;
    }

    // Engine rev-up: rising sweep with a tremolo that speeds up, swelling towards the end.
    static float[] Rev(float seconds, float fromHz, float toHz)
    {
        float[] s = Sweep(seconds, fromHz, toHz, 0.05f, 0.06f, 0.12f, Rate);
        double wobble = 0;
        for (int i = 0; i < s.Length; i++)
        {
            float k = (float)i / s.Length;
            wobble += 2 * Math.PI * Mathf.Lerp(14f, 40f, k) / Rate;
            s[i] *= (0.65f + 0.35f * (float)Math.Sin(wobble)) * Mathf.Lerp(0.5f, 1f, k);
        }
        return s;
    }

    // PCM16 mono RIFF/WAVE.
    public static byte[] Encode(float[] samples, int sampleRate)
    {
        using var stream = new MemoryStream(44 + samples.Length * 2);
        using var w = new BinaryWriter(stream);
        w.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
        w.Write(36 + samples.Length * 2);
        w.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E', (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
        w.Write(16);
        w.Write((short)1);
        w.Write((short)1);
        w.Write(sampleRate);
        w.Write(sampleRate * 2);
        w.Write((short)2);
        w.Write((short)16);
        w.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
        w.Write(samples.Length * 2);
        foreach (float s in samples)
            w.Write((short)Mathf.RoundToInt(Mathf.Clamp(s, -1f, 1f) * short.MaxValue));
        return stream.ToArray();
    }
}
