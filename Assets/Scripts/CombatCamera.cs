using UnityEngine;

/// <summary>Third-person camera with lock-on. Runs on real time so hit-stop and slow motion don't slow it down.</summary>
public class CombatCamera : MonoBehaviour
{
    public float distance = 5.6f;
    public float aimDistance = 3.4f;
    public float height = 1.35f;
    public float lockRange = 24;

    public Enemy Locked { get; private set; }
    public Vector3 Forward => Quaternion.Euler(0, yaw, 0) * Vector3.forward;

    Player player;
    Vector3 focus;
    float yaw, pitch = 14, zoom, shake, sinceLook;

    public void Follow(Player p)
    {
        player = p;
        focus = p.transform.position;
        yaw = p.transform.eulerAngles.y;
        zoom = distance;
        Place(1);
    }

    public void Shake(float amount) => shake = Mathf.Max(shake, amount);

    /// <summary>Turns stick input into a direction on the ground, seen from the camera.</summary>
    public Vector3 Flat(Vector2 stick) => Quaternion.Euler(0, yaw, 0) * new Vector3(stick.x, 0, stick.y);

    /// <summary>The enemy nearest the middle of the screen.</summary>
    public Enemy InSight(float range, Enemy except = null)
    {
        Enemy best = null;
        float bestAngle = 40;
        foreach (var e in Game.Instance.Enemies)
        {
            if (e.IsDead || e == except || Vector3.Distance(e.Centre, player.Centre) > range) continue;
            float angle = Vector3.Angle(transform.forward, e.Centre - transform.position);
            if (angle < bestAngle) { bestAngle = angle; best = e; }
        }
        return best;
    }

    void LateUpdate()
    {
        if (player == null) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        UpdateLock();

        var look = GameInput.Look;
        sinceLook = look.sqrMagnitude > .0001f ? 0 : sinceLook + dt;
        if (Locked != null && !player.Aiming)
        {
            // Look past the player at the target, from slightly above.
            var to = Locked.Centre - player.Centre;
            float gap = new Vector2(to.x, to.z).magnitude;
            if (gap > 1) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-5 * dt));
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(15 - to.y * 5, -8, 30), 1 - Mathf.Exp(-4 * dt));
        }
        else
        {
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -20, 65);
            // Left alone, the camera slowly swings round with a player who runs sideways.
            if (sinceLook > .8f && !player.Aiming) yaw += GameInput.Move.x * 38 * dt;
        }
        Place(dt);
    }

    void UpdateLock()
    {
        if (Locked != null && (Locked.IsDead || Vector3.Distance(Locked.Centre, player.Centre) > lockRange + 4))
            Locked = Locked.IsDead ? Nearest() : null;      // move on to the next enemy
        if (GameInput.LockOn) Locked = Locked != null ? null : InSight(lockRange) ?? Nearest();
        int step = GameInput.SwitchTarget;
        if (Locked != null && step != 0) Locked = Beside(step) ?? Locked;
    }

    Enemy Nearest()
    {
        Enemy best = null;
        float bestDistance = lockRange;
        foreach (var e in Game.Instance.Enemies)
        {
            float d = Vector3.Distance(e.Centre, player.Centre);
            if (!e.IsDead && d < bestDistance) { bestDistance = d; best = e; }
        }
        return best;
    }

    /// <summary>The next enemy to the left (-1) or right (1) of the locked one.</summary>
    Enemy Beside(int step)
    {
        Enemy best = null;
        float bestAngle = 180;
        var from = Locked.Centre - transform.position;
        foreach (var e in Game.Instance.Enemies)
        {
            if (e.IsDead || e == Locked) continue;
            float angle = Vector3.SignedAngle(from, e.Centre - transform.position, Vector3.up) * step;
            if (angle > 0 && angle < bestAngle) { bestAngle = angle; best = e; }
        }
        return best;
    }

    void Place(float dt)
    {
        bool aim = player.Aiming;
        // Follows sideways at once and up and down softly, so jumps don't jolt the view.
        var want = player.transform.position;
        if (Locked != null && !aim) want += Vector3.ClampMagnitude(Locked.Centre - player.Centre, 8) * .22f;
        float soft = 1 - Mathf.Exp(-14 * dt), softY = 1 - Mathf.Exp(-7 * dt);
        focus = new Vector3(Mathf.Lerp(focus.x, want.x, soft), Mathf.Lerp(focus.y, want.y, softY), Mathf.Lerp(focus.z, want.z, soft));
        zoom = Mathf.Lerp(zoom, aim ? aimDistance : distance, 1 - Mathf.Exp(-10 * dt));

        var turn = Quaternion.Euler(pitch, yaw, 0);
        var pivot = focus + Vector3.up * height + (aim ? turn * Vector3.right * .8f : Vector3.zero);
        var back = turn * Vector3.back;
        // Come closer rather than pass through the walls or the floor.
        float far = zoom, edge = Game.HalfSize - .4f;
        if (Mathf.Abs(back.x) > .001f) far = Mathf.Min(far, (edge - Mathf.Sign(back.x) * pivot.x) / Mathf.Abs(back.x));
        if (Mathf.Abs(back.z) > .001f) far = Mathf.Min(far, (edge - Mathf.Sign(back.z) * pivot.z) / Mathf.Abs(back.z));
        if (back.y < -.001f) far = Mathf.Min(far, (pivot.y - .3f) / -back.y);
        far = Mathf.Max(far, 1);

        shake = Mathf.MoveTowards(shake, 0, dt * 1.6f);
        var jolt = Random.insideUnitSphere * (shake * shake * .6f);
        transform.position = pivot + back * far + jolt;
        transform.rotation = turn;
    }
}
