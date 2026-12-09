using System;
using UnityEngine;

[RequireComponent(typeof(HitFlash), typeof(KnockbackReceiver), typeof(Rigidbody2D))]
public class Boss : MonoBehaviour
{
    enum State { Hidden, Intro, Swim, Bite, Laser, Tail, Death }

    [Header("Rig")]
    [SerializeField] Transform rig;
    [SerializeField] BossChain chain;
    [SerializeField] BossHead head;
    [SerializeField] Transform mouth;
    [SerializeField] BossHurtbox headHurtbox;
    [SerializeField] BossHurtbox bodyHurtbox;
    [SerializeField] Collider2D[] hurtColliders;
    [SerializeField] Collider2D knockbackProbe;
    [SerializeField] SpriteRenderer[] bodySprites;
    [SerializeField] SpriteRenderer[] headSprites;
    [SerializeField] BossAttackTrigger biteTrigger;
    [SerializeField] BossAttackTrigger[] tailTriggers;
    [SerializeField] BossLaser laser;

    [Header("Swim and intro")]
    [SerializeField, Min(1)] int maxHealth = 24;
    [SerializeField, Min(0f)] float hookHitCooldown = 0.12f;
    [SerializeField, Min(0.1f)] float introDuration = 1.5f;
    [SerializeField, Min(0f)] float emergeDepth = 5f;
    [SerializeField, Range(0.1f, 1f)] float emergePortion = 0.72f;
    [SerializeField, Min(0f)] float hoverAmplitude = 0.26f;
    [SerializeField, Min(0f)] float hoverSpeed = 2.1f;
    [SerializeField, Min(0f)] float submergedDip = 1.1f;
    [SerializeField, Min(0f)] float followSpeed = 2.8f;
    [SerializeField, Min(0f)] float faceDeadZone = 1.15f;

    [Header("Selection")]
    [SerializeField, Min(0f)] float attackCooldown = 1.05f;
    [SerializeField, Min(0f)] float biteRange = 6f;
    [SerializeField, Min(0f)] float laserPreferredRange = 6f;
    [SerializeField, Min(0f)] float tailRange = 5f;
    [SerializeField, Min(0f)] float biteWeight = 3f;
    [SerializeField, Min(0f)] float laserWeight = 2.5f;
    [SerializeField, Min(0f)] float tailWeight = 2f;
    [SerializeField, Range(0f, 1f)] float nearLaserWeight = 0.16f;
    [SerializeField, Range(0f, 1f)] float forwardTailWeight = 0.33f;

    [Header("Bite")]
    [SerializeField, Min(1)] int biteDamage = 1;
    [SerializeField, Range(5, 8)] int biteOnFrame = 5;
    [SerializeField, Range(6, 9)] int biteOffFrame = 7;
    [SerializeField, Min(0.02f)] float biteStart = 0.1f;
    [SerializeField, Min(0.02f)] float coilDuration = 0.24f;
    [SerializeField, Min(0.02f)] float strikeDuration = 0.13f;
    [SerializeField, Min(0.02f)] float clampDuration = 0.24f;
    [SerializeField, Min(0.02f)] float retractDuration = 0.5f;
    [SerializeField, Min(0f)] float coilDistance = 1.15f;
    [SerializeField, Min(0f)] float lungeDistance = 4.08f;
    [SerializeField] AnimationCurve coilEase = new AnimationCurve(new Keyframe(0, 0, 0, 0), new Keyframe(1, 1, 2, 2));
    [SerializeField] AnimationCurve strikeEase = new AnimationCurve(new Keyframe(0, 0, 3, 3), new Keyframe(1, 1, 0, 0));
    [SerializeField] AnimationCurve retractEase = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Laser")]
    [SerializeField, Min(1)] int laserDamage = 2;
    [SerializeField, Min(0.03f)] float spitFrameDuration = 0.1f;
    [SerializeField, Min(0.1f)] float beamDuration = 1.2f;
    [SerializeField] float beamSweepDegreesPerSecond;

    [Header("Tail")]
    [SerializeField, Min(1)] int tailDamage = 1;
    [SerializeField, Min(0.02f)] float tailRise = 0.65f;
    [SerializeField, Min(0.02f)] float tailDrop = 0.18f;
    [SerializeField, Min(0f)] float tailLift = 1.6f;
    [SerializeField, Min(0f)] float tailImpactGrace = 0.1f;
    [SerializeField, Min(0.02f)] float tailRecover = 0.44f;
    [SerializeField] AnimationCurve tailRiseEase = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] AnimationCurve tailDropEase = new AnimationCurve(new Keyframe(0, 0, 0, 0), new Keyframe(1, 1, 2, 2));

    [Header("Death")]
    [SerializeField] bool fadeHead = true;
    [SerializeField, Min(0.1f)] float deathDuration = 1.5f;
    [SerializeField, Min(0f)] float deathHold = 0.65f;
    [SerializeField, Min(0f)] float sinkDistance = 2.8f;
    [SerializeField] AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    static readonly int FadeAmount = Shader.PropertyToID("_FadeAmount");
    public event Action Defeated;
    public event Action WaterImpact;
    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsEmerging => state == State.Intro;
    public static bool IsAnyBossEmerging { get; private set; }

    State state;
    State lastAttack;
    HitFlash hitFlash;
    KnockbackReceiver knockback;
    MaterialPropertyBlock properties;
    CharacterHealth player;
    PlayerAttack hook;
    Vector2 anchor;
    Vector2 bodyOrigin;
    Rect swimBounds;
    Rect headBounds;
    Vector2 leader;
    Vector2 attackStart;
    Vector2 strikeStart;
    Vector2 strikeEnd;
    Vector2 beamDirection;
    float facing = 1f;
    float startedAt;
    float nextDamageAt;
    int lastHitFrame = -1;
    bool playerHit;
    bool released;
    bool impactPlayed;

    void Awake()
    {
        CurrentHealth = maxHealth;
        hitFlash = GetComponent<HitFlash>();
        knockback = GetComponent<KnockbackReceiver>();
        knockback.Bind(knockbackProbe, CanAdvance, () => state == State.Swim ? KnockbackState.Moving :
            IsAttacking() ? KnockbackState.Attack : KnockbackState.None);
        properties = new MaterialPropertyBlock();
        SetVulnerable(false);
        StopAttacks();
        rig.gameObject.SetActive(false);
    }

    public void Begin(CharacterHealth target, Vector2 home, Rect swimArea, Rect reach)
    {
        if (state != State.Hidden || target == null)
            return;

        player = target;
        hook = target.GetComponent<PlayerAttack>();
        anchor = home;
        bodyOrigin = transform.position;
        swimBounds = swimArea;
        headBounds = reach;
        leader = home + Vector2.down * emergeDepth;
        rig.gameObject.SetActive(true);
        Enter(State.Intro);
    }

    void Update()
    {
        if (state == State.Hidden)
            return;

        float elapsed = Time.time - startedAt;
        switch (state)
        {
            case State.Intro: UpdateIntro(elapsed); break;
            case State.Swim: UpdateSwim(elapsed); break;
            case State.Bite: UpdateBite(elapsed); break;
            case State.Laser: UpdateLaser(elapsed); break;
            case State.Tail: UpdateTail(elapsed); break;
            case State.Death: UpdateDeath(elapsed); break;
        }
    }

    void UpdateIntro(float elapsed)
    {
        float rise = Mathf.SmoothStep(0f, 1f, elapsed / (introDuration * emergePortion));
        Pose(anchor + Vector2.down * (emergeDepth * (1f - rise)), rise, 0f, 0f);
        if (!impactPlayed && rise >= 0.68f)
        {
            impactPlayed = true;
            WaterImpact?.Invoke();
        }

        if (elapsed >= introDuration)
        {
            SetVulnerable(true);
            hook?.RegisterTarget(headHurtbox.gameObject);
            hook?.RegisterTarget(bodyHurtbox.gameObject);
            Enter(State.Swim);
        }
    }

    void UpdateSwim(float elapsed)
    {
        if (player == null)
            return;

        Vector2 target = player.transform.position;
        float distanceToTail = Vector2.Distance(target, chain.Tail.position);
        if (elapsed >= attackCooldown && SelectAttack(target, distanceToTail))
            return;

        // Keep the exposed tail on the approach side until the slam can be chosen.
        if (distanceToTail > tailRange || lastAttack == State.Tail || tailWeight <= 0f)
            TurnToward(target, leader);
        float targetX = Mathf.Clamp(target.x - facing * 0.85f, swimBounds.xMin, swimBounds.xMax);
        float hover = Mathf.Sin(Time.time * hoverSpeed);
        float y = anchor.y + hover * hoverAmplitude - Mathf.Max(0f, -hover) * submergedDip;
        Vector2 wanted = ClampTo(new Vector2(targetX, y), swimBounds);
        Pose(Vector2.MoveTowards(leader, wanted, followSpeed * Time.deltaTime), 1f, 0f, 0f);
    }

    bool SelectAttack(Vector2 target, float distanceToTail)
    {
        Vector2 toPlayer = target - leader;
        bool forward = toPlayer.x * facing >= -faceDeadZone;
        float distance = toPlayer.magnitude;
        float bite = lastAttack != State.Bite && head.BiteFrames == 10 && forward &&
            distance <= biteRange ? biteWeight : 0f;
        float water = lastAttack != State.Laser && head.SpitFrames == 12 && laser.IsReady
            ? laserWeight * (distance >= laserPreferredRange ? 1f : nearLaserWeight) : 0f;
        float tail = lastAttack != State.Tail && distanceToTail <= tailRange
            ? tailWeight * (forward ? forwardTailWeight : 1f) : 0f;
        float total = bite + water + tail;
        if (total <= 0f)
            return false;

        float choice = UnityEngine.Random.value * total;
        State attack = bite > 0f && (choice < bite || water + tail == 0f) ? State.Bite :
            water > 0f && (choice < bite + water || tail == 0f) ? State.Laser : State.Tail;
        lastAttack = attack;
        attackStart = leader;
        playerHit = released = impactPlayed = false;
        Enter(attack);
        return true;
    }

    void UpdateBite(float elapsed)
    {
        int on = Mathf.Clamp(biteOnFrame, 5, 8);
        int off = Mathf.Clamp(biteOffFrame, on + 1, 9);
        float strikeAt = biteStart + coilDuration;
        float hitAt = strikeAt + strikeDuration;
        float retractAt = hitAt + clampDuration;
        int frame;
        if (elapsed < biteStart)
        {
            frame = 0;
        }
        else if (elapsed < strikeAt)
        {
            float progress = (elapsed - biteStart) / coilDuration;
            TurnToward(TargetPosition(), attackStart);
            float coil = coilEase.Evaluate(progress);
            Pose(ClampTo(attackStart - Vector2.right * (facing * coilDistance * coil), headBounds),
                0.55f, coil, 0f);
            frame = Frame(1, 3, progress);
        }
        else if (elapsed < hitAt)
        {
            LockStrike();
            float progress = (elapsed - strikeAt) / strikeDuration;
            Pose(Vector2.Lerp(strikeStart, strikeEnd, strikeEase.Evaluate(progress)),
                0.2f, 1f - progress, 0f);
            frame = Frame(3, on, progress);
        }
        else if (elapsed < retractAt)
        {
            LockStrike();
            Pose(strikeEnd, 0.12f, 0f, 0f);
            frame = Frame(on, off, (elapsed - hitAt) / clampDuration);
        }
        else
        {
            LockStrike();
            float progress = (elapsed - retractAt) / retractDuration;
            Pose(Vector2.Lerp(strikeEnd, attackStart, retractEase.Evaluate(Mathf.Clamp01(progress))),
                Mathf.Clamp01(progress), 0f, 0f);
            frame = Frame(off, head.BiteFrames, progress);
            if (progress >= 1f)
            {
                FinishAttack();
                return;
            }
        }

        head.ShowBite(frame);
        biteTrigger.Hitbox.enabled = frame >= on && frame < off;
    }

    void LockStrike()
    {
        if (released)
            return;

        released = true;
        strikeStart = ClampTo(attackStart - Vector2.right * (facing * coilDistance), headBounds);
        Vector2 aim = TargetPosition() - strikeStart;
        if (aim.sqrMagnitude < 0.001f || aim.x * facing < 0f)
            aim = Vector2.right * facing;
        Vector2 direction = aim.normalized;
        // Clamp distance along the line, preserving the release direction at the wall.
        float distance = lungeDistance;
        LimitTravel(strikeStart.x, direction.x, headBounds.xMin, headBounds.xMax, ref distance);
        LimitTravel(strikeStart.y, direction.y, headBounds.yMin, headBounds.yMax, ref distance);
        strikeEnd = strikeStart + direction * Mathf.Max(0f, distance);
    }

    static void LimitTravel(float value, float direction, float min, float max, ref float distance)
    {
        if (Mathf.Abs(direction) > 0.0001f)
            distance = Mathf.Min(distance, ((direction > 0 ? max : min) - value) / direction);
    }

    void UpdateLaser(float elapsed)
    {
        float releaseAt = 5 * spitFrameDuration;
        if (elapsed < releaseAt)
            TurnToward(TargetPosition(), leader);
        Pose(attackStart, 0.63f, 0f, 0f);
        if (elapsed < releaseAt)
        {
            int frame = Mathf.FloorToInt(elapsed / spitFrameDuration);
            head.ShowSpit(frame);
            if (frame >= 2)
                laser.Charge(mouth.position, AimFromMouth(), (elapsed - 2 * spitFrameDuration) / (3 * spitFrameDuration));
            return;
        }

        if (!released)
        {
            released = true;
            beamDirection = AimFromMouth();
        }

        float beamTime = elapsed - releaseAt;
        float fadeTime = beamTime - beamDuration;
        if (fadeTime < 0f)
        {
            // Hold the last open frame, index 9, via explicit Animator sampling.
            head.ShowSpit(Mathf.Min(9, 5 + Mathf.FloorToInt(beamTime / spitFrameDuration)));
            Vector2 direction = Quaternion.Euler(0f, 0f, beamSweepDegreesPerSecond * beamTime) * beamDirection;
            laser.DrawBeam(mouth.position, direction, beamTime, false);
        }
        else if (fadeTime < Mathf.Max(laser.FadeDuration, 2 * spitFrameDuration))
        {
            head.ShowSpit(Mathf.Min(11, 10 + Mathf.FloorToInt(fadeTime / spitFrameDuration)));
            if (fadeTime < laser.FadeDuration)
            {
                Vector2 direction = Quaternion.Euler(0f, 0f, beamSweepDegreesPerSecond * beamDuration) * beamDirection;
                laser.DrawBeam(mouth.position, direction, fadeTime, true);
            }
            else
                laser.Stop();
        }
        else
            FinishAttack();
    }

    Vector2 AimFromMouth()
    {
        Vector2 aim = TargetPosition() - (Vector2)mouth.position;
        return aim.sqrMagnitude > 0.001f ? aim.normalized : Vector2.right * facing;
    }

    void UpdateTail(float elapsed)
    {
        float impactAt = tailRise + tailDrop;
        float releaseAt = impactAt + tailImpactGrace;
        if (elapsed < tailRise)
        {
            float progress = tailRiseEase.Evaluate(elapsed / tailRise);
            Pose(ClampTo(attackStart + Vector2.up * (tailLift * progress), headBounds), 0.3f, 0f, progress);
            return;
        }

        bool damaging = elapsed < releaseAt;
        foreach (BossAttackTrigger trigger in tailTriggers)
            trigger.Hitbox.enabled = damaging;

        if (elapsed < impactAt)
        {
            float progress = tailDropEase.Evaluate((elapsed - tailRise) / tailDrop);
            Pose(ClampTo(attackStart + Vector2.up * Mathf.Lerp(tailLift, -0.26f, progress), headBounds), 0.2f, 0f,
                Mathf.Lerp(1f, -0.34f, progress));
            return;
        }

        if (!impactPlayed)
        {
            impactPlayed = true;
            WaterImpact?.Invoke();
        }

        float recovery = Mathf.Clamp01((elapsed - releaseAt) / tailRecover);
        Pose(attackStart + Vector2.down * (0.26f * (1f - recovery)), recovery, 0f, -0.34f * (1f - recovery));
        if (recovery >= 1f)
            FinishAttack();
    }

    void UpdateDeath(float elapsed)
    {
        float progress = Mathf.Clamp01(elapsed / deathDuration);
        if (head.DeathFrames > 0)
            head.ShowDeath(Frame(0, head.DeathFrames, progress));
        float fade = 0.9f * Mathf.Clamp01(fadeCurve.Evaluate(progress));
        ApplyFade(bodySprites, fade);
        if (fadeHead)
            ApplyFade(headSprites, fade);
        leader = attackStart + Vector2.down * (sinkDistance * Mathf.SmoothStep(0f, 1f, progress));
        chain.Pose(leader, 0f, 0f, 0f, true);

        if (elapsed >= deathDuration + deathHold)
        {
            Defeated?.Invoke();
            Destroy(gameObject);
            enabled = false;
        }
    }

    public void TakeHookHit(int damage, KnockbackAttack attack, Transform attacker)
    {
        if (damage <= 0 || (state != State.Swim && !IsAttacking()) ||
            Time.time < nextDamageAt || lastHitFrame == Time.frameCount)
            return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        lastHitFrame = Time.frameCount;
        nextDamageAt = Time.time + hookHitCooldown;
        hitFlash.Flash();
        if (CurrentHealth > 0)
        {
            knockback.Apply(attack, attacker);
            return;
        }

        StopAttacks();
        SetVulnerable(false);
        UnregisterHookTargets();
        knockback.Cancel();
        attackStart = leader;
        head.ShowDeath(0);
        Enter(State.Death);
    }

    public void TryHitPlayer(CharacterHealth target, Transform source)
    {
        if (target != player || playerHit || !IsAttacking())
            return;

        playerHit = true;
        int damage = state == State.Bite ? biteDamage : state == State.Laser ? laserDamage : tailDamage;
        target.TakeDamage(damage, source);
    }

    void OnDestroy()
    {
        if (state == State.Intro)
            IsAnyBossEmerging = false;
        UnregisterHookTargets();
    }

    void UnregisterHookTargets()
    {
        if (hook == null)
            return;

        if (headHurtbox != null)
            hook.UnregisterTarget(headHurtbox.gameObject);
        if (bodyHurtbox != null)
            hook.UnregisterTarget(bodyHurtbox.gameObject);
    }

    void SetVulnerable(bool value)
    {
        foreach (Collider2D hurt in hurtColliders)
            hurt.enabled = value;
    }

    void StopAttacks()
    {
        biteTrigger.Hitbox.enabled = false;
        foreach (BossAttackTrigger tail in tailTriggers)
            tail.Hitbox.enabled = false;
        laser.Stop();
    }

    void FinishAttack()
    {
        StopAttacks();
        head.ShowStatic();
        Enter(State.Swim);
    }

    void Enter(State next)
    {
        state = next;
        startedAt = Time.time;
        IsAnyBossEmerging = state == State.Intro;
    }

    void Pose(Vector2 position, float swim, float coil, float tail)
    {
        leader = position;
        // Knockback moves the rigidbody. Consume the displacement into the head path.
        Vector2 push = (Vector2)transform.position - bodyOrigin;
        if (push.sqrMagnitude > 0.0000001f)
        {
            transform.position = new Vector3(bodyOrigin.x, bodyOrigin.y, transform.position.z);
            leader = ClampTo(leader + push, state == State.Swim ? swimBounds : headBounds);
        }
        chain.Pose(leader, swim, coil, tail, false);
    }

    bool CanAdvance(float direction, float distance, float lift)
    {
        Rect bounds = state == State.Swim ? swimBounds : headBounds;
        return bounds.Contains(leader + new Vector2(direction * distance, lift));
    }

    void TurnToward(Vector2 target, Vector2 pivot)
    {
        float delta = target.x - pivot.x;
        if (Mathf.Abs(delta) <= faceDeadZone)
            return;

        facing = Mathf.Sign(delta);
        rig.localScale = new Vector3(facing, 1f, 1f);
    }

    static Vector2 ClampTo(Vector2 value, Rect bounds)
    {
        return new Vector2(Mathf.Clamp(value.x, bounds.xMin, bounds.xMax),
            Mathf.Clamp(value.y, bounds.yMin, bounds.yMax));
    }

    Vector2 TargetPosition() => player != null ? (Vector2)player.transform.position : leader + Vector2.right * facing;
    bool IsAttacking() => state == State.Bite || state == State.Laser || state == State.Tail;

    static int Frame(int first, int end, float progress)
    {
        return Mathf.Clamp(first + Mathf.FloorToInt(progress * (end - first)), first, end - 1);
    }

    void ApplyFade(SpriteRenderer[] sprites, float amount)
    {
        foreach (SpriteRenderer sprite in sprites)
        {
            sprite.GetPropertyBlock(properties);
            properties.SetFloat(FadeAmount, amount);
            sprite.SetPropertyBlock(properties);
        }
    }
}
