using System;
using System.Text;
using NUnit.Framework;

public class ToneSynthTests
{
    [Test]
    public void Encode_WritesRiffHeader()
    {
        var samples = new float[100];
        byte[] wav = ToneSynth.Encode(samples, 44100);

        Assert.AreEqual("RIFF", Encoding.ASCII.GetString(wav, 0, 4));
        Assert.AreEqual("WAVE", Encoding.ASCII.GetString(wav, 8, 4));
        Assert.AreEqual(1, BitConverter.ToInt16(wav, 22), "channels");
        Assert.AreEqual(44100, BitConverter.ToInt32(wav, 24), "sample rate");
        Assert.AreEqual(16, BitConverter.ToInt16(wav, 34), "bits per sample");
        Assert.AreEqual(samples.Length * 2, BitConverter.ToInt32(wav, 40), "data length");
        Assert.AreEqual(44 + samples.Length * 2, wav.Length);
    }

    [Test]
    public void WriteAll_ChargerHasOwnWarning()
    {
        string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ToneSynthTest");
        try
        {
            ToneSynth.WriteAll(folder);
            byte[] shared = System.IO.File.ReadAllBytes(System.IO.Path.Combine(folder, "EnemyWarn.wav"));
            byte[] charger = System.IO.File.ReadAllBytes(System.IO.Path.Combine(folder, "ChargerWarn.wav"));
            Assert.AreNotEqual(Convert.ToBase64String(shared), Convert.ToBase64String(charger));
            // Lasts the Charger's whole 0.8 s warning, so it builds up to the charge.
            Assert.That((charger.Length - 44) / 2f / 44100f, Is.InRange(0.75f, 0.85f));
        }
        finally { System.IO.Directory.Delete(folder, true); }
    }

    [Test]
    public void Sweep_LengthAndRange()
    {
        float[] s = ToneSynth.Sweep(0.1f, 900f, 300f, 0.01f, 0.03f, 0.1f, 44100);

        Assert.AreEqual(4410, s.Length);
        foreach (float v in s) Assert.That(v, Is.InRange(-1f, 1f));
        Assert.That(Math.Abs(s[0]), Is.LessThan(0.01f), "envelope starts silent");
        Assert.That(Math.Abs(s[s.Length - 1]), Is.LessThan(0.01f), "envelope ends silent");
    }

    static string Read(string folder, string name) =>
        Convert.ToBase64String(System.IO.File.ReadAllBytes(System.IO.Path.Combine(folder, name)));

    [Test]
    public void FeedbackSoundsAreWrittenAndDeterministic()
    {
        string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "FeedbackSoundsTest");
        try
        {
            ToneSynth.WriteAll(folder);
            LevelSounds.WriteAll(folder);
            string[] names = { "EnemyHit.wav", "HazardHit.wav" };
            var first = Array.ConvertAll(names, n => Read(folder, n));
            ToneSynth.WriteAll(folder);
            LevelSounds.WriteAll(folder);
            for (int i = 0; i < names.Length; i++) Assert.AreEqual(first[i], Read(folder, names[i]), names[i]);
            Assert.AreEqual("Assets/Audio/Enemies/EnemyHit.wav", ToneSynth.EnemyHitPath);
            Assert.AreEqual("Assets/Audio/Level/HazardHit.wav", LevelSounds.HazardHitPath);
        }
        finally { System.IO.Directory.Delete(folder, true); }
    }
    [Test]
    public void Pips_PlacesEachPipAtItsTimeAndKeepsTheLastInside()
    {
        float[] a = { 1f, 1f }, b = { 2f, 2f, 2f };
        float[] line = ToneSynth.Pips(10f / ToneSynth.Rate, (a, 0f), (a, 4f / ToneSynth.Rate), (b, 9f / ToneSynth.Rate));
        Assert.AreEqual(10, line.Length);
        CollectionAssert.AreEqual(new[] { 1f, 1f, 0f, 0f, 1f, 1f, 0f, 2f, 2f, 2f }, line);
    }

    [Test]
    public void WriteWav_JoinsThePartsWithGain()
    {
        string path = System.IO.Path.GetTempFileName();
        try
        {
            ToneSynth.WriteWav(path, 0.5f, new[] { 1f }, new[] { -1f, 0.5f });
            byte[] wav = System.IO.File.ReadAllBytes(path);
            CollectionAssert.AreEqual(ToneSynth.Encode(new[] { 0.5f, -0.5f, 0.25f }, ToneSynth.Rate), wav);
        }
        finally { System.IO.File.Delete(path); }
    }
}
