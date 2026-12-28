using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Animates a model made of separate jointed parts (hips, torso, head, arm_l, forearm_l, leg_l, shin_l, ...) in code.
/// Clips are text: "time part x,y,z part x,y,z; time ...". Angles are degrees, parts left out are at rest.
/// Limbs hang down at rest: -x swings them forward, +z lifts the right arm out sideways (-z the left one).
/// "root" turns the whole body about its middle and may pass 360. "up" moves it (x,y,z metres). "wrist" turns the weapon.
/// </summary>
public class Rig : MonoBehaviour
{
    static readonly string[] Names =
    {
        "root", "up", "hips", "torso", "head", "arm_l", "forearm_l", "arm_r", "forearm_r", "leg_l", "shin_l", "leg_r", "shin_r", "wrist"
    };
    const int Root = 0, Up = 1, Hips = 2, Torso = 3, Head = 4, ArmL = 5, ForeL = 6, ArmR = 7, ForeR = 8, LegL = 9, ShinL = 10, LegR = 11, ShinR = 12, Wrist = 13;
    static readonly Vector3 WristRest = new Vector3(110, 0, 0);

    class Clip { public float[] times; public Vector3[][] poses; }
    static readonly Dictionary<string, Clip> Parsed = new Dictionary<string, Clip>();

    readonly Transform[] parts = new Transform[Names.Length];
    readonly Quaternion[] rest = new Quaternion[Names.Length];
    readonly Quaternion[] from = new Quaternion[Names.Length];
    readonly Vector3[] pose = new Vector3[Names.Length];
    Vector3 pivotRest, fromUp;
    Renderer[] renderers;
    Material[][] materials;
    Clip clip;
    string clipName;
    float time, length, blend, blendTime, phase, flash;

    public Transform Weapon => parts[Wrist];
    public string Playing => clipName;

    /// <summary>Loads Resources/Models/&lt;model&gt; under this object, with its feet at the origin.</summary>
    public static Rig Create(Transform parent, string model, float middle, float scale = 1)
    {
        var pivot = new GameObject("Rig").transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = Vector3.up * middle;
        var rig = pivot.gameObject.AddComponent<Rig>();
        var body = LoadModel(model, pivot);
        body.localPosition = Vector3.down * middle;
        body.localScale = Vector3.one * scale;
        rig.Setup(pivot, body);
        return rig;
    }

    public static Transform LoadModel(string model, Transform parent)
    {
        var holder = new GameObject(model).transform;
        holder.SetParent(parent, false);
        var prefab = Resources.Load<GameObject>("Models/" + model);
        if (prefab != null) Instantiate(prefab, holder, false);
        else Debug.LogError($"Models/{model} did not load. Check that the glTFast package is installed, then reimport Assets/Resources/Models.");
        return holder;
    }

    void Setup(Transform pivot, Transform body)
    {
        pivotRest = pivot.localPosition;
        parts[Root] = pivot;
        foreach (var t in body.GetComponentsInChildren<Transform>())
        {
            int i = System.Array.IndexOf(Names, t.name);
            if (i > Up && i < Wrist) parts[i] = t;
        }
        parts[Wrist] = new GameObject("wrist").transform;
        parts[Wrist].SetParent(parts[ForeR] != null ? parts[ForeR] : body, false);
        parts[Wrist].localPosition = new Vector3(.015f, -.24f, .02f);
        for (int i = 0; i < parts.Length; i++) rest[i] = parts[i] != null ? parts[i].localRotation : Quaternion.identity;
        rest[Wrist] = Quaternion.identity;
        renderers = body.GetComponentsInChildren<Renderer>();
        materials = new Material[renderers.Length][];
        for (int i = 0; i < renderers.Length; i++) materials[i] = renderers[i].sharedMaterials;
        Clear();
        for (int i = 0; i < from.Length; i++) from[i] = Quaternion.identity;
    }

    static Clip Parse(string text)
    {
        if (Parsed.TryGetValue(text, out var clip)) return clip;
        var keys = text.Split(';');
        clip = new Clip { times = new float[keys.Length], poses = new Vector3[keys.Length][] };
        for (int k = 0; k < keys.Length; k++)
        {
            var words = keys[k].Split(new[] { ' ', '\n', '\r', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
            clip.times[k] = Number(words[0]);
            var p = clip.poses[k] = new Vector3[Names.Length];
            p[Wrist] = WristRest;
            for (int w = 1; w + 1 < words.Length; w += 2)
            {
                var n = words[w + 1].Split(',');
                p[System.Array.IndexOf(Names, words[w])] = new Vector3(Number(n[0]), Number(n[1]), Number(n[2]));
            }
        }
        return Parsed[text] = clip;
    }

    static float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    /// <summary>Starts a clip, stretched to last <paramref name="seconds"/> (0 keeps its own length). It holds its last pose.</summary>
    public void Play(string name, string text, float seconds = 0, float fade = .06f)
    {
        StartBlend(fade);
        clipName = name;
        clip = Parse(text);
        time = 0;
        length = seconds;
    }

    /// <summary>Same as Play, but does nothing if that clip is already on.</summary>
    public void Hold(string name, string text, float fade = .1f)
    {
        if (clipName != name) Play(name, text, 0, fade);
    }

    /// <summary>Back to idle, walk or run, depending on speed (0 to 1).</summary>
    public void Locomotion(float speed, float dt, float cadence = 13)
    {
        if (clipName != null) { StartBlend(.12f); clipName = null; clip = null; }
        phase += dt * cadence * Mathf.Lerp(.55f, 1, speed) * (speed > .02f ? 1 : 0);
        Clear();
        float s = Mathf.Sin(phase), c = Mathf.Cos(phase), idle = 1 - Mathf.Clamp01(speed * 3), run = 1 - idle, breath = Mathf.Sin(Time.time * 2.2f);
        float swing = Mathf.Lerp(26, 52, speed);
        pose[LegL] = new Vector3(-s * swing * run - 16 * idle, -10 * idle, -4 * idle);
        pose[LegR] = new Vector3(s * swing * run + 12 * idle, 16 * idle, 6 * idle);
        pose[ShinL] = new Vector3((10 + 75 * speed * Mathf.Max(0, c)) * run + 20 * idle, 0, 0);
        pose[ShinR] = new Vector3((10 + 75 * speed * Mathf.Max(0, -c)) * run + 14 * idle, 0, 0);
        pose[ArmL] = new Vector3(s * 45 * run - 8 * idle, 0, -10 - 8 * idle);
        pose[ArmR] = new Vector3((22 - s * 24) * run + 6 * idle, 0, 16 + breath * idle);
        pose[ForeL] = new Vector3(-70 * speed * run - 35 * idle, 0, 0);
        pose[ForeR] = new Vector3(-22 * run - 34 * idle, 0, 0);
        pose[Torso] = new Vector3(16 * speed * run + (5 + breath * 1.2f) * idle, -s * 7 * run + 14 * idle, 0);
        pose[Head] = new Vector3(-10 * speed * run - 3 * idle, -12 * idle, 0);
        pose[Up] = new Vector3(0, -.03f - .035f * Mathf.Cos(phase * 2) * run * speed, 0);
        pose[Wrist] = new Vector3(118, 0, 0);
    }

    public void Flash(float seconds) { flash = seconds; SetFlash(true); }

    void SetFlash(bool on)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            var m = materials[i];
            if (on) { m = new Material[m.Length]; for (int j = 0; j < m.Length; j++) m[j] = Fx.FlashMaterial; }
            renderers[i].sharedMaterials = m;
        }
    }

    void Clear() { for (int i = 0; i < pose.Length; i++) pose[i] = Vector3.zero; pose[Wrist] = WristRest; }

    void StartBlend(float seconds)
    {
        for (int i = 0; i < parts.Length; i++)
            if (parts[i] != null) from[i] = Quaternion.Inverse(rest[i]) * parts[i].localRotation;
        fromUp = parts[Root].localPosition - pivotRest;
        blend = 0;
        blendTime = seconds;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (flash > 0 && (flash -= dt) <= 0) SetFlash(false);
        if (clip != null)
        {
            time += dt;
            float end = clip.times[clip.times.Length - 1], t = length > 0 ? time / length * end : time;
            int k = 0;
            while (k < clip.times.Length - 1 && clip.times[k + 1] <= t) k++;
            int n = Mathf.Min(k + 1, clip.times.Length - 1);
            float u = n == k ? 0 : Mathf.Clamp01((t - clip.times[k]) / (clip.times[n] - clip.times[k]));
            u = u * u * (3 - 2 * u);
            for (int i = 0; i < pose.Length; i++) pose[i] = Vector3.LerpUnclamped(clip.poses[k][i], clip.poses[n][i], u);
        }
        blend += dt;
        float b = blendTime > 0 ? Mathf.Clamp01(blend / blendTime) : 1;
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] == null) continue;
            var q = Quaternion.Euler(pose[i]);
            parts[i].localRotation = rest[i] * (b < 1 ? Quaternion.Slerp(from[i], q, b) : q);
        }
        parts[Root].localPosition = pivotRest + Vector3.Lerp(fromUp, pose[Up], b);
    }
}
