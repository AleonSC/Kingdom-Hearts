using UnityEngine;

/// <summary>A plain enemy. Circles the player, waits for its turn, winds up, attacks. Can be staggered, launched and juggled.</summary>
[RequireComponent(typeof(CharacterController))]
public class Enemy : MonoBehaviour
{
    public class Kind
    {
        public string model;
        public float hp, speed, damage, scale, middle, height, radius;
        public float windup, strike, recover;       // seconds
        public float range, ring;                   // starts an attack within range; keeps this distance while waiting
        public float lunge;                         // metres jumped towards the player
        public float area;                          // attack radius
        public bool heavy;                          // only finishers and enough damage stagger it
        public int orbs;
    }

    public static readonly Kind Grunt = new Kind
    {
        model = "grunt", hp = 62, speed = 4.2f, damage = 9, scale = 1, middle = .62f, height = 1.25f, radius = .4f,
        windup = .55f, strike = .4f, recover = .7f, range = 3.4f, ring = 5, lunge = 3.2f, area = 1.15f, orbs = 2
    };
    public static readonly Kind Brute = new Kind
    {
        model = "brute", hp = 240, speed = 2.6f, damage = 22, scale = 1, middle = 1.1f, height = 2.2f, radius = .75f,
        windup = .95f, strike = .7f, recover = 1, range = 3, ring = 4.5f, lunge = 1, area = 3.1f, heavy = true, orbs = 6
    };

    enum State { Appear, Roam, Windup, Strike, Recover, Stagger, Launched, Down, Dead }

    public bool IsDead => state == State.Dead;
    public bool Grounded => body.isGrounded && state != State.Launched;
    public float Radius => kind.radius;
    public float Health01 => Mathf.Clamp01(hp / kind.hp);
    public string Title => kind.heavy ? "Brute" : "Grunt";
    public Vector3 Centre => transform.position + Vector3.up * kind.middle;
    public bool Attacking => state == State.Windup || state == State.Strike;

    Kind kind;
    State state;
    CharacterController body;
    Rig rig;
    Vector3 velocity;
    float hp, stateTime, cooldown, stagger, side, sideTime, hover;
    bool landed;

    public static Enemy Spawn(Kind kind, Vector3 at)
    {
        var go = new GameObject(kind.model) { layer = Game.CharacterLayer };
        go.transform.position = at;
        var e = go.AddComponent<Enemy>();
        e.Setup(kind);
        return e;
    }

    void Setup(Kind k)
    {
        kind = k;
        hp = k.hp;
        body = GetComponent<CharacterController>();
        body.height = k.height;
        body.radius = k.radius * .8f;
        body.skinWidth = .08f;
        body.center = Vector3.up * (k.height / 2 + .08f);
        rig = Rig.Create(transform, k.model, k.middle, k.heavy ? Gait.Brute : Gait.Grunt, k.scale);
        cooldown = Random.Range(.8f, 2.2f);
        side = Random.value < .5f ? -1 : 1;
        Fx.Burst(transform.position + Vector3.up * .4f, Fx.Dark, 24, 3, .3f);
        Fx.Ring(transform.position, Fx.Dark, .2f, kind.radius * 3, .5f);
        rig.Play("appear", Moves.Flinch, .5f, 0);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        stateTime += dt;
        cooldown -= dt;
        rig.Grounded = body.isGrounded && state != State.Launched && state != State.Dead;
        rig.LookAt = Game.Instance.Player.Centre;
        hover -= dt;
        stagger = Mathf.Max(0, stagger - dt * 6);
        var player = Game.Instance.Player;
        var to = player.Centre - Centre;
        to.y = 0;
        float distance = to.magnitude;
        var way = distance > .01f ? to / distance : transform.forward;

        switch (state)
        {
            case State.Appear:
                Brake(dt, 30);
                if (stateTime > .6f) Enter(State.Roam);
                break;
            case State.Roam: Roam(dt, way, distance, player); break;
            case State.Windup:
                Brake(dt, 30);
                if (stateTime < kind.windup * .8f) Face(way, 400 * dt);
                if (stateTime > kind.windup)
                {
                    Enter(State.Strike);
                    landed = false;
                    rig.Play("strike", kind.heavy ? Moves.Smash : Moves.Claw, 0, .04f);
                    velocity = transform.forward * (kind.lunge / .22f);
                    Fx.Sound("enemyswing");
                }
                break;
            case State.Strike:
                if (stateTime > .22f) Brake(dt, 60);
                if (!landed && stateTime > .1f) TryLand(player);
                if (stateTime > kind.strike) Enter(State.Recover);
                break;
            case State.Recover:
                Brake(dt, 30);
                rig.Locomotion(0, dt);
                if (stateTime > kind.recover) { cooldown = Random.Range(1f, 2.6f); Enter(State.Roam); }
                break;
            case State.Stagger:
                Brake(dt, 16);
                if (stateTime > .45f) Enter(State.Roam);
                break;
            case State.Launched:
                Brake(dt, 3);
                if (body.isGrounded && velocity.y <= 0 && stateTime > .08f)
                {
                    Enter(State.Down);
                    rig.Play("down", Moves.Down, 0, .12f);
                    Fx.Burst(transform.position, Fx.Dust, 8, 2.5f, .18f);
                }
                break;
            case State.Down:
                Brake(dt, 25);
                if (stateTime > .7f) Enter(State.Roam);
                break;
            case State.Dead:
                Brake(dt, 10);
                if (stateTime > .35f) Vanish();
                break;
        }
        if (state == State.Dead && stateTime > .35f) return;

        // A juggled enemy hangs for a moment after each hit, so air combos connect.
        velocity.y -= (hover > 0 ? 7 : 26) * dt;
        body.Move((velocity + Separation()) * dt);
        if (body.isGrounded && velocity.y < 0) velocity.y = -3;
    }

    void Roam(float dt, Vector3 way, float distance, Player player)
    {
        Face(way, 360 * dt);
        sideTime -= dt;
        if (sideTime <= 0) { sideTime = Random.Range(1.2f, 3f); side = -side; }

        bool ready = cooldown <= 0 && player.Current != Player.State.Dead && Game.Instance.MayAttack(this);
        if (ready && distance < kind.range)
        {
            Enter(State.Windup);
            rig.Play("windup", kind.heavy ? Moves.SmashReady : Moves.ClawReady, 0, .2f);
            if (kind.heavy) Fx.Ring(transform.position + way * 1.2f, Fx.Pain, kind.area, kind.area * .95f, kind.windup + .1f);
            else Fx.Burst(Centre + Vector3.up * .5f, Fx.Pain, 5, 1.5f, .14f);
            return;
        }
        // Come in to attack, otherwise circle at a distance.
        float want = ready ? 1 : Mathf.Clamp((distance - kind.ring) / 1.5f, -1, 1);
        var go = way * want;
        if (!ready) go += Vector3.Cross(Vector3.up, way) * (side * .55f);
        go = Vector3.ClampMagnitude(go, 1) * kind.speed * (ready ? 1 : .7f);
        var flat = Vector3.MoveTowards(new Vector3(velocity.x, 0, velocity.z), go, 20 * dt);
        velocity = new Vector3(flat.x, velocity.y, flat.z);
        rig.Locomotion(flat.magnitude / kind.speed, dt);
    }

    void TryLand(Player player)
    {
        if (kind.heavy)
        {
            // One ground pound that hits everything near its fists.
            landed = true;
            var at = transform.position + transform.forward * 1.2f;
            Fx.Ring(at, Fx.Dust, .4f, kind.area, .3f);
            Fx.Burst(at, Fx.Dust, 24, 6, .25f);
            Fx.Sound("slam");
            Game.Instance.Camera.Shake(.3f);
            var to = player.transform.position - at;
            if (to.y < 1.1f && new Vector2(to.x, to.z).magnitude < kind.area) player.TakeHit(kind.damage, this);
        }
        else if (stateTime < .32f && Vector3.Distance(Centre + transform.forward * .5f, player.Centre) < kind.area)
        {
            landed = true;
            player.TakeHit(kind.damage, this);
        }
    }

    /// <summary>Damage and knockback (metres per second, y is up).</summary>
    public void Hit(float damage, Vector3 push, bool finisher)
    {
        if (IsDead) return;
        hp -= damage;
        rig.Flash(.07f);
        if (hp <= 0) { Die(push); return; }

        stagger += damage;
        rig.Jolt(finisher ? 1 : .55f);
        if (kind.heavy)
        {
            // Heavy ones shrug off light hits, and only stumble from finishers or a long beating.
            if (!finisher && stagger < 55) return;
            stagger = 0;
            velocity = new Vector3(push.x, 0, push.z) * .45f;
            Enter(State.Stagger);
            rig.Play("flinch", Moves.Flinch, .6f, .03f);
            return;
        }
        velocity = push;
        bool up = push.y > 2.5f || !body.isGrounded;
        hover = finisher ? 0 : .5f;
        if (up)
        {
            Enter(State.Launched);
            rig.Play("launched", Moves.Launched, 0, .07f);
        }
        else
        {
            Enter(State.Stagger);
            rig.Play("flinch", Moves.Flinch, .45f, .03f);
        }
    }

    /// <summary>The player guarded this attack.</summary>
    public void Parried(Vector3 away)
    {
        velocity = away * (kind.heavy ? 3 : 7);
        cooldown = 2;
        Enter(State.Stagger);
        stateTime = -.5f;      // stays open for a counter
        rig.Play("flinch", Moves.Flinch, .9f, .03f);
    }

    void Die(Vector3 push)
    {
        velocity = push * (kind.heavy ? .3f : .8f);
        Enter(State.Dead);
        rig.Play("launched", Moves.Launched, 0, .05f);
        Fx.HitStop(.08f);
    }

    void Vanish()
    {
        Fx.Burst(Centre, Fx.Dark, 34, 5, .35f);
        Fx.Burst(Centre, Fx.Gold, 10, 4, .12f);
        Fx.Sound("vanish");
        for (int i = 0; i < kind.orbs; i++) Orb.Drop(Centre);
        Game.Instance.EnemyGone(this);
        Destroy(gameObject);
    }

    // Helpers --------------------------------------------------------------------------------------------------

    /// <summary>Keeps enemies from standing inside each other.</summary>
    Vector3 Separation()
    {
        var sum = Vector3.zero;
        foreach (var other in Game.Instance.Enemies)
        {
            if (other == this || other.IsDead) continue;
            var d = transform.position - other.transform.position;
            d.y = 0;
            float gap = Radius + other.Radius + .3f - d.magnitude;
            if (gap > 0) sum += (d.sqrMagnitude > .001f ? d.normalized : transform.right) * gap * 5;
        }
        return Vector3.ClampMagnitude(sum, 4);
    }

    void Enter(State next) { state = next; stateTime = 0; }

    void Brake(float dt, float rate)
    {
        var flat = Vector3.MoveTowards(new Vector3(velocity.x, 0, velocity.z), Vector3.zero, rate * dt);
        velocity = new Vector3(flat.x, velocity.y, flat.z);
    }

    void Face(Vector3 way, float maxDegrees) =>
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), maxDegrees);
}
