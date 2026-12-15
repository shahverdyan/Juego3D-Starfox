using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static TestUtil;

public class BlastBuilderTests
{
    static Material Core => AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Boss/BossCore.mat");

    [OneTimeSetUp]
    public void BuildOnce() => BlastBuilder.BuildAll(Core);

    [Test]
    public void Builder_IsByteStable()
    {
        string[] files = BlastBuilder.Generated.Append(BlastBuilder.BombPath).ToArray();
        string[] before = files.Select(Hash).ToArray();
        BlastBuilder.BuildAll(Core);
        CollectionAssert.AreEqual(before, files.Select(Hash).ToArray());
    }

    // What the pilot sees is what gets damaged.
    [Test]
    public void BombShell_StopsAtTheDamageRadius()
    {
        var bomb = LoadPrefab(BlastBuilder.BombPath).GetComponent<Bomb>();
        var effect = (ParticleSystem)Ref(bomb, "blastEffect");
        Assert.AreEqual(BlastBuilder.BombBlastPath, AssetDatabase.GetAssetPath(effect));
        float radius = new SerializedObject(bomb).FindProperty("blastRadius").floatValue;
        Assert.AreEqual(4.5f, radius, "gameplay value");
        Assert.AreEqual(radius, effect.GetComponentsInChildren<BlastShape>().Max(s => s.LargestRadius), 1e-4f);
        Assert.IsNotNull(effect.GetComponent<AudioSource>().clip);
    }

    // Each effect removes itself, and not before its last shape or piece is done.
    [TestCase(BlastBuilder.BombBlastPath, 0.9f)]
    [TestCase(BlastBuilder.ArmBlastPath, 0.9f)]
    [TestCase(BlastBuilder.MeltdownPath, 2.1f)]
    public void Effects_CoverTheirShapesAndCleanUp(string path, float longest)
    {
        GameObject prefab = LoadPrefab(path);
        var main = prefab.GetComponent<ParticleSystem>().main;
        Assert.AreEqual(ParticleSystemStopAction.Destroy, main.stopAction);
        Assert.IsFalse(main.loop);
        Assert.LessOrEqual(main.duration, longest);
        BlastShape[] shapes = prefab.GetComponentsInChildren<BlastShape>();
        Assert.IsNotEmpty(shapes);
        foreach (BlastShape shape in shapes)
        {
            Assert.LessOrEqual(shape.End, main.duration, shape.name);
            Assert.IsTrue(shape.GetComponent<MeshFilter>().sharedMesh, shape.name);
        }
        foreach (Wreckage piece in prefab.GetComponentsInChildren<Wreckage>())
            Assert.LessOrEqual(new SerializedObject(piece).FindProperty("life").floatValue, main.duration, piece.name);
        Assert.IsEmpty(prefab.GetComponentsInChildren<Collider>(), "harmless");
    }

    [Test]
    public void Shape_GrowsFromOneRadiusToTheOtherAndDisappears()
    {
        GameObject copy = Object.Instantiate(LoadPrefab(BlastBuilder.BombBlastPath));
        try
        {
            BlastShape shell = copy.GetComponentsInChildren<BlastShape>().Single(s => s.name == "Shell");
            shell.Sample(0f);
            Assert.AreEqual(0.4f, shell.transform.localScale.x, 1e-3f);
            shell.Sample(shell.End * 0.999f);
            Assert.AreEqual(4.5f, shell.transform.localScale.x, 0.01f);
            Assert.IsTrue(shell.GetComponent<Renderer>().enabled);
            shell.Sample(shell.End);
            Assert.IsFalse(shell.GetComponent<Renderer>().enabled);
        }
        finally { Object.DestroyImmediate(copy); }
    }

    // Chips fly past the camera: never through the middle of the screen, where they would hide the ship.
    [Test]
    public void MeltdownPieces_FlyOutwards()
    {
        foreach (Wreckage piece in LoadPrefab(BlastBuilder.MeltdownPath).GetComponentsInChildren<Wreckage>())
        {
            Vector2 side = piece.Velocity;
            Assert.GreaterOrEqual(side.magnitude, 4f, piece.name);
            Assert.Greater(Vector2.Dot(side.normalized, ((Vector2)piece.transform.localPosition).normalized), 0.9f, piece.name);
        }
    }
}
