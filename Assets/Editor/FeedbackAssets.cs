using UnityEngine;
using static BuilderKit;

// Effects shared by several builders (F2 enemies and F3 hazards). Call outside any other BuilderKit.Save.
public static class FeedbackAssets
{
    public const string HazardSparkPath = "Assets/Prefabs/Level/HazardSpark.prefab";
    const string SparkMaterialPath = "Assets/Materials/IonSpark.mat";

    // Contact with a solid: a few fast sparks that fade. A's ContactPulse ring marks the contact itself.
    // IonSpark.mat is an untextured opaque quad, so particles stay spark-sized: bigger ones read as squares.
    public static ParticleSystem HazardSpark() => Save(HazardSparkPath, root =>
    {
        root.layer = Layers.Default;
        var sparks = Get<ParticleSystem>(root);
        Configure(sparks, 0.4f, Hex("#FFE9A8"), new ParticleSystem.MinMaxCurve(0.2f, 0.4f), new ParticleSystem.MinMaxCurve(3f, 7f),
            new ParticleSystem.MinMaxCurve(0.04f, 0.09f), 0);
        var main = sparks.main;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var grow = sparks.sizeOverLifetime;
        grow.enabled = false;
        var burst = sparks.emission;
        burst.SetBursts(new[] { new ParticleSystem.Burst(0f, 12, 18) });
        var shape = sparks.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.1f;
    }).GetComponent<ParticleSystem>();

    // Shared one-shot spark burst: no loop, world space, fading billboards on the spark material, no shadows.
    internal static void Configure(ParticleSystem ps, float duration, Color color, ParticleSystem.MinMaxCurve life,
        ParticleSystem.MinMaxCurve speed, ParticleSystem.MinMaxCurve size, int count)
    {
        var main = ps.main;
        main.duration = duration;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = life;
        main.startSpeed = speed;
        main.startSize = size;
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = Asset<Material>(SparkMaterialPath);
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
