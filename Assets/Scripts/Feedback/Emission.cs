using UnityEngine;

// Paints emission (and optionally base colour) through a MaterialPropertyBlock, so generated materials stay shared.
// Reads each renderer's block first: the telegraph, the hit flash and the boss's fury paint different properties
// on the same renderers and must not erase each other.
public static class Emission
{
    public static readonly int Id = Shader.PropertyToID("_EmissionColor");
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    public static void Paint(Renderer[] parts, Color emission, ref MaterialPropertyBlock block, Color? baseColor = null)
    {
        if (parts == null) return;
        block ??= new MaterialPropertyBlock();
        foreach (Renderer part in parts)
        {
            if (!part) continue;
            part.GetPropertyBlock(block);
            block.SetColor(Id, emission);
            if (baseColor.HasValue) block.SetColor(BaseColorId, baseColor.Value);
            part.SetPropertyBlock(block);
        }
    }
}
