using System.Collections.Generic;
using UnityEngine;

/// <summary>Particles, rings, lightning, hit-stop and made-up sounds. Everything is generated, there are no effect assets.</summary>
public class Fx : MonoBehaviour
{
    public static readonly Color Blade = new Color(.55f, .85f, 1), Gold = new Color(1, .8f, .3f), Spark = new Color(1, .95f, .7f), Dust = new Color(.75f, .75f, .78f),
        Pain = new Color(1, .25f, .2f), Heal = new Color(.4f, 1, .5f), Dark = new Color(.1f, .08f, .16f), Flame = new Color(1, .5f, .15f), Ice = new Color(.6f, .92f, 1), Volt = new Color(1, .95f, .45f);

    /// <summary>1 is normal speed. Set by the player while aiming.</summary>
    public static float SlowMotion = 1;
    public static Material FlashMaterial => Material("Flash");

    static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    static Fx me;
    ParticleSystem dots;
    AudioSource speaker;
    readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();
    float frozenUntil;

    void Awake()
    {
        me = this;
        SlowMotion = 1;
        var go = new GameObject("Particles");
        dots = go.AddComponent<ParticleSystem>();
        var main = dots.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 1500;
        main.playOnAwake = false;
        main.gravityModifier = .6f;
        var emission = dots.emission;
        emission.enabled = false;
        var shape = dots.shape;
        shape.enabled = false;
        var shrink = dots.sizeOverLifetime;
        shrink.enabled = true;
        shrink.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
        var look = go.GetComponent<ParticleSystemRenderer>();
        look.sharedMaterial = Material("Glow");
        speaker = gameObject.AddComponent<AudioSource>();
        speaker.spatialBlend = 0;
        speaker.volume = .5f;
    }

    void Update() => Time.timeScale = Time.unscaledTime < frozenUntil ? .02f : SlowMotion;

    public static void HitStop(float seconds) => me.frozenUntil = Mathf.Max(me.frozenUntil, Time.unscaledTime + seconds);

    /// <summary>Loads Resources/Materials/&lt;name&gt;.</summary>
    public static Material Material(string name)
    {
        if (!materials.TryGetValue(name, out var m) || m == null) materials[name] = m = Resources.Load<Material>("Materials/" + name);
        return m;
    }

    public static void Burst(Vector3 at, Color colour, int count, float speed, float size)
    {
        for (int i = 0; i < count; i++)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = at,
                velocity = Random.onUnitSphere * (speed * Random.Range(.3f, 1f)),
                startColor = colour,
                startSize = size * Random.Range(.5f, 1.2f),
                startLifetime = Random.Range(.2f, .5f)
            };
            me.dots.Emit(p, 1);
        }
    }

    /// <summary>A flat circle that grows (or stays) and fades.</summary>
    public static void Ring(Vector3 at, Color colour, float from, float to, float seconds) => RingFx.Create(at + Vector3.up * .06f, colour, from, to, seconds);

    public static void Bolt(Vector3 at)
    {
        var line = Line("Bolt", Volt, 9);
        for (int i = 0; i < 9; i++)
        {
            float jag = i == 0 ? 0 : .45f;
            line.SetPosition(i, at + new Vector3(Random.Range(-jag, jag), i * 1.2f, Random.Range(-jag, jag)));
        }
        line.widthMultiplier = .22f;
        Destroy(line.gameObject, .12f);
        Ring(at, Volt, .2f, 1.8f, .25f);
        Burst(at + Vector3.up * .5f, Volt, 18, 7, .16f);
    }

    public static LineRenderer Line(string name, Color colour, int points)
    {
        var line = new GameObject(name).AddComponent<LineRenderer>();
        line.sharedMaterial = Material("Glow");
        line.positionCount = points;
        line.startColor = line.endColor = colour;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return line;
    }

    /// <summary>A streak of light from one point to another, gone in a moment.</summary>
    public static void Streak(Vector3 from, Vector3 to, Color colour)
    {
        for (int i = 0; i < 3; i++)
        {
            var line = Line("Streak", colour, 2);
            var up = Vector3.up * ((i - 1) * .5f);
            line.SetPosition(0, from + up);
            line.SetPosition(1, to + up);
            line.startWidth = .02f;
            line.endWidth = .16f;
            Destroy(line.gameObject, .12f);
        }
    }

    /// <summary>A glowing primitive without a collider.</summary>
    public static GameObject Shape(PrimitiveType type, Color colour, Vector3 at, Vector3 size)
    {
        var go = GameObject.CreatePrimitive(type);
        Destroy(go.GetComponent<Collider>());
        go.transform.position = at;
        go.transform.localScale = size;
        var look = go.GetComponent<Renderer>();
        look.sharedMaterial = Material("Flash");
        look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var tint = new MaterialPropertyBlock();
        tint.SetColor("_BaseColor", colour);
        look.SetPropertyBlock(tint);
        return go;
    }

    // Sound ----------------------------------------------------------------------------------------------------

    public static void Sound(string name)
    {
        if (!me.sounds.TryGetValue(name, out var clip)) me.sounds[name] = clip = Make(name);
        me.speaker.pitch = Random.Range(.94f, 1.06f);
        me.speaker.PlayOneShot(clip);
    }

    static AudioClip Make(string name)
    {
        //                         seconds, from Hz, to Hz, noise, loudness
        switch (name)
        {
            case "swing": return Synth(name, .16f, 900, 300, .9f, .35f);
            case "bigswing": return Synth(name, .3f, 700, 160, .9f, .5f);
            case "enemyswing": return Synth(name, .22f, 400, 140, .9f, .35f);
            case "hit": return Synth(name, .14f, 420, 110, .5f, .8f);
            case "bighit": return Synth(name, .4f, 260, 45, .5f, 1);
            case "slam": return Synth(name, .45f, 140, 35, .6f, 1);
            case "hurt": return Synth(name, .25f, 300, 90, .4f, .9f);
            case "guard": return Synth(name, .1f, 700, 900, .2f, .3f);
            case "parry": return Synth(name, .5f, 1900, 1700, .1f, .7f);
            case "jump": return Synth(name, .14f, 300, 620, .2f, .3f);
            case "land": return Synth(name, .1f, 160, 70, .6f, .4f);
            case "dodge": return Synth(name, .2f, 500, 900, .85f, .35f);
            case "blink": return Synth(name, .22f, 2200, 500, .5f, .45f);
            case "barrier": return Synth(name, .45f, 500, 1000, .1f, .4f);
            case "airstep": return Synth(name, .35f, 400, 1800, .5f, .5f);
            case "fire": return Synth(name, .4f, 300, 90, .8f, .6f);
            case "blizzard": return Synth(name, .35f, 2400, 1300, .35f, .4f);
            case "thunder": return Synth(name, .55f, 200, 40, .85f, 1);
            case "cure": return Synth(name, .7f, 660, 1320, 0, .4f);
            case "orb": return Synth(name, .1f, 1200, 1500, 0, .25f);
            case "form": return Synth(name, .8f, 220, 1100, .15f, .6f);
            case "ready": return Synth(name, .3f, 880, 1320, 0, .35f);
            case "empty": return Synth(name, .15f, 220, 160, 0, .35f);
            case "vanish": return Synth(name, .4f, 500, 80, .7f, .4f);
            default: return Synth(name, .5f, 330, 440, 0, .4f);
        }
    }

    static AudioClip Synth(string name, float seconds, float from, float to, float noise, float loud)
    {
        const int rate = 44100;
        var data = new float[(int)(seconds * rate)];
        var random = new System.Random(name.Length * 31 + name[0]);
        float phase = 0, smooth = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)data.Length, hz = Mathf.Lerp(from, to, Mathf.Sqrt(t));
            phase += hz * 2 * Mathf.PI / rate;
            // Noise passed through a filter that follows the pitch gives the whoosh.
            smooth += ((float)random.NextDouble() * 2 - 1 - smooth) * Mathf.Clamp01(hz * 6 / rate);
            float fade = Mathf.Min(1, i / 200f) * (1 - t) * (1 - t);
            data[i] = Mathf.Clamp((Mathf.Sin(phase) * (1 - noise) * .6f + smooth * noise * 2.5f) * fade * loud, -1, 1);
        }
        var clip = AudioClip.Create(name, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}

public class RingFx : MonoBehaviour
{
    const int Points = 40;
    LineRenderer line;
    Color colour;
    float from, to, seconds, age;

    public static void Create(Vector3 at, Color colour, float from, float to, float seconds)
    {
        var line = Fx.Line("Ring", colour, Points);
        line.useWorldSpace = false;
        line.loop = true;
        for (int i = 0; i < Points; i++)
        {
            float a = i * 2 * Mathf.PI / Points;
            line.SetPosition(i, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
        }
        line.transform.position = at;
        var ring = line.gameObject.AddComponent<RingFx>();
        ring.line = line;
        ring.colour = colour;
        ring.from = from;
        ring.to = to;
        ring.seconds = seconds;
        ring.Show();
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= seconds) Destroy(gameObject); else Show();
    }

    void Show()
    {
        float t = age / seconds, grow = 1 - (1 - t) * (1 - t);
        transform.localScale = Vector3.one * Mathf.Lerp(from, to, grow);
        line.widthMultiplier = .16f * (1 - t * .7f);
        colour.a = 1 - t * t;
        line.startColor = line.endColor = colour;
    }
}

/// <summary>The see-through ball around the hero while his form blocks.</summary>
public class BarrierFx : MonoBehaviour
{
    const float Size = 1.45f;
    static readonly int Tint = Shader.PropertyToID("_BaseColor");
    readonly LineRenderer[] hoops = new LineRenderer[3];
    Renderer ball;
    MaterialPropertyBlock look;
    float grown, flash;

    public bool On;

    public static BarrierFx Create(Transform owner, Vector3 centre)
    {
        var b = new GameObject("Barrier").AddComponent<BarrierFx>();
        b.transform.SetParent(owner, false);
        b.transform.localPosition = centre;
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(b.transform, false);
        go.transform.localScale = Vector3.one * (Size * 2);
        b.ball = go.GetComponent<Renderer>();
        b.ball.sharedMaterial = Fx.Material("Glow");
        b.ball.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        b.look = new MaterialPropertyBlock();
        for (int i = 0; i < b.hoops.Length; i++)
        {
            var hoop = b.hoops[i] = Fx.Line("Hoop", Fx.Gold, 40);
            hoop.transform.SetParent(b.transform, false);
            hoop.useWorldSpace = false;
            hoop.loop = true;
            hoop.widthMultiplier = .05f;
            for (int k = 0; k < 40; k++) hoop.SetPosition(k, new Vector3(Mathf.Cos(k * Mathf.PI / 20), 0, Mathf.Sin(k * Mathf.PI / 20)) * Size);
        }
        b.Show();
        return b;
    }

    /// <summary>Lights up when something bounces off.</summary>
    public void Flash() => flash = 1;

    void LateUpdate()
    {
        grown = Mathf.MoveTowards(grown, On ? 1 : 0, Time.deltaTime * (On ? 12 : 7));
        flash = Mathf.MoveTowards(flash, 0, Time.deltaTime * 4);
        Show();
    }

    void Show()
    {
        bool any = grown > .01f;
        ball.enabled = any;
        foreach (var h in hoops) h.enabled = any;
        if (!any) return;
        transform.localScale = Vector3.one * (Mathf.Lerp(.5f, 1, grown) + flash * .08f);
        var c = Fx.Gold;
        c.a = (.14f + .02f * Mathf.Sin(Time.time * 9) + flash * .4f) * grown;
        look.SetColor(Tint, c);
        ball.SetPropertyBlock(look);
        c.a = (.6f + flash * .4f) * grown;
        for (int i = 0; i < hoops.Length; i++)
        {
            hoops[i].startColor = hoops[i].endColor = c;
            hoops[i].transform.localRotation = Quaternion.Euler(i * 60, Time.time * 140 + i * 50, i * 40);
        }
    }
}

/// <summary>The bright ribbon behind a swinging blade. Runs after the rig, so it follows this frame's pose.</summary>
[DefaultExecutionOrder(20)]
public class SwordTrail : MonoBehaviour
{
    const float Life = .15f;
    const int Steps = 5;       // extra slices between frames, so fast swings stay round
    struct Slice { public Vector3 low, high; public float time; }

    public bool On;
    public Color Tint = Fx.Blade;

    readonly List<Slice> slices = new List<Slice>();
    readonly List<Vector3> points = new List<Vector3>();
    readonly List<Color> colours = new List<Color>();
    readonly List<int> triangles = new List<int>();
    Transform blade;
    Mesh mesh;
    float low, high;

    public static SwordTrail Create(Transform blade, float low, float high)
    {
        var go = new GameObject("Sword trail", typeof(MeshFilter), typeof(MeshRenderer));
        var t = go.AddComponent<SwordTrail>();
        t.blade = blade;
        t.low = low;
        t.high = high;
        t.mesh = new Mesh { name = "Sword trail" };
        t.mesh.MarkDynamic();
        go.GetComponent<MeshFilter>().sharedMesh = t.mesh;
        var look = go.GetComponent<MeshRenderer>();
        look.sharedMaterial = Fx.Material("Glow");
        look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return t;
    }

    void LateUpdate()
    {
        if (blade == null) return;
        slices.RemoveAll(s => Time.time - s.time > Life);
        if (On) slices.Add(new Slice { low = blade.TransformPoint(0, low, 0), high = blade.TransformPoint(0, high, 0), time = Time.time });
        points.Clear();
        colours.Clear();
        triangles.Clear();
        for (int i = 0; i < slices.Count; i++)
        {
            Slice s0 = slices[Mathf.Max(0, i - 1)], s1 = slices[i], s2 = slices[Mathf.Min(slices.Count - 1, i + 1)], s3 = slices[Mathf.Min(slices.Count - 1, i + 2)];
            int steps = i == slices.Count - 1 ? 1 : Steps;
            for (int k = 0; k < steps; k++)
            {
                float u = k / (float)Steps, a = Mathf.Clamp01(1 - (Time.time - Mathf.Lerp(s1.time, s2.time, u)) / Life);
                points.Add(Curve(s0.low, s1.low, s2.low, s3.low, u));
                points.Add(Curve(s0.high, s1.high, s2.high, s3.high, u));
                colours.Add(new Color(Tint.r, Tint.g, Tint.b, a * a * .12f));
                colours.Add(new Color(Tint.r, Tint.g, Tint.b, a * .9f));
                int n = points.Count - 2;
                if (n > 0) triangles.AddRange(new[] { n - 2, n - 1, n, n, n - 1, n + 1 });
            }
        }
        mesh.Clear();
        if (points.Count < 4) return;
        mesh.SetVertices(points);
        mesh.SetColors(colours);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
    }

    static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u) =>
        .5f * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * (u * u) + (3 * b - a - 3 * c + d) * (u * u * u));
}
