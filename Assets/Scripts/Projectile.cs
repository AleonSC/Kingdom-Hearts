using UnityEngine;

/// <summary>Fire (one homing ball that bursts) and Blizzard (a fan of piercing shards).</summary>
public class Projectile : MonoBehaviour
{
    Vector3 velocity;
    Enemy target;
    Color colour;
    float damage, blast, life, turn;

    public static void Fire(Vector3 at, Vector3 way, Enemy target) => Make(at, way * 20, target, Fx.Flame, .42f, 20, 2.2f, 1.4f, 260);

    public static void Blizzard(Vector3 at, Vector3 way)
    {
        for (int i = -2; i <= 2; i++) Make(at, Quaternion.Euler(0, i * 9, 0) * way * 26, null, Fx.Ice, .22f, 9, 0, .6f, 0);
    }

    static void Make(Vector3 at, Vector3 velocity, Enemy target, Color colour, float size, float damage, float blast, float life, float turn)
    {
        var go = Fx.Shape(PrimitiveType.Sphere, colour, at, Vector3.one * size);
        go.name = "Magic";
        var p = go.AddComponent<Projectile>();
        p.velocity = velocity;
        p.target = target;
        p.colour = colour;
        p.damage = damage;
        p.blast = blast;
        p.life = life;
        p.turn = turn;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        life -= dt;
        if (target != null && !target.IsDead)
            velocity = Vector3.RotateTowards(velocity, (target.Centre - transform.position).normalized * velocity.magnitude, turn * Mathf.Deg2Rad * dt, 0);
        transform.position += velocity * dt;
        Fx.Burst(transform.position, colour, 1, .6f, transform.localScale.x * .6f);

        foreach (var e in Game.Instance.Enemies)
        {
            if (e.IsDead || Vector3.Distance(e.Centre, transform.position) > e.Radius + .45f) continue;
            End(e);
            return;
        }
        var p = transform.position;
        if (life <= 0 || p.y < 0 || Mathf.Abs(p.x) > Game.HalfSize || Mathf.Abs(p.z) > Game.HalfSize) End(null);
    }

    void End(Enemy hit)
    {
        var push = new Vector3(velocity.x, 0, velocity.z).normalized;
        if (blast > 0)
        {
            Fx.Ring(transform.position, colour, .3f, blast, .25f);
            Fx.Burst(transform.position, colour, 26, 6, .28f);
            foreach (var e in Game.Instance.Enemies)
                if (!e.IsDead && Vector3.Distance(e.Centre, transform.position) < blast + e.Radius) e.Hit(damage, push * 3 + Vector3.up * 3.5f, false);
        }
        else
        {
            Fx.Burst(transform.position, colour, 8, 4, .16f);
            if (hit != null) hit.Hit(damage, push * 2.5f, false);
        }
        if (hit != null) { Fx.Sound("hit"); Fx.HitStop(.03f); }
        Destroy(gameObject);
    }
}

/// <summary>Healing ball dropped by a beaten enemy. Bounces, then flies to the player.</summary>
public class Orb : MonoBehaviour
{
    const float Healing = 3;
    Vector3 velocity;
    float age;

    public static void Drop(Vector3 at)
    {
        var go = Fx.Shape(PrimitiveType.Sphere, Fx.Heal, at, Vector3.one * .2f);
        go.name = "HP orb";
        var side = Random.insideUnitSphere * 4;
        go.AddComponent<Orb>().velocity = new Vector3(side.x, Random.Range(4f, 7f), side.z);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        var player = Game.Instance.Player;
        var to = player.Centre - transform.position;
        if (age > .7f && to.magnitude < 5) velocity = to.normalized * Mathf.Lerp(6, 18, (age - .7f) * 2);
        else
        {
            velocity.y -= 18 * dt;
            if (transform.position.y < .15f && velocity.y < 0) velocity = new Vector3(velocity.x * .6f, -velocity.y * .5f, velocity.z * .6f);
        }
        var p = transform.position + velocity * dt;
        float edge = Game.HalfSize - .3f;
        transform.position = new Vector3(Mathf.Clamp(p.x, -edge, edge), Mathf.Max(.12f, p.y), Mathf.Clamp(p.z, -edge, edge));
        if (age > .7f && to.magnitude < .7f && player.Current != Player.State.Dead)
        {
            player.Heal(Healing);
            Fx.Burst(transform.position, Fx.Heal, 5, 2, .1f);
            Fx.Sound("orb");
            Destroy(gameObject);
        }
        else if (age > 14) Destroy(gameObject);
    }
}
