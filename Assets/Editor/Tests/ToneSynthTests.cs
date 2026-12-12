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
    public void Sweep_LengthAndRange()
    {
        float[] s = ToneSynth.Sweep(0.1f, 900f, 300f, 0.01f, 0.03f, 0.1f, 44100);

        Assert.AreEqual(4410, s.Length);
        foreach (float v in s) Assert.That(v, Is.InRange(-1f, 1f));
        Assert.That(Math.Abs(s[0]), Is.LessThan(0.01f), "envelope starts silent");
        Assert.That(Math.Abs(s[s.Length - 1]), Is.LessThan(0.01f), "envelope ends silent");
    }
}
