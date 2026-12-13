using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// dd27ef3 re-saved the enemy materials without _EMISSION and the enemies lost their glow.
public class MaterialRegressionTests
{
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
}
