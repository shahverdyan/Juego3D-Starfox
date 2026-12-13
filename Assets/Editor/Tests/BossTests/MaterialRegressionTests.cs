using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// dd27ef3 re-saved the enemy materials without _EMISSION and the enemies lost their glow. The cause was
// ours: BuilderKit marked the materials as non-emissive for GI, and URP's material validation (run by the
// editor on import) derives _EMISSION from that flag, so it switched emission off in every editor session.
public class MaterialRegressionTests
{
    static readonly string[] GeneratedFolders = { "Assets/Materials/Enemies", "Assets/Materials/Level", "Assets/Materials/Boss" };

    static Material[] Generated() => AssetDatabase.FindAssets("t:Material", GeneratedFolders)
        .Select(guid => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)))
        .ToArray();

    [TestCase("EnemyGraphite")]
    [TestCase("EnemyIvory")]
    [TestCase("EnemyShotGlow")]
    [TestCase("EnemyThreat")]
    public void EnemyMaterialsKeepEmission(string name)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/Enemies/{name}.mat");
        Assert.IsNotNull(material, name);
        Assert.IsTrue(material.IsKeywordEnabled("_EMISSION"), name);
    }

    [Test]
    public void GeneratedMaterialsSurviveUrpValidation()
    {
        Material[] materials = Generated();
        Assert.GreaterOrEqual(materials.Length, 13);
        foreach (Material source in materials)
        {
            var copy = new Material(source);
            try
            {
                // What the editor runs on these materials when it imports them.
                BaseShaderGUI.SetMaterialKeywords(copy);
                Assert.IsTrue(copy.IsKeywordEnabled("_EMISSION"), source.name);
            }
            finally { Object.DestroyImmediate(copy); }
        }
    }
}
