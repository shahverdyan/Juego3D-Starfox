using NUnit.Framework;
using UnityEngine;

// Layers.cs mirrors ProjectSettings/TagManager. If someone moves a layer in Unity, this fails instead of the
// builders and the shot masks silently pointing at the wrong layer.
public class LayersTests
{
    [TestCase("Player", Layers.Player)]
    [TestCase("Hazard", Layers.Hazard)]
    [TestCase("Enemy", Layers.Enemy)]
    [TestCase("EnemyShot", Layers.EnemyShot)]
    [TestCase("Pickup", Layers.Pickup)]
    public void ConstantsMatchProjectLayers(string name, int layer) =>
        Assert.AreEqual(LayerMask.NameToLayer(name), layer, name);
}
