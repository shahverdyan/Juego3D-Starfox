using UnityEngine;
using static BuilderKit;

// Effects shared by several builders (F2 enemies and F3 hazards). Call outside any other BuilderKit.Save.
public static class FeedbackAssets
{
    public const string HazardSparkPath = "Assets/Prefabs/Level/HazardSpark.prefab";
    const string SparkMaterialPath = "Assets/Materials/IonSpark.mat";

    // Contact with a solid: a short yellow pulse that grows and fades, plus a few fast sparks.
    // Small on screen so it never hides the reticle. Destroys itself.
    public static ParticleSystem HazardSpark() => Save(HazardSparkPath, root =>
    {
        root.layer = 0;
        var flash = Get<ParticleSystem>(root);
        Configure(flash, 0.3f, Hex("#FFD23F"), new ParticleSystem.MinMaxCurve(0.15f), new ParticleSystem.MinMaxCurve(0f),
            new ParticleSystem.MinMaxCurve(0.6f), 1);
        var grow = flash.sizeOverLifetime;
        grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(2.5f, AnimationCurve.Linear(0f, 0.4f, 1f, 1f));
        var main = flash.main;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var shape = flash.shape;
        shape.enabled = false;

        var sparks = Get<ParticleSystem>(Node("Sparks", root.transform, Vector3.zero, 0));
        Configure(sparks, 0.4f, Hex("#FFE9A8"), new ParticleSystem.MinMaxCurve(0.2f, 0.4f), new ParticleSystem.MinMaxCurve(3f, 7f),
            new ParticleSystem.MinMaxCurve(0.04f, 0.09f), 0);
        var burst = sparks.emission;
        burst.SetBursts(new[] { new ParticleSystem.Burst(0f, 12, 18) });
        var sparkShape = sparks.shape;
        sparkShape.shapeType = ParticleSystemShapeType.Sphere;
        sparkShape.radius = 0.1f;
    }).GetComponent<ParticleSystem>();

    static void Configure(ParticleSystem ps, float duration, Color color, ParticleSystem.MinMaxCurve life,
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
