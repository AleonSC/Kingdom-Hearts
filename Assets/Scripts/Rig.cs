using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Animates a model made of separate jointed parts (hips, torso, head, arm_l, forearm_l, leg_l, shin_l, ...) in code.
/// Clips are text: "time part x,y,z part x,y,z; time ...". Angles are degrees, parts left out are at rest.
/// Limbs hang down at rest: -x swings them forward, +z lifts the right arm out sideways (-z the left one).
/// "root" turns the whole body about its middle and may pass 360. "up" moves it (x,y,z metres). "wrist" turns the weapon,
/// "wrist_l" the one in the left hand (it mirrors "wrist" if left out).
/// On top of the clips it keeps feet flat and planted, leans into turns, looks at things and swings loose parts (sway_*).
/// </summary>
public class Rig : MonoBehaviour
{
    static readonly string[] Names =
    {
        "root", "up", "hips", "torso", "head", "arm_l", "forearm_l", "arm_r", "forearm_r", "leg_l", "shin_l", "leg_r", "shin_r", "foot_l", "foot_r", "wrist", "wrist_l"
    };
    const int Root = 0, Up = 1, Hips = 2, Torso = 3, Head = 4, ArmL = 5, ForeL = 6, ArmR = 7, ForeR = 8, LegL = 9, ShinL = 10, LegR = 11, ShinR = 12, FootL = 13, FootR = 14, Wrist = 15, WristL = 16;
    // Which part takes over from which when a step is mirrored.
    static readonly int[] Mirror = { Root, Up, Hips, Torso, Head, ArmR, ForeR, ArmL, ForeL, LegR, ShinR, LegL, ShinL, FootR, FootL, WristL, Wrist };
    // Seconds each part runs behind the clip, so a swing travels from the body out to the blade.
    static readonly float[] Lag = { 0, 0, -.012f, -.012f, .012f, 0, .012f, 0, .01f, 0, 0, 0, 0, 0, 0, .014f, .014f };
    static readonly Vector3 WristRest = new Vector3(110, 0, 0);

    class Clip { public float[] times; public Vector3[][] poses, slopes; }
    static readonly Dictionary<string, Clip> Parsed = new Dictionary<string, Clip>();

    /// <summary>A loose part: its tip is a weight on a spring.</summary>
    class Sway
    {
        public Transform part;
        public Quaternion rest;
        public Vector3 axis, tip, speed, lastAnchor, lastGoal;
        public float length, spring, damping, weight, limit;
        public bool behind, started;    // behind: may not swing forward through the body
    }

    readonly Transform[] parts = new Transform[Names.Length];
    readonly Quaternion[] rest = new Quaternion[Names.Length];
    readonly Quaternion[] from = new Quaternion[Names.Length];
    readonly Vector3[] pose = new Vector3[Names.Length], other = new Vector3[Names.Length];
    readonly List<Sway> sways = new List<Sway>();
    Vector3 pivotRest, fromUp;
    Renderer[] renderers;
    Material[][] materials;
    Clip clip;
    Gait gait;
    string clipName;
    float time, length, blend, blendTime, phase, idlePhase, flash;
    float pace, bank, pitch, lastYaw, lastSpeed, gaze, ground = 1, ankle, crouch, crouchSpeed, jolt, joltSpeed;

    /// <summary>On the floor: feet are planted. Off it they hang loose.</summary>
    public bool Grounded = true;
    /// <summary>Head and shoulders turn towards this point while no clip is playing.</summary>
    public Vector3? LookAt;

    public Transform Weapon => parts[Wrist];
    public Transform LeftWeapon => parts[WristL];
    public string Playing => clipName;

    /// <summary>Loads Resources/Models/&lt;model&gt; under this object, with its feet at the origin.</summary>
    public static Rig Create(Transform parent, string model, float middle, Gait gait, float scale = 1)
    {
        var pivot = new GameObject("Rig").transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = Vector3.up * middle;
        var rig = pivot.gameObject.AddComponent<Rig>();
        rig.gait = gait;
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
        parts[Wrist].localPosition = new Vector3(.003f, -.235f, .02f);
        parts[WristL] = new GameObject("wrist_l").transform;
        parts[WristL].SetParent(parts[ForeL] != null ? parts[ForeL] : body, false);
        parts[WristL].localPosition = new Vector3(-.003f, -.235f, .02f);
        for (int i = 0; i < parts.Length; i++) rest[i] = parts[i] != null ? parts[i].localRotation : Quaternion.identity;
        rest[Wrist] = rest[WristL] = Quaternion.identity;
        if (parts[FootL] != null) ankle = parts[FootL].position.y - transform.parent.position.y;
        renderers = body.GetComponentsInChildren<Renderer>();
        materials = new Material[renderers.Length][];
        for (int i = 0; i < renderers.Length; i++) materials[i] = renderers[i].sharedMaterials;
        lastYaw = transform.parent.eulerAngles.y;
        idlePhase = Random.value;
        AddSways(body);
        Clear();
        for (int i = 0; i < from.Length; i++) from[i] = Quaternion.identity;
    }

    /// <summary>Lets every sway_* part of a model swing. Called for the body; call it again for a held weapon.</summary>
    public void AddSways(Transform model)
    {
        foreach (var t in model.GetComponentsInChildren<Transform>())
        {
            if (!t.name.StartsWith("sway_")) continue;
            var s = new Sway { part = t, rest = t.localRotation };
            if (t.name.StartsWith("sway_hair")) { s.axis = new Vector3(0, .1f, -1); s.length = .25f; s.spring = 300; s.damping = 15; s.limit = 20; }
            else if (t.name.StartsWith("sway_tail")) { s.axis = new Vector3(0, -1, -.15f); s.length = .2f; s.spring = 90; s.damping = 8; s.weight = 3; s.limit = 55; s.behind = true; }
            else if (t.name.StartsWith("sway_feeler")) { s.axis = new Vector3(0, 1, -.5f); s.length = .25f; s.spring = 170; s.damping = 7; s.limit = 32; }
            else { s.axis = Vector3.down; s.length = .13f; s.spring = 0; s.damping = 5; s.weight = 14; s.limit = 180; }
            s.axis = s.axis.normalized;
            sways.Add(s);
        }
    }

    // Clips ---------------------------------------------------------------------------------------------------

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
            bool left = false;
            for (int w = 1; w + 1 < words.Length; w += 2)
            {
                var n = words[w + 1].Split(',');
                left |= words[w] == "wrist_l";
                p[System.Array.IndexOf(Names, words[w])] = new Vector3(Number(n[0]), Number(n[1]), Number(n[2]));
            }
            if (!left) p[WristL] = new Vector3(p[Wrist].x, -p[Wrist].y, -p[Wrist].z);
        }
        SetSlopes(clip, false);
        return Parsed[text] = clip;
    }

    /// <summary>A looping clip from 0 to 1. With <paramref name="mirrored"/> the text holds one step (0 to under .5) and the other foot's is added.</summary>
    static Clip Loop(string text, bool mirrored)
    {
        string key = (mirrored ? "step " : "loop ") + text;
        if (Parsed.TryGetValue(key, out var clip)) return clip;
        var one = Parse(text);
        int n = one.times.Length, all = mirrored ? n * 2 : n;
        clip = new Clip { times = new float[all + 1], poses = new Vector3[all + 1][] };
        for (int k = 0; k < all; k++)
        {
            if (k < n) { clip.times[k] = one.times[k]; clip.poses[k] = one.poses[k]; continue; }
            clip.times[k] = one.times[k - n] + .5f;
            var p = clip.poses[k] = new Vector3[Names.Length];
            for (int i = 0; i < p.Length; i++)
            {
                var v = one.poses[k - n][Mirror[i]];
                p[i] = i == Up ? new Vector3(-v.x, v.y, v.z) : new Vector3(v.x, -v.y, -v.z);
            }
        }
        clip.times[all] = 1;
        clip.poses[all] = clip.poses[0];
        SetSlopes(clip, true);
        return Parsed[key] = clip;
    }

    static float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    /// <summary>Speeds at each key, so movement flows through keys instead of stopping at them, but never overshoots one.</summary>
    static void SetSlopes(Clip c, bool loop)
    {
        int last = c.times.Length - 1;
        c.slopes = new Vector3[last + 1][];
        for (int k = 0; k <= last; k++)
        {
            c.slopes[k] = new Vector3[Names.Length];
            if (last == 0 || !loop && (k == 0 || k == last)) continue;
            int a = k == 0 ? last - 1 : k - 1, b = k == last ? 1 : k + 1, mid = k == last ? 0 : k;
            float before = k == 0 ? 1 - c.times[a] : c.times[k] - c.times[a], after = k == last ? c.times[b] : c.times[b] - c.times[k];
            for (int i = 0; i < Names.Length; i++)
            {
                Vector3 p = c.poses[a][i], q = c.poses[mid][i], r = c.poses[b][i];
                c.slopes[k][i] = new Vector3(Slope(p.x, q.x, r.x, before, after), Slope(p.y, q.y, r.y, before, after), Slope(p.z, q.z, r.z, before, after));
            }
        }
    }

    static float Slope(float a, float b, float c, float before, float after)
    {
        float s = (b - a) / before, t = (c - b) / after;
        return s * t <= 0 ? 0 : 3 * (before + after) / ((2 * after + before) / s + (after + 2 * before) / t);
    }

    /// <summary>Reads a clip at time t. <paramref name="lag"/> scales the per-part delays.</summary>
    static void Sample(Clip c, float t, Vector3[] into, float lag)
    {
        int last = c.times.Length - 1;
        for (int i = 0; i < into.Length; i++)
        {
            float at = Mathf.Clamp(t - Lag[i] * lag, 0, c.times[last]);
            int k = 0;
            while (k < last - 1 && c.times[k + 1] <= at) k++;
            if (last == 0) { into[i] = c.poses[0][i]; continue; }
            float span = c.times[k + 1] - c.times[k], u = (at - c.times[k]) / span, u2 = u * u, u3 = u2 * u;
            into[i] = c.poses[k][i] * (2 * u3 - 3 * u2 + 1) + c.slopes[k][i] * ((u3 - 2 * u2 + u) * span)
                    + c.poses[k + 1][i] * (3 * u2 - 2 * u3) + c.slopes[k + 1][i] * ((u3 - u2) * span);
        }
    }

    /// <summary>Starts a clip, stretched to last <paramref name="seconds"/> (0 keeps its own length). It holds its last pose.</summary>
    public void Play(string name, string text, float seconds = 0, float fade = .07f)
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
    public void Locomotion(float speed, float dt)
    {
        if (clipName != null) { StartBlend(.2f); clipName = null; clip = null; pace = speed; }
        pace = Mathf.Lerp(pace, Mathf.Clamp01(speed), 1 - Mathf.Exp(-14 * dt));
        float moving = Mathf.Clamp01(pace / .25f), running = Mathf.Clamp01((pace - .3f) / .55f);
        idlePhase = Wrap(idlePhase + dt * gait.idleRate);
        phase = moving > .02f ? Wrap(phase + dt * Mathf.Lerp(gait.walkRate, gait.runRate, pace)) : 0;

        Sample(Loop(gait.idle, false), idlePhase, pose, 0);
        if (moving > .02f)
        {
            Mix(Loop(gait.walk, true), phase, moving);
            if (running > 0) Mix(Loop(gait.run, true), phase, moving * running);
            // Arms with a sword swing less.
            if (gait.armed) Carry(ArmR, ForeR, 1, moving);
            if (gait.dual) Carry(ArmL, ForeL, -1, moving);
        }
        if (gait.armed) pose[Wrist] = pose[WristL] = new Vector3(Mathf.Lerp(gait.wrist, gait.runWrist, moving), 0, 0);

        // Lean into turns, forward when speeding up and back when braking.
        float yaw = transform.parent.eulerAngles.y, turn = Mathf.Clamp(Turn(yaw - lastYaw) / Mathf.Max(dt, .001f), -500, 500);
        float push = Mathf.Clamp((pace - lastSpeed) / Mathf.Max(dt, .001f), -6, 6), ease = 1 - Mathf.Exp(-9 * dt);
        lastYaw = yaw;
        lastSpeed = pace;
        bank = Mathf.Lerp(bank, -turn * .035f * pace * gait.lean, ease);
        pitch = Mathf.Lerp(pitch, push * 2.2f * gait.lean, ease);
        pose[Root] += new Vector3(pitch, 0, bank);

        float want = 0;
        if (LookAt.HasValue)
        {
            var to = LookAt.Value - transform.position;
            float off = Turn(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg - yaw);
            if (Mathf.Abs(off) < 110) want = Mathf.Clamp(off, -75, 75);
        }
        gaze = Mathf.Lerp(gaze, want, 1 - Mathf.Exp(-8 * dt));
        pose[Head].y += gaze * .6f;
        pose[Torso].y += gaze * .25f;
    }

    void Carry(int arm, int fore, float side, float moving)
    {
        pose[arm] = Vector3.Lerp(pose[arm], new Vector3(gait.carry.x, 0, gait.carry.z * side), gait.stiff * moving);
        pose[fore] = Vector3.Lerp(pose[fore], new Vector3(gait.carryElbow, 0, 0), Mathf.Min(1, gait.stiff + .2f) * moving);
    }

    /// <summary>Carries on from exactly where another body is, for swapping one model for another.</summary>
    public void TakeOver(Rig old)
    {
        for (int i = 0; i < parts.Length; i++)
        {
            pose[i] = old.pose[i];
            from[i] = old.from[i];
            if (parts[i] != null && old.parts[i] != null) parts[i].localRotation = rest[i] * Quaternion.Inverse(old.rest[i]) * old.parts[i].localRotation;
        }
        parts[Root].localPosition = old.parts[Root].localPosition;
        clip = old.clip; clipName = old.clipName; time = old.time; length = old.length;
        blend = old.blend; blendTime = old.blendTime; fromUp = old.fromUp;
        phase = old.phase; idlePhase = old.idlePhase; pace = old.pace; lastSpeed = old.lastSpeed; lastYaw = old.lastYaw;
        bank = old.bank; pitch = old.pitch; gaze = old.gaze; ground = old.ground;
        crouch = old.crouch; crouchSpeed = old.crouchSpeed; jolt = old.jolt; joltSpeed = old.joltSpeed;
        Grounded = old.Grounded;
        LookAt = old.LookAt;
        foreach (var s in sways) s.started = false;
    }

    void Mix(Clip c, float t, float weight)
    {
        Sample(c, t, other, 0);
        for (int i = 0; i < pose.Length; i++) pose[i] = Vector3.Lerp(pose[i], other[i], weight);
    }

    static float Wrap(float f) => f - (int)f;
    static float Turn(float degrees) { degrees %= 360; return degrees > 180 ? degrees - 360 : degrees < -180 ? degrees + 360 : degrees; }

    /// <summary>Knees give way for a moment (landing). 1 is a hard one.</summary>
    public void Land(float strength) => crouchSpeed += strength * 13;

    /// <summary>A short jerk through the upper body, on top of whatever is playing.</summary>
    public void Jolt(float strength) => joltSpeed -= strength * 420;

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

    void Clear() { for (int i = 0; i < pose.Length; i++) pose[i] = Vector3.zero; pose[Wrist] = pose[WristL] = WristRest; }

    void StartBlend(float seconds)
    {
        for (int i = 0; i < parts.Length; i++)
            if (parts[i] != null) from[i] = Quaternion.Inverse(rest[i]) * parts[i].localRotation;
        fromUp = parts[Root].localPosition - pivotRest;
        blend = 0;
        blendTime = seconds;
    }

    // Putting it on the model -----------------------------------------------------------------------------------

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (flash > 0 && (flash -= dt) <= 0) SetFlash(false);
        if (clip != null)
        {
            time += dt;
            float end = clip.times[clip.times.Length - 1];
            Sample(clip, length > 0 ? time / length * end : time, pose, 1);
        }
        Spring(ref crouch, ref crouchSpeed, 260, 22, dt);
        Spring(ref jolt, ref joltSpeed, 420, 20, dt);

        blend += dt;
        float b = blendTime > 0 ? Mathf.Clamp01(blend / blendTime) : 1;
        b = b * b * (3 - 2 * b);
        float give = clip == null ? Mathf.Clamp(crouch, 0, 1) : 0;
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] == null) continue;
            var p = pose[i];
            if (i == LegL || i == LegR) p.x -= give * 48;
            else if (i == ShinL || i == ShinR) p.x += give * 88;
            else if (i == Torso) p.x += give * 24 + jolt;
            else if (i == Head) p.x += jolt * .7f - give * 14;
            else if (i == ArmL) p.z -= give * 30;
            else if (i == ArmR) p.z += give * 24;
            var q = Quaternion.Euler(p);
            parts[i].localRotation = rest[i] * (b < 1 ? Quaternion.Slerp(from[i], q, b) : q);
        }
        parts[Root].localPosition = pivotRest + Vector3.Lerp(fromUp, pose[Up], b);
        if (parts[FootL] != null && parts[FootR] != null) PlantFeet(dt);
        foreach (var s in sways) Swing(s, dt);
    }

    static void Spring(ref float value, ref float speed, float stiffness, float damping, float dt)
    {
        for (int n = Mathf.Max(1, Mathf.Min(8, (int)(dt * 120) + 1)), i = 0; i < n; i++)
        {
            speed += (-value * stiffness - speed * damping) * (dt / n);
            value += speed * (dt / n);
        }
    }

    /// <summary>Keeps the feet out of the floor and, when they are near it, on it with flat soles.</summary>
    void PlantFeet(float dt)
    {
        ground = Mathf.MoveTowards(ground, Grounded ? 1 : 0, dt * 10);
        float upright = Mathf.Clamp01(((transform.rotation * Vector3.up).y - .6f) * 4) * ground;
        if (upright <= 0) return;
        float floor = transform.parent.position.y + ankle;
        float low = Mathf.Min(parts[FootL].position.y, parts[FootR].position.y) - floor;
        // Runs keep a little of their bounce. In clips the feet settle onto the floor unless the clip leaves it on purpose.
        float settle = low < 0 ? 1 : clip == null ? 1 - .48f * pace : Mathf.Clamp01((.26f - low) / .14f);
        parts[Root].localPosition += Vector3.down * (low * settle * upright);
        PlantFoot(LegL, ShinL, FootL, floor, upright);
        PlantFoot(LegR, ShinR, FootR, floor, upright);
    }

    void PlantFoot(int leg, int shin, int foot, float floor, float weight)
    {
        Transform hip = parts[leg], knee = parts[shin], sole = parts[foot];
        float gap = sole.position.y - floor, near = weight * Mathf.Clamp01((.15f - gap) / .08f) * (clip == null ? 1 - pace : 1);
        if (gap < 0) near = weight;
        if (near > 0 && Mathf.Abs(gap) > .002f)
        {
            // Bend or stretch the knee until the ankle is as far from the hip as the spot on the floor, then turn the leg to it.
            var spot = sole.position + Vector3.down * (gap * near);
            float thigh = Vector3.Distance(hip.position, knee.position), calf = Vector3.Distance(knee.position, sole.position);
            float now = Vector3.Distance(hip.position, sole.position), want = Mathf.Clamp(Vector3.Distance(hip.position, spot), Mathf.Abs(thigh - calf) + .02f, (thigh + calf) * .998f);
            knee.localRotation = knee.localRotation * Quaternion.AngleAxis(Bend(thigh, calf, now) - Bend(thigh, calf, want), Vector3.right);
            hip.rotation = Quaternion.FromToRotation(sole.position - hip.position, spot - hip.position) * hip.rotation;
        }
        // A flat sole near the floor, a relaxed ankle above it.
        var ahead = sole.rotation * Vector3.forward;
        ahead.y = 0;
        if (ahead.sqrMagnitude < .01f) return;
        float flat = weight * Mathf.Clamp01(1 - (sole.position.y - floor) / .2f);
        sole.rotation = Quaternion.Slerp(sole.rotation, Quaternion.LookRotation(ahead) * Quaternion.Euler(pose[foot]), flat);
    }

    /// <summary>Inside angle of the knee, in degrees, for a hip-to-ankle distance.</summary>
    static float Bend(float a, float b, float across) => Mathf.Acos(Mathf.Clamp((a * a + b * b - across * across) / (2 * a * b), -1, 1)) * Mathf.Rad2Deg;

    static void Swing(Sway s, float dt)
    {
        if (s.part == null) return;
        var hold = s.part.parent.rotation * s.rest;
        var anchor = s.part.position;
        var goal = anchor + hold * s.axis * s.length;
        if (!s.started || (anchor - s.lastAnchor).sqrMagnitude > 9) { s.started = true; s.tip = goal; s.speed = Vector3.zero; s.lastAnchor = anchor; s.lastGoal = goal; }
        if (dt > 0)
        {
            int n = Mathf.Max(1, Mathf.Min(10, (int)(dt * 120) + 1));
            float h = dt / n;
            var carried = (anchor - s.lastAnchor) * (.8f / dt);     // the air it moves through is mostly carried along
            for (int i = 1; i <= n; i++)
            {
                Vector3 a = Vector3.Lerp(s.lastAnchor, anchor, i / (float)n), g = Vector3.Lerp(s.lastGoal, goal, i / (float)n), was = s.tip;
                s.speed += ((g - s.tip) * s.spring + Vector3.down * s.weight - (s.speed - carried) * s.damping) * h;
                var way = s.tip + s.speed * h - a;
                var rest = g - a;
                if (way.sqrMagnitude < 1e-6f || rest.sqrMagnitude < 1e-6f) way = goal - anchor;
                if (s.behind)
                {
                    var local = Quaternion.Inverse(hold) * way;
                    if (local.z > 0) { local.z = 0; if (local.y > -.01f) local.y = -.01f; way = hold * local; }
                }
                if (s.limit < 180) way = Vector3.RotateTowards(rest, way, s.limit * Mathf.Deg2Rad, 0);
                s.tip = a + way.normalized * s.length;
                s.speed = Vector3.ClampMagnitude((s.tip - was) / h, 30);
            }
            s.lastAnchor = anchor;
            s.lastGoal = goal;
        }
        s.part.rotation = Quaternion.FromToRotation(hold * s.axis, s.tip - anchor) * hold;
    }
}
