using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Applied after LevelBlock.Setup so mirrored instances and the first two handmade blocks
// follow the same rules. Only live hazards move. Decorative ore and pillars stay independent.
[DisallowMultipleComponent]
public sealed class OrbitalObstacleMotion : MonoBehaviour
{
    [System.Serializable]
    public sealed class Settings
    {
        public Material alloy;
        public Mesh[] meteors;
        [Tooltip("Broken pieces in the same order as the meteor meshes.")]
        public Mesh[] fragments;
        public Mesh shutter;
        [Range(.5f, 1.15f)] public float drift = 1f;
        [Range(.8f, 1.7f)] public float gateTravel = 1.55f;
        [Tooltip("Travel distance for one full cycle at the start of the course.")]
        [Range(32, 60)] public float gatePeriod = 46f;
    }

    sealed class Meteor
    {
        public Rigidbody body;
        public Transform model;
        public Vector3 origin, axis;
        public float side, reach, phase, frequency, spin;
    }

    sealed class Blade
    {
        public Rigidbody body;
        public BoxCollider box;
        public Transform model;
        public float edge;
    }

    sealed class Gate
    {
        public Blade lower, upper;
        public float z, middle, halfGap, swing, phase, frequency;
    }

    readonly List<Meteor> rocks = new();
    readonly List<Gate> gates = new();
    Rigidbody pilot;

    public static void Install(LevelBlock block, PlayerHealth player, Settings settings)
    {
        if (settings == null || !settings.alloy || !player.TryGetComponent(out Rigidbody ship)) return;
        var hazards = block.GetComponentsInChildren<RockHazard>();
        var solids = block.GetComponentsInChildren<SolidHazard>();
        OrbitalObstacleMotion driver = null;
        if (settings.meteors != null && settings.meteors.Length > 0)
        {
            for (int i = 0; i < hazards.Length; i++)
            {
                var rock = hazards[i];
                int seed = Mathf.Abs(Mathf.RoundToInt(block.transform.position.z / LevelBlock.Length)) + i;
                var mesh = settings.meteors[seed % settings.meteors.Length];
                if (!mesh || rock.TryGetComponent<Rigidbody>(out _)) continue;
                driver ??= block.gameObject.AddComponent<OrbitalObstacleMotion>();
                driver.AddRock(rock, mesh, settings, seed);
            }
        }
        if (settings.shutter)
        {
            foreach (var solid in solids)
            {
                if (solid.name != "BeamBottom") continue;
                var top = solid.transform.parent.Find("BeamTop");
                if (!top || !top.TryGetComponent<SolidHazard>(out var upper) ||
                    solid.TryGetComponent<Rigidbody>(out _) || top.TryGetComponent<Rigidbody>(out _)) continue;
                driver ??= block.gameObject.AddComponent<OrbitalObstacleMotion>();
                driver.AddGate(solid, upper, settings);
            }
        }
        if (!driver) return;
        driver.pilot = ship;
        driver.Sample(ship.position.z, true);
    }

    static Rigidbody MovingBody(GameObject target)
    {
        var body = target.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        return body;
    }

    internal static Transform Model(Transform parent, Mesh mesh, Material material)
    {
        var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
        if (parent) go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return go.transform;
    }

    void AddRock(RockHazard hazard, Mesh mesh, Settings settings, int seed)
    {
        var sphere = hazard.GetComponent<SphereCollider>();
        Vector3 p = hazard.transform.position;
        float side = Mathf.Sign(p.x);
        float lane = Mathf.Abs(p.x);
        // Keep the outside pair on their side. The innermost meteor sweeps through
        // the centre but never reaches the escape lane on the opposite side.
        bool outer = lane >= 2.85f, inner = lane <= 1.4f;
        float size = outer ? .72f + seed % 4 * .078f : inner ? 1.07f + seed % 3 * .075f :
            .79f + seed % 3 * .116f;
        sphere.radius *= size;
        var model = Model(hazard.transform, mesh, settings.alloy);
        model.localPosition = sphere.center;
        model.localScale = Vector3.one * sphere.radius;
        int variant = seed % settings.meteors.Length;
        Mesh piece = settings.fragments != null && variant < settings.fragments.Length
            ? settings.fragments[variant] : null;
        hazard.ReplaceVisual(model, piece ? piece : mesh);
        // Bias the centre rock across the rail and give the outer pair room to turn.
        // Keep this clearance even when reducing the amplitude in the Inspector.
        p.x += side * (inner ? -1.19f : outer ? .18f : -.45f);
        rocks.Add(new Meteor
        {
            body = MovingBody(hazard.gameObject), model = model, origin = p, side = side,
            reach = (inner ? .98f : outer ? .27f : 1.24f) * settings.drift,
            phase = Mathf.Repeat(p.z * .37f + seed * 1.72f, 2 * Mathf.PI),
            frequency = .135f + .012f * (seed % 5),
            axis = new Vector3(.38f, side, Mathf.Sin(p.z)).normalized,
            spin = (seed % 2 == 0 ? 1 : -1) * (3.4f + seed % 4)
        });
    }

    static Blade MakeBlade(SolidHazard solid, Settings settings, int sign)
    {
        var box = solid.GetComponent<BoxCollider>();
        foreach (var renderer in solid.GetComponentsInChildren<MeshRenderer>())
            renderer.enabled = false;
        var model = Model(solid.transform, settings.shutter, settings.alloy);
        model.localRotation = Quaternion.Euler(0, 180, sign > 0 ? 180 : 0);
        return new Blade
        {
            body = MovingBody(solid.gameObject), box = box, model = model,
            edge = solid.transform.position.y + sign * box.size.y * .5f
        };
    }

    void AddGate(SolidHazard bottom, SolidHazard top, Settings settings)
    {
        var lower = MakeBlade(bottom, settings, -1);
        var upper = MakeBlade(top, settings, 1);
        float low = lower.edge + lower.box.size.y;
        float high = upper.edge - upper.box.size.y;
        float z = bottom.transform.position.z;
        float halfGap = (high - low) * .5f;
        float middle = (upper.edge + lower.edge) * .5f;
        float limit = (upper.edge - lower.edge) * .5f - halfGap - .36f;
        // Approach from either direction. A high/low gate still calls for the same
        // manoeuvre at the crossing, even when starting from a checkpoint.
        float direction = Mathf.Sin(z * .21f) < 0 ? -1 : 1;
        gates.Add(new Gate
        {
            lower = lower, upper = upper, z = z, middle = middle, halfGap = halfGap,
            swing = Mathf.Sign((low + high) * .5f - middle) * Mathf.Min(settings.gateTravel, limit),
            phase = direction * (.46f + .31f * Mathf.Abs(Mathf.Sin(z))),
            frequency = 2 * Mathf.PI / settings.gatePeriod * (1 + .26f * Mathf.Clamp01(z / 2400))
        });
    }

    static void Move(Rigidbody body, Vector3 target, bool snap)
    {
        if (!snap)
        {
            body.MovePosition(target);
            return;
        }
        // Initial placement happens outside a physics step. Update the interpolated
        // renderer as well as the trigger before the first frame of a loaded block.
        body.transform.position = target;
        body.position = target;
    }

    static void SetBlade(Blade blade, float lip, bool snap)
    {
        var size = blade.box.size;
        size.y = Mathf.Abs(blade.edge - lip);
        blade.box.size = size;
        blade.model.localScale = PanelScale(size);
        var p = blade.body.position;
        p.y = (blade.edge + lip) * .5f;
        Move(blade.body, p, snap);
    }

    static Vector3 PanelScale(Vector3 size) => new(size.x / 10f, size.y, size.z / .6f);

    // SolidHazard fades the prefab's hidden panel. Retract its replacement into the outer
    // edge of the frame, keeping its full width until the camera has a clear view.
    static void FadeBlade(Blade blade, float behind)
    {
        if (blade.model.localScale == Vector3.zero) return;
        if (behind >= HazardRules.FadeDistance)
        {
            blade.model.localScale = Vector3.zero;
            return;
        }
        float fraction = Mathf.SmoothStep(0f, 1f, behind / HazardRules.FadeDistance);
        var scale = PanelScale(blade.box.size);
        scale.y *= 1f - fraction;
        blade.model.localScale = scale;
        blade.model.localPosition = Vector3.up * ((blade.edge - blade.body.position.y) * fraction);
    }

    void FixedUpdate()
    {
        if (pilot) Sample(pilot.position.z, false);
    }

    // One deterministic rail coordinate drives physics and animation, including on retries.
    void Sample(float z, bool snap)
    {
        foreach (var rock in rocks)
        {
            if (!rock.body || !rock.body.gameObject.activeSelf) continue;
            float distance = z - rock.origin.z;
            if (distance > 0) continue; // TileDestroy and RockHazard take over the fade.
            float a = distance * rock.frequency + rock.phase;
            var p = rock.origin;
            p.x += rock.side * rock.reach * Mathf.Sin(a);
            p.y += (.22f + .28f * rock.reach) * Mathf.Cos(a);
            Move(rock.body, p, snap);
            rock.model.localRotation = Quaternion.AngleAxis(distance * rock.spin + rock.phase * 30, rock.axis);
        }
        foreach (var gate in gates)
        {
            float distance = z - gate.z;
            if (distance > 0)
            {
                FadeBlade(gate.lower, distance);
                FadeBlade(gate.upper, distance);
                continue;
            }
            float y = gate.middle + gate.swing * Mathf.Cos(gate.phase + distance * gate.frequency);
            SetBlade(gate.lower, y - gate.halfGap, snap);
            SetBlade(gate.upper, y + gate.halfGap, snap);
        }
    }
}
