using System;
using System.IO;
using NUnit.Framework;

public class BossSoundsTests
{
    static readonly string[] Names = { "BossEnter.wav", "BossWarn.wav", "PlateOpen.wav", "PlateBlock.wav", "BossExplode.wav", "CoreHit.wav", "FuryRoar.wav" };

    static float Seconds(byte[] wav) => (wav.Length - 44) / 2f / 44100f;

    [Test]
    public void WritesDeterministicWavs()
    {
        string a = Path.Combine(Path.GetTempPath(), "BossSoundsA");
        string b = Path.Combine(Path.GetTempPath(), "BossSoundsB");
        try
        {
            BossSounds.WriteAll(a);
            BossSounds.WriteAll(b);
            foreach (string name in Names)
            {
                byte[] first = File.ReadAllBytes(Path.Combine(a, name));
                byte[] second = File.ReadAllBytes(Path.Combine(b, name));
                Assert.Greater(first.Length, 44, name);
                Assert.AreEqual(Convert.ToBase64String(first), Convert.ToBase64String(second), name);
            }
        }
        finally
        {
            if (Directory.Exists(a)) Directory.Delete(a, true);
            if (Directory.Exists(b)) Directory.Delete(b, true);
        }
    }

    [Test]
    public void LengthsFollowTheRecipes()
    {
        string folder = Path.Combine(Path.GetTempPath(), "BossSoundsLengths");
        try
        {
            BossSounds.WriteAll(folder);
            Assert.AreEqual(1.6f, Seconds(File.ReadAllBytes(Path.Combine(folder, "BossEnter.wav"))), 0.01f);
            Assert.AreEqual(0.35f, Seconds(File.ReadAllBytes(Path.Combine(folder, "PlateOpen.wav"))), 0.01f);
            Assert.AreEqual(0.12f, Seconds(File.ReadAllBytes(Path.Combine(folder, "PlateBlock.wav"))), 0.01f);
            Assert.AreEqual(1.2f, Seconds(File.ReadAllBytes(Path.Combine(folder, "BossExplode.wav"))), 0.01f);
            Assert.AreEqual(0.1f, Seconds(File.ReadAllBytes(Path.Combine(folder, "CoreHit.wav"))), 0.01f);
            Assert.AreEqual(0.9f, Seconds(File.ReadAllBytes(Path.Combine(folder, "FuryRoar.wav"))), 0.01f);
            // Three pips 0.11 s apart, the last one 0.07 s long.
            Assert.AreEqual(0.29f, Seconds(File.ReadAllBytes(Path.Combine(folder, "BossWarn.wav"))), 0.01f);
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }
}
