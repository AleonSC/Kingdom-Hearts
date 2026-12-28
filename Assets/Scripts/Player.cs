using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Movement and combat for the hero: run, double jump, glide, roll, air dash, guard, combos, magic, airstep.
/// His form carries two swords with their own moves, blinks instead of rolling and guards with a barrier all round.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class Player : MonoBehaviour
{
    [Header("Movement")]
    public float runSpeed = 7.5f;
    public float acceleration = 60;
    public float turnSpeed = 900;
    public float gravity = 26;
    public float jumpSpeed = 11.5f;
    public float doubleJumpSpeed = 10.5f;
    public float glideSpeed = 11;
    public float rollSpeed = 11;
    public float airDashSpeed = 19;
    public float airstepSpeed = 48;
    public float blinkDistance = 6;

    [Header("Stats")]
    public float maxHp = 100;
    public float maxMp = 100;
    public float mpChargeTime = 12;
    public float formTime = 18;

    public enum State { Free, Attack, Roll, AirDash, Guard, Airstep, Cast, Hurt, Dead, Blink, Change }

    public State Current { get; private set; }
    public float Hp { get; private set; }
    public float Mp { get; private set; }
    public bool MpCharging { get; private set; }
    public float Gauge { get; private set; }          // 0 to 100, fills by landing hits
    public float FormLeft { get; private set; }       // seconds
    public bool InForm => FormLeft > 0;
    public bool Aiming { get; private set; }
    public Enemy AimTarget { get; private set; }
    public Vector3 Centre => transform.position + Vector3.up * .9f;
    public bool Grounded => grounded;

    static readonly float[] MagicCost = { 16, 18, 30, 60 };
    public static readonly string[] MagicNames = { "Fire", "Blizzard", "Thunder", "Cure" };

    CharacterController body;
    Rig rig, heroRig, formRig;     // rig is the one showing
    SwordTrail heroTrail, formTrail, formTrailLeft;
    BarrierFx barrierFx;
    readonly HashSet<Enemy> struck = new HashSet<Enemy>();

    Vector3 velocity;      // sideways part and fall speed
    Vector3 dashDirection, dashFrom;
    float stateTime, safeTime, coyote, jumpWanted, attackWanted, dodgeWanted, comboLeft, counterLeft, sinceGround, chased;
    float haste = 1, nextWave, blinkLeft;
    int combo, spell, airDashes;
    bool grounded, canDoubleJump, gliding, cast, spun, formMove, barrier;
    Move move;
    Enemy target;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        body.height = 1.7f;
        body.radius = .35f;
        body.skinWidth = .08f;
        body.center = Vector3.up * .93f;     // half the height plus the skin, so the soles touch the floor
        heroRig = rig = Rig.Create(transform, "hero", .9f, Gait.Hero);
        heroTrail = Arm(heroRig, heroRig.Weapon, "key_sword");
        formRig = Rig.Create(transform, "hero_form", .9f, Gait.Form);
        formTrail = Arm(formRig, formRig.Weapon, "key_sword");
        formTrailLeft = Arm(formRig, formRig.LeftWeapon, "key_sword_off");
        formRig.gameObject.SetActive(false);
        barrierFx = BarrierFx.Create(transform, Vector3.up * .95f);
        Hp = maxHp;
        Mp = maxMp;
    }

    static SwordTrail Arm(Rig rig, Transform hand, string sword)
    {
        rig.AddSways(Rig.LoadModel(sword, hand));
        return SwordTrail.Create(hand, .3f, 1);
    }

    bool Trails { set { heroTrail.On = value && rig == heroRig; formTrail.On = formTrailLeft.On = value && rig == formRig; } }

    /// <summary>Shows the body that goes with the form. Turning back waits until the current move is over.</summary>
    void UpdateOutfit()
    {
        var want = InForm ? formRig : heroRig;
        if (rig == want || Current == State.Change && stateTime < .2f || !InForm && Current != State.Free) return;
        want.TakeOver(rig);
        rig.gameObject.SetActive(false);
        want.gameObject.SetActive(true);
        rig = want;
        rig.Flash(.12f);
        Fx.Burst(Centre, Fx.Gold, 40, 7, .2f);
        Fx.Ring(transform.position, Fx.Gold, .3f, 4, .4f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        stateTime += dt;
        safeTime -= dt;
        comboLeft -= dt;
        counterLeft -= dt;
        coyote -= dt;
        // Buttons count for a moment, so a press just before a move ends still works. Real time, so hit-stop doesn't eat them.
        jumpWanted -= Time.unscaledDeltaTime;
        attackWanted -= Time.unscaledDeltaTime;
        if (GameInput.Jump) jumpWanted = .15f;
        if (GameInput.Attack) attackWanted = .3f;
        dodgeWanted -= Time.unscaledDeltaTime;
        if (GameInput.Dodge) dodgeWanted = .15f;

        UpdateMeters(dt);
        UpdateAim();
        CancelWithDodge();

        switch (Current)
        {
            case State.Free: Free(dt); break;
            case State.Attack: Attack(dt); break;
            case State.Roll: Roll(dt); break;
            case State.AirDash: AirDash(dt); break;
            case State.Guard: Guard(dt); break;
            case State.Airstep: Airstep(dt); break;
            case State.Cast: Cast(dt); break;
            case State.Hurt: Hurt(dt); break;
            case State.Blink: Blink(dt); break;
            case State.Change: Change(dt); break;
            case State.Dead: Slow(dt, 20); Fall(dt, 1); break;
        }

        body.Move(velocity * dt);
        bool was = grounded;
        grounded = body.isGrounded && velocity.y <= 0;
        if (grounded)
        {
            if (!was && sinceGround > .25f) { Fx.Burst(transform.position, Fx.Dust, 8, 2.5f, .16f); Fx.Sound("land"); rig.Land(Mathf.Clamp(sinceGround, .4f, 1)); }
            sinceGround = 0;
            coyote = .1f;
            canDoubleJump = true;
            RefillDashes();
            gliding = false;
            velocity.y = -3;
        }
        else sinceGround += dt;
        UpdateOutfit();
        rig.Grounded = grounded;
        var watched = Current == State.Free ? PickTarget(9) : null;
        rig.LookAt = watched != null ? watched.Centre : (Vector3?)null;
    }

    void UpdateMeters(float dt)
    {
        if (MpCharging)
        {
            Mp += maxMp / mpChargeTime * dt;
            if (Mp >= maxMp) { Mp = maxMp; MpCharging = false; Fx.Sound("ready"); }
        }
        if (FormLeft > 0 && Current != State.Dead)
        {
            FormLeft -= dt;
            if (FormLeft <= 0) EndForm();
        }
        formTrail.Tint = Fx.Gold;
    }

    void UpdateAim()
    {
        bool canAim = Current == State.Free || Current == State.Attack || Current == State.Roll || Current == State.AirDash;
        Aiming = GameInput.AimHeld && canAim;
        AimTarget = Aiming ? Game.Instance.Camera.InSight(26) : null;
        Fx.SlowMotion = Aiming ? .3f : 1;
        if (Aiming && AimTarget != null && attackWanted > 0) StartAirstep(AimTarget);
    }

    // Free movement -------------------------------------------------------------------------------------------

    Vector3 Wish => Game.Instance.Camera.Flat(GameInput.Move);

    void Free(float dt)
    {
        var wish = Wish;
        if (TryActions(wish)) return;

        gliding = !grounded && velocity.y < 1 && !canDoubleJump && GameInput.JumpHeld && sinceGround > .2f;
        float top = (gliding ? glideSpeed : runSpeed) * (InForm ? 1.15f : 1);
        var flat = Vector3.MoveTowards(new Vector3(velocity.x, 0, velocity.z), wish * top, (grounded ? acceleration : 26) * dt);
        velocity = new Vector3(flat.x, velocity.y, flat.z);
        if (gliding) velocity.y = Mathf.MoveTowards(velocity.y, -1.4f, 40 * dt);
        else
        {
            // Letting go of jump early makes a short hop.
            bool cut = velocity.y > 3 && canDoubleJump && !GameInput.JumpHeld;
            Fall(dt, cut ? 2.6f : 1);
        }
        if (wish.sqrMagnitude > .01f) Face(wish, turnSpeed * dt);

        if (Aiming)
        {
            Face(Game.Instance.Camera.Forward, turnSpeed * dt);
            rig.Hold("aim", Moves.Aim);
        }
        else if (grounded) rig.Locomotion(flat.magnitude / runSpeed, dt);
        else if (gliding) rig.Hold("glide", Moves.Glide, .15f);
        else if (velocity.y < -1 && (canDoubleJump || rig.Playing != "doublejump" || sinceGround > .8f && velocity.y < -5)) rig.Hold("fall", Moves.Fall, .2f);
    }

    /// <summary>Starts whichever action was asked for. Used from free movement and to cancel out of others.</summary>
    bool TryActions(Vector3 wish, bool attacks = true)
    {
        if (GameInput.Situation && Situation()) return true;
        if (dodgeWanted > 0 && Dodge(wish)) return true;
        if (jumpWanted > 0 && TryJump(wish)) return true;
        if (!attacks) return false;
        int magic = GameInput.Magic;
        if (magic >= 0 && StartCast(magic)) return true;
        if (attackWanted > 0) { StartAttack(); return true; }
        return false;
    }

    /// <summary>The dodge button: roll, guard or air dash; blink or barrier in the form.</summary>
    bool Dodge(Vector3 wish)
    {
        bool still = wish.sqrMagnitude <= .04f;
        if (!grounded && airDashes <= 0) return false;
        dodgeWanted = 0;
        if (grounded && still) StartGuard();
        else if (InForm) StartBlink(wish);
        else if (grounded) StartRoll(wish);
        else StartAirDash(wish);
        return true;
    }

    /// <summary>The dodge button breaks off whatever the player has committed to, at any point.</summary>
    void CancelWithDodge()
    {
        if (dodgeWanted <= 0) return;
        bool committed = Current == State.Attack || Current == State.Cast || Current == State.Guard || Current == State.Airstep || Current == State.Change;
        if (!committed) return;
        // Guarding out of a guard would block for ever, so that one needs a direction.
        if (Current == State.Guard && grounded && Wish.sqrMagnitude <= .04f) return;
        // Give up the protection that came with the move; the dodge brings its own.
        if (Current == State.Airstep || Current == State.Attack && move.finisher) safeTime = 0;
        if (!grounded) airDashes = Mathf.Max(airDashes, 1);
        Dodge(Wish);
    }

    void RefillDashes() => airDashes = InForm ? 2 : 1;

    bool TryJump(Vector3 wish)
    {
        bool first = grounded || coyote > 0;
        if (!first && !canDoubleJump) return false;
        jumpWanted = coyote = 0;
        velocity = wish * runSpeed + Vector3.up * (first ? jumpSpeed : doubleJumpSpeed);
        grounded = false;
        sinceGround = 0;
        if (!first) { canDoubleJump = false; Fx.Ring(transform.position, Fx.Blade, .3f, 1.3f, .3f); }
        if (wish.sqrMagnitude > .01f) Face(wish, 360);
        Enter(State.Free);
        rig.Play(first ? "jump" : "doublejump", first ? Moves.Jump : Moves.DoubleJump);
        Fx.Sound("jump");
        return true;
    }

    void StartRoll(Vector3 wish)
    {
        Enter(State.Roll);
        dashDirection = wish.normalized;
        Face(dashDirection, 360);
        safeTime = Mathf.Max(safeTime, .4f);
        rig.Play("roll", Moves.Roll);
        Fx.Burst(transform.position, Fx.Dust, 6, 2, .15f);
        Fx.Sound("dodge");
    }

    void Roll(float dt)
    {
        float speed = Mathf.Lerp(rollSpeed, runSpeed * .7f, stateTime / .48f);
        velocity = new Vector3(dashDirection.x * speed, velocity.y, dashDirection.z * speed);
        Fall(dt, 1);
        if (stateTime > .34f && TryActions(Wish)) return;
        if (stateTime > .48f) Enter(State.Free);
    }

    void StartAirDash(Vector3 wish)
    {
        Enter(State.AirDash);
        airDashes--;
        dashDirection = wish.sqrMagnitude > .04f ? wish.normalized : transform.forward;
        Face(dashDirection, 360);
        safeTime = Mathf.Max(safeTime, .22f);
        rig.Play("airdash", Moves.AirDash, 0, .05f);
        Fx.Ring(Centre, Fx.Blade, .2f, 1.2f, .25f);
        Fx.Sound("dodge");
    }

    void AirDash(float dt)
    {
        velocity = dashDirection * Mathf.Lerp(airDashSpeed, runSpeed, stateTime / .34f);
        if (stateTime > .16f && TryActions(Wish)) return;
        if (stateTime > .34f) Enter(State.Free);
    }

    // Blink ----------------------------------------------------------------------------------------------------

    const float BlinkHidden = .1f;

    void StartBlink(Vector3 wish)
    {
        Enter(State.Blink);
        if (!grounded) airDashes--;
        dashDirection = wish.sqrMagnitude > .04f ? wish.normalized : transform.forward;
        Face(dashDirection, 360);
        blinkLeft = blinkDistance;
        spun = false;
        safeTime = Mathf.Max(safeTime, .22f);
        dashFrom = Centre;
        rig.gameObject.SetActive(false);
        Fx.Burst(Centre, Fx.Gold, 16, 4, .16f);
        Fx.Ring(Centre, Fx.Gold, 1.1f, .1f, .18f);
        Fx.Sound("blink");
    }

    void Blink(float dt)
    {
        // Out of sight he still travels, so walls stop him.
        float step = Mathf.Min(blinkLeft, blinkDistance / BlinkHidden * dt);
        blinkLeft -= step;
        velocity = dt > 0 ? dashDirection * (step / dt) : Vector3.zero;
        velocity.y = grounded ? -3 : 0;
        if (blinkLeft > .001f) return;
        if (!spun)
        {
            if (step > 0) return;       // the last stretch is still to be moved
            spun = true;
            stateTime = 0;
            rig.gameObject.SetActive(true);
            rig.Play("blink", Moves.BlinkEnd, 0, 0);
            Fx.Streak(dashFrom, Centre, Fx.Gold);
            Fx.Burst(Centre, Fx.Gold, 16, 4, .16f);
            Fx.Ring(Centre, Fx.Gold, .2f, 1.3f, .22f);
        }
        velocity = new Vector3(dashDirection.x * runSpeed * .7f, velocity.y, dashDirection.z * runSpeed * .7f);
        if (stateTime > .06f && TryActions(Wish)) return;
        if (stateTime > .16f) Enter(State.Free);
    }

    // Guard ----------------------------------------------------------------------------------------------------

    void StartGuard()
    {
        Enter(State.Guard);
        var threat = PickTarget(5);
        if (threat != null) Face(Flat(threat.Centre - Centre), 360);
        barrier = barrierFx.On = InForm;
        rig.Play("guard", barrier ? Moves.Barrier : Moves.Guard, 0, .05f);
        Fx.Sound(barrier ? "barrier" : "guard");
    }

    /// <summary>The barrier stays up while the button is held, at most this long.</summary>
    const float BarrierTime = 2;

    bool Blocking => Current == State.Guard && !barrier && stateTime < .5f;
    bool BarrierUp => Current == State.Guard && barrier;

    void Guard(float dt)
    {
        Slow(dt, 60);
        Fall(dt, 1);
        if (counterLeft > 0 && attackWanted > 0) { StartMove(Set.counter, PickTarget(4)); return; }
        if (stateTime > .4f && TryActions(Wish)) return;
        if (barrier ? stateTime > BarrierTime || stateTime > .5f && !GameInput.DodgeHeld : stateTime > .62f) Enter(State.Free);
    }

    // Attacks --------------------------------------------------------------------------------------------------

    Moves.Set Set => InForm ? Moves.Form : Moves.Normal;

    void StartAttack()
    {
        var foe = PickTarget(10);
        if (comboLeft <= 0) combo = 0;
        if (grounded)
        {
            if (counterLeft > 0) { StartMove(Set.counter, foe); return; }
            if (foe != null)
            {
                var to = foe.Centre - Centre;
                if (to.y > 1.1f && Flat(to).magnitude < 8) { StartMove(Set.rise, foe); combo = 1; return; }
                if (combo == 0 && Flat(to).magnitude > 4.2f) { StartMove(Set.lunge, foe); combo = 1; return; }
            }
            Next(Set.ground, foe);
        }
        else
        {
            Next(Set.air, foe);
        }
    }

    void Next(Move[] moves, Enemy foe)
    {
        combo = Mathf.Min(combo, moves.Length - 1);
        StartMove(moves[combo], foe);
        combo = (combo + 1) % moves.Length;
    }

    void StartMove(Move m, Enemy foe)
    {
        Enter(State.Attack);
        move = m;
        target = foe;
        attackWanted = counterLeft = 0;
        chased = 0;
        spun = false;
        formMove = InForm;                  // the form may run out before the move does
        haste = InForm ? 1.3f : 1;
        nextWave = m.hitFrom + m.every;
        struck.Clear();
        var way = target != null ? Flat(target.Centre - Centre) : Wish;
        if (way.sqrMagnitude > .01f) Face(way, 360);
        rig.Play(m.name, m.clip, m.time / haste, .07f);
        if (m == Set.counter || m == Moves.FormFinish) safeTime = Mathf.Max(safeTime, m.time);
        Fx.Sound(m.finisher ? "bigswing" : "swing");
    }

    void Attack(float dt)
    {
        float t = stateTime * haste;
        bool aloft = !grounded || move == Moves.Normal.rise || move == Moves.Form.rise;
        Chase(dt, t, aloft);

        Trails = t > move.hitFrom - .04f && t < move.hitTo + .05f;
        if (move.every > 0 && t >= nextWave && t < move.hitTo)
        {
            nextWave += move.every;
            struck.Clear();
            Fx.Sound("swing");
        }
        if (t >= move.hitFrom && t < move.hitTo + dt) Strike();
        if (t >= move.hitFrom && !spun && move.finisher) { spun = true; FinisherBlast(); }

        // After the blade has passed, the player can move on: next attack, jump, roll, guard or magic.
        if (t >= move.next)
        {
            comboLeft = .4f;
            if (TryActions(Wish)) return;
        }
        if (t >= move.hitTo + .04f && TryActions(Wish, false)) return;
        if (t >= move.time) { comboLeft = move.finisher ? 0 : .35f; Enter(State.Free); }
    }

    /// <summary>Slides (or flies) to striking distance during the wind-up, then holds still in the air.</summary>
    void Chase(float dt, float t, bool aloft)
    {
        var go = Vector3.zero;
        if (t < move.hitFrom + .03f)
        {
            float left = Mathf.Max(.04f, (move.hitFrom - t) / haste);
            if (target != null && !target.IsDead)
            {
                var to = target.Centre - Centre;
                var flat = Flat(to);
                go = flat.normalized * Mathf.Max(0, flat.magnitude - target.Radius - .95f);
                if (flat.magnitude > .1f) Face(flat, 720 * dt);
                if (aloft) go.y = to.y;
            }
            else go = transform.forward * (aloft ? .5f : .35f);
            go = Vector3.ClampMagnitude(go, Mathf.Max(0, move.chase - chased)) / left;
            go = Vector3.ClampMagnitude(go, 34);
            chased += go.magnitude * dt;
        }
        else if (move.drive > 0 && t < move.hitTo)
        {
            float gap = target != null && !target.IsDead ? Flat(target.Centre - Centre).magnitude - target.Radius - .8f : 1;
            if (gap > 0) go = transform.forward * move.drive;
            if (target != null && !target.IsDead && aloft) go.y = Mathf.Clamp((target.Centre.y - Centre.y) * 8, -6, 6);
        }
        if (aloft)
        {
            if (move.slam && t > move.hitFrom && !grounded) go.y = -16;       // air finisher drives down
            else if (t > move.next) go.y = Mathf.MoveTowards(velocity.y, -4, 12 * dt);
            velocity = go;
        }
        else velocity = new Vector3(go.x, -3, go.z);
    }

    void Strike()
    {
        var at = Centre + transform.forward * move.reach;
        bool any = false;
        foreach (var e in Game.Instance.Enemies)
        {
            if (e.IsDead || struck.Contains(e) || Vector3.Distance(e.Centre, at) > move.radius + e.Radius) continue;
            struck.Add(e);
            any = true;
            var away = Flat(e.Centre - Centre);
            away = away.sqrMagnitude > .01f ? away.normalized : transform.forward;
            var push = away * move.push + Vector3.up * move.lift;
            if (move.slam && !e.Grounded) push.y = -18;
            e.Hit(move.damage * (formMove ? 1.5f : 1), push, move.finisher);
            var spark = Vector3.Lerp(e.Centre, Centre, .3f);
            Fx.Burst(spark, move.finisher || formMove ? Fx.Gold : Fx.Spark, move.finisher ? 26 : 12, move.finisher ? 9 : 6, .16f);
            if (!formMove) Gauge = Mathf.Min(100, Gauge + (move.finisher ? 7 : 3.5f));
        }
        if (!any) return;
        RefillDashes();
        Fx.HitStop(move.stop);
        Game.Instance.Camera.Shake(move.finisher ? .3f : .1f);
        Fx.Sound(move.finisher ? "bighit" : "hit");
    }

    void FinisherBlast()
    {
        if (move == Moves.FormFinish)
        {
            for (int i = 0; i < 3; i++) Fx.Ring(transform.position, Fx.Gold, .5f, 9 - i * 2, .5f + i * .12f);
            Fx.Burst(transform.position, Fx.Gold, 80, 14, .25f);
            Game.Instance.Camera.Shake(.7f);
            EndForm();
        }
        else if (move == Moves.Form.counter)
        {
            for (int i = 0; i < 2; i++) Fx.Ring(transform.position + Vector3.up * i, Fx.Gold, 1.2f, move.radius, .35f + i * .1f);
            Fx.Burst(Centre, Fx.Gold, 50, 12, .2f);
        }
        else if (move == Moves.Normal.counter) Fx.Ring(transform.position, Fx.Blade, .5f, 4, .3f);
        else if (formMove)
        {
            // In a form every finisher also sends out a shockwave.
            Fx.Ring(transform.position, Fx.Gold, .5f, 5.5f, .35f);
            foreach (var e in Game.Instance.Enemies)
                if (!e.IsDead && Vector3.Distance(e.Centre, Centre) < 5.5f && !struck.Contains(e))
                    e.Hit(12, Flat(e.Centre - Centre).normalized * 5 + Vector3.up * 6, false);
        }
    }

    /// <summary>The locked-on enemy, or else the one that best matches where the stick points and how near it is.</summary>
    Enemy PickTarget(float range)
    {
        var locked = Game.Instance.Camera.Locked;
        if (locked != null && !locked.IsDead && Vector3.Distance(locked.Centre, Centre) < range + 4) return locked;
        var way = Wish.sqrMagnitude > .04f ? Wish.normalized : transform.forward;
        Enemy best = null;
        float bestScore = float.MaxValue;
        foreach (var e in Game.Instance.Enemies)
        {
            if (e.IsDead) continue;
            var to = e.Centre - Centre;
            if (to.magnitude > range) continue;
            float score = to.magnitude + Vector3.Angle(way, Flat(to)) * .04f;
            if (score < bestScore) { bestScore = score; best = e; }
        }
        return best;
    }

    // Airstep --------------------------------------------------------------------------------------------------

    void StartAirstep(Enemy foe)
    {
        Enter(State.Airstep);
        target = foe;
        attackWanted = 0;
        safeTime = 1;
        Aiming = false;
        Fx.SlowMotion = 1;
        rig.Play("airstep", Moves.AirDash, 0, .04f);
        Fx.Ring(Centre, Fx.Blade, .2f, 1.8f, .3f);
        Fx.Sound("airstep");
    }

    void Airstep(float dt)
    {
        if (target == null || target.IsDead || stateTime > .9f) { velocity = Vector3.zero; safeTime = .2f; Enter(State.Free); return; }
        var to = target.Centre - Centre;
        float left = to.magnitude - target.Radius - 1;
        if (left < .3f)
        {
            velocity = Vector3.zero;
            safeTime = .25f;
            combo = 0;
            bool low = target.Grounded;
            StartMove(low && grounded ? Set.ground[0] : Set.air[0], target);
            combo = 1;
            return;
        }
        velocity = to.normalized * Mathf.Min(airstepSpeed, left / Mathf.Max(dt, .001f));
        if (Flat(to).sqrMagnitude > .01f) Face(Flat(to), 360);
        Fx.Burst(Centre, Fx.Blade, 2, 1, .2f);
    }

    // Magic ----------------------------------------------------------------------------------------------------

    /// <summary>As in KH, any MP at all is enough for one more spell; running out starts the MP charge.</summary>
    bool StartCast(int index)
    {
        if (MpCharging) { Fx.Sound("empty"); return false; }
        Enter(State.Cast);
        spell = index;
        cast = false;
        target = PickTarget(18);
        if (target != null) Face(Flat(target.Centre - Centre), 360);
        rig.Play("cast", index >= 2 ? Moves.CastUp : Moves.Cast);
        return true;
    }

    void Cast(float dt)
    {
        Slow(dt, 40);
        if (grounded) velocity.y = -3; else velocity.y = Mathf.MoveTowards(velocity.y, -1, 60 * dt);
        if (!cast && stateTime > .16f)
        {
            cast = true;
            Mp -= spell == 3 ? Mathf.Max(MagicCost[3], Mp) : MagicCost[spell];
            if (Mp <= 0) { Mp = 0; MpCharging = true; }
            var hand = Centre + transform.forward * .9f + Vector3.up * .2f;
            switch (spell)
            {
                case 0: Projectile.Fire(hand, transform.forward, target); break;
                case 1: Projectile.Blizzard(hand, target != null ? (target.Centre - hand).normalized : transform.forward); break;
                case 2: Thunder(); break;
                case 3: Heal(maxHp * .6f); Fx.Ring(transform.position, Fx.Heal, .3f, 1.8f, .6f); Fx.Burst(Centre, Fx.Heal, 30, 3, .2f); break;
            }
            Fx.Sound(MagicNames[spell].ToLowerInvariant());
        }
        if (stateTime > .3f && TryActions(Wish)) return;
        if (stateTime > .5f) Enter(State.Free);
    }

    void Thunder()
    {
        var near = target != null ? target.Centre : Centre;
        int bolts = 0;
        foreach (var e in Game.Instance.Enemies)
        {
            if (e.IsDead || Vector3.Distance(e.Centre, near) > 6) continue;
            Fx.Bolt(e.transform.position);
            e.Hit(18, Vector3.up * 5, false);
            if (++bolts == 5) break;
        }
        if (bolts == 0) Fx.Bolt(transform.position + transform.forward * 3);
        else Fx.HitStop(.05f);
        Game.Instance.Camera.Shake(.25f);
    }

    public void Heal(float amount) => Hp = Mathf.Min(maxHp, Hp + amount);

    // Forms ----------------------------------------------------------------------------------------------------

    /// <summary>Situation command: a full gauge changes form; pressing again during the form spends it on a finisher.</summary>
    bool Situation()
    {
        if (InForm && grounded) { StartMove(Moves.FormFinish, PickTarget(8)); return true; }
        if (InForm || Gauge < 100) return false;
        Gauge = 0;
        FormLeft = formTime;
        combo = 0;
        Enter(State.Change);
        rig.Play("change", Moves.Change);
        safeTime = Mathf.Max(safeTime, .8f);
        Fx.Ring(transform.position, Fx.Gold, .3f, 5, .5f);
        Fx.Burst(Centre, Fx.Gold, 50, 8, .22f);
        Fx.HitStop(.12f);
        Fx.Sound("form");
        Game.Instance.Camera.Shake(.3f);
        foreach (var e in Game.Instance.Enemies)
            if (!e.IsDead && Vector3.Distance(e.Centre, Centre) < 5) e.Hit(5, Flat(e.Centre - Centre).normalized * 9 + Vector3.up * 5, true);
        return true;
    }

    void Change(float dt)
    {
        velocity = new Vector3(0, grounded ? -3 : 0, 0);
        if (stateTime > .5f && TryActions(Wish)) return;
        if (stateTime > .62f) Enter(State.Free);
    }

    void EndForm() { FormLeft = 0; combo = 0; Fx.Sound("empty"); }

    // Taking damage --------------------------------------------------------------------------------------------

    /// <summary>Returns false if the hit was dodged or blocked.</summary>
    public bool TakeHit(float damage, Enemy from)
    {
        if (Current == State.Dead) return false;
        var away = Flat(Centre - from.Centre);
        away = away.sqrMagnitude > .01f ? away.normalized : -transform.forward;
        if (BarrierUp)
        {
            // Blocks every side, and any number of hits.
            counterLeft = .9f;
            from.Parried(-away);
            barrierFx.Flash();
            Fx.Burst(Centre - away * 1.4f, Fx.Gold, 22, 8, .14f);
            Fx.HitStop(.06f);
            Fx.Sound("parry");
            Game.Instance.Camera.Shake(.12f);
            return false;
        }
        if (safeTime > 0) return false;
        if (Blocking && Vector3.Angle(transform.forward, -away) < 100)
        {
            counterLeft = .7f;
            stateTime = .3f;                 // may act again almost at once
            safeTime = .3f;
            velocity = away * 5;
            from.Parried(-away);
            Fx.Burst(Centre + transform.forward * .7f, Fx.Gold, 22, 8, .14f);
            Fx.HitStop(.09f);
            Fx.Sound("parry");
            Game.Instance.Camera.Shake(.15f);
            return false;
        }
        // Second Chance: a hit that would kill leaves 1 HP, unless already at 1.
        Hp = Hp > 1.5f ? Mathf.Max(1, Hp - damage) : 0;
        Fx.Burst(Centre, Fx.Pain, 16, 6, .16f);
        Fx.HitStop(.07f);
        Fx.Sound("hurt");
        Game.Instance.Camera.Shake(.35f);
        rig.Flash(.08f);
        Face(-away, 360);
        velocity = away * 7 + Vector3.up * (grounded ? 0 : 4);
        safeTime = 1.1f;
        combo = 0;
        if (Hp <= 0)
        {
            Enter(State.Dead);
            rig.Play("dead", Moves.Dead);
            Game.Instance.PlayerDied();
        }
        else
        {
            Enter(State.Hurt);
            rig.Play("hurt", Moves.Hurt);
        }
        return true;
    }

    void Hurt(float dt)
    {
        Slow(dt, 18);
        Fall(dt, 1);
        if (stateTime > .25f && TryActions(Wish, false)) return;   // recover early with a jump or dodge
        if (stateTime > .5f) Enter(State.Free);
    }

    // Helpers --------------------------------------------------------------------------------------------------

    void Enter(State next)
    {
        Current = next;
        stateTime = 0;
        Trails = false;
        gliding = false;
        barrier = barrierFx.On = false;
        if (!rig.gameObject.activeSelf) rig.gameObject.SetActive(true);     // never stay hidden after a blink
    }

    void Fall(float dt, float weight) => velocity.y = Mathf.Max(-28, velocity.y - gravity * weight * dt);

    void Slow(float dt, float rate)
    {
        var flat = Vector3.MoveTowards(new Vector3(velocity.x, 0, velocity.z), Vector3.zero, rate * dt);
        velocity = new Vector3(flat.x, velocity.y, flat.z);
    }

    void Face(Vector3 way, float maxDegrees) =>
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Flat(way).normalized), maxDegrees);

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
}
