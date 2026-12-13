using NUnit.Framework;
using UnityEngine;

public class EmissionTests
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [Test]
    public void Paint_SetsEmissionAndKeepsOtherBlockValues()
    {
        var a = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            var ra = a.GetComponent<Renderer>();
            var keep = new MaterialPropertyBlock();
            keep.SetColor(BaseColorId, Color.green);
            ra.SetPropertyBlock(keep);

            MaterialPropertyBlock block = null;
            Emission.Paint(new[] { ra, null, b.GetComponent<Renderer>() }, Color.red, ref block);

            Assert.IsNotNull(block, "the block is created on first use and reused afterwards");
            var read = new MaterialPropertyBlock();
            ra.GetPropertyBlock(read);
            Assert.AreEqual(Color.red, read.GetColor(Emission.Id));
            Assert.AreEqual(Color.green, read.GetColor(BaseColorId), "other properties on the block survive");
            b.GetComponent<Renderer>().GetPropertyBlock(read);
            Assert.AreEqual(Color.red, read.GetColor(Emission.Id));
        }
        finally
        {
            Object.DestroyImmediate(a);
            Object.DestroyImmediate(b);
        }
    }

    [Test]
    public void Paint_CanSetBaseColourToo()
    {
        var a = GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            MaterialPropertyBlock block = null;
            Emission.Paint(new[] { a.GetComponent<Renderer>() }, Color.red, ref block, Color.blue);
            var read = new MaterialPropertyBlock();
            a.GetComponent<Renderer>().GetPropertyBlock(read);
            Assert.AreEqual(Color.blue, read.GetColor(BaseColorId));
        }
        finally { Object.DestroyImmediate(a); }
    }

    [Test]
    public void Paint_ToleratesNullList()
    {
        MaterialPropertyBlock block = null;
        Assert.DoesNotThrow(() => Emission.Paint(null, Color.red, ref block));
    }
}
