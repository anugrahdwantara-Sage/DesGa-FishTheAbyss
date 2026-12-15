using System;
using UnityEngine;

[RequireComponent(typeof(HitFlash), typeof(KnockbackReceiver), typeof(Rigidbody2D))]
public class Boss : MonoBehaviour
{
    enum State { Hidden, Intro, Swim, Bite, Laser, Tail, Dash, Death }
    enum DashPhase { Prepare, Lock, Charge, Reposition, Return }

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
    [SerializeField] BossDashFX dashFX;
    [SerializeField] BossAttackTrigger dashTrigger;
    [SerializeField, Min(0.1f)] float dashHitboxThickness = 0.95f;

    [Header("Flight and intro")]
    [SerializeField, Min(1)] int maxHealth = 24;
    [SerializeField, Min(0f)] float hookHitCooldown = 0.12f;
    [SerializeField, Min(0.1f)] float introDuration = 1.5f;
    [SerializeField] Vector2 spawnStartOffset = new Vector2(0f, -5f);
    [SerializeField, Min(0f)] float launchJumpHeight = 1.5f;
    [SerializeField, Min(0f)] float introFlyOffset = 2f;
    [SerializeField, Range(0.1f, 1f)] float emergePortion = 0.72f;
    [SerializeField, Min(0f)] float hoverAltitude = 2f;
    [SerializeField, Min(0f)] float hoverAmplitude = 0.26f;
    [SerializeField, Min(0f)] float hoverSpeed = 2.1f;
    [SerializeField, Min(0f)] float submergedDip = 0f;
    [SerializeField, Min(0f)] float followSpeed = 5.5f;
    [SerializeField, Min(0f)] float faceDeadZone = 1.15f;

    [Header("Selection")]
    [SerializeField, Min(0f)] float attackCooldown = 1.05f;
    [SerializeField, Min(0f)] float biteRange = 6f;
    [SerializeField, Min(0f)] float laserPreferredRange = 6f;
    [SerializeField, Min(0f)] float tailRange = 5f;
    [SerializeField, Min(0f)] float biteWeight = 3f;
    [SerializeField, Min(0f)] float laserWeight = 2.5f;
    [SerializeField, Min(0f)] float tailWeight = 2f;
    [SerializeField, Min(0f)] float dashWeight = 2.4f;
    [SerializeField, Min(0f)] float dashCooldown = 4.5f;
    [SerializeField, Range(0f, 1f)] float nearLaserWeight = 0.16f;
    [SerializeField, Range(0f, 1f)] float forwardTailWeight = 0.33f;
    [SerializeField] bool debugAttackLog;

    [Header("Phase 2")]
    [SerializeField, Range(0f, 1f)] float phase2HealthRatio = 0.5f;
    [SerializeField, Min(0)] int phase2ExtraDashPasses = 1;
    [SerializeField, Range(0.25f, 1f)] float phase2TelegraphScale = 0.65f;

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

    [Header("Dash")]
    [SerializeField, Min(1)] int dashDamage = 1;
    [SerializeField, Min(1)] int dashPasses = 3;
    [SerializeField] float[] allowedDashAngles = { 0f, 18f, -18f, 30f, -30f };
    [SerializeField, Min(0.05f)] float dashTelegraphFirst = 0.8f;
    [SerializeField, Min(0.05f)] float dashTelegraphFollowup = 0.5f;
    [SerializeField, Min(0f)] float dashTrackRate = 4f;
    [SerializeField, Min(0f)] float dashRecoilDistance = 0.5f;
    [SerializeField, Min(0.02f)] float dashRecoilDuration = 0.1f;
    [SerializeField, Min(0.02f)] float dashEaseInDuration = 0.1f;
    [SerializeField, Min(0.02f)] float dashBodyStraightenDuration = 0.15f;
    [SerializeField, Min(1f)] float dashSpeed = 30f;
    [SerializeField, Min(0f)] float dashPassPause = 0.25f;
    [SerializeField, Min(0.1f)] float dashReturnDuration = 1.2f;
    [SerializeField, Min(0.2f)] float dashEdgeInset = 1.8f;
    [SerializeField, Min(0.2f)] float dashOffscreenMargin = 1.6f;
    [SerializeField, Min(1f)] float dashPrepareMoveSpeed = 18f;
    [SerializeField, Range(0f, 1f)] float dashBurstShakeScale = 0.45f;

    [Header("Death")]
    [SerializeField] bool fadeHead = true;
    [SerializeField, Min(0.1f)] float deathDuration = 1.5f;
    [SerializeField, Min(0f)] float deathHold = 0.65f;
    [SerializeField, Min(0f)] float deathGravity = 18f;
    [SerializeField, Min(0.5f)] float deathMaxFallSpeed = 16f;
    [SerializeField, Min(0f)] float deathWaterDrag = 10f;
    [SerializeField] LayerMask deathTerrainMask = 1;
    [SerializeField] AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    static readonly int FadeAmount = Shader.PropertyToID("_FadeAmount");
    public event Action Defeated;
    public event Action WaterImpact;
    public event Action<float> DashBurst;
    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsEmerging => state == State.Intro;
    public bool IsPhase2 => CurrentHealth <= Mathf.CeilToInt(maxHealth * phase2HealthRatio);
    public static bool IsAnyBossEmerging { get; private set; }

    readonly RaycastHit2D[] deathHits = new RaycastHit2D[2];

    State state;
    State lastAttack;
    HitFlash hitFlash;
    KnockbackReceiver knockback;
    MaterialPropertyBlock properties;
    CharacterHealth player;
    PlayerAttack hook;
    Camera arenaCamera;
    Vector2 anchor;
    Vector2 bodyOrigin;
    Rect swimBounds;
    Rect headBounds;
    Rect arenaBounds;
    Rect pondWaterBounds;
    Vector2 leader;
    Vector2 attackStart;
    Vector2 strikeStart;
    Vector2 strikeEnd;
    Vector2 beamDirection;
    float facing = 1f;
    float startedAt;
    float nextDamageAt;
    float nextDashAllowedAt;
    float breathCooldownEndsAt;
    float farSince;
    float forcedDashReadyAt;
    int lastHitFrame = -1;
    bool playerHit;
    bool released;
    bool impactPlayed;
    bool isFar;
    bool hasSelectedAttack;
    bool forceDashAfterBreath;

    DashPhase dashPhase;
    float dashPhaseStartedAt;
    int dashPassIndex;
    int dashTotalPasses;
    float dashSide;
    float dashStraight;
    float localDashAngle;
    Vector2 dashDir;
    Vector2 dashStartAnchor;
    Vector2 dashPassStartPos;
    Vector2 dashRecoilStart;
    Vector2 dashReturnStart;
    Vector2 dashReturnControl;
    Vector2 dashReturnEnd;

    float deathVelocityY;
    float deathStraight;
    bool deathLanded;
    bool deathWaterSplashPlayed;

    void Awake()
    {
        CurrentHealth = maxHealth;
        hitFlash = GetComponent<HitFlash>();
        knockback = GetComponent<KnockbackReceiver>();
        knockback.Bind(knockbackProbe, CanAdvance, () => state == State.Swim ? KnockbackState.Moving :
            IsAttacking() && state != State.Dash ? KnockbackState.Attack : KnockbackState.None);
        properties = new MaterialPropertyBlock();
        SetVulnerable(false);
        StopAttacks();
        rig.gameObject.SetActive(false);
    }

    public void Begin(CharacterHealth target, Vector2 home, Rect swimArea, Rect reach)
    {
        Begin(target, home, swimArea, reach, null, swimArea, default);
    }

    public void Begin(CharacterHealth target, Vector2 home, Rect swimArea, Rect reach,
        Camera cameraRef, Rect roomArea, Rect pondWater)
    {
        if (state != State.Hidden || target == null)
            return;

        player = target;
        hook = target.GetComponent<PlayerAttack>();
        arenaCamera = cameraRef;
        anchor = home;
        bodyOrigin = transform.position;
        swimBounds = swimArea;
        headBounds = reach;
        arenaBounds = roomArea;
        pondWaterBounds = pondWater;
        leader = home + spawnStartOffset;
        rig.gameObject.SetActive(true);
        Enter(State.Intro);
    }

    void Update()
    {
        if (state == State.Hidden)
            return;

        UpdateDistanceState();
        float elapsed = Time.time - startedAt;
        switch (state)
        {
            case State.Intro: UpdateIntro(elapsed); break;
            case State.Swim: UpdateSwim(elapsed); break;
            case State.Bite: UpdateBite(elapsed); break;
            case State.Laser: UpdateLaser(elapsed); break;
            case State.Tail: UpdateTail(elapsed); break;
            case State.Dash: UpdateDash(); break;
            case State.Death: UpdateDeath(elapsed); break;
        }
    }

    void UpdateIntro(float elapsed)
    {
        float rise = Mathf.SmoothStep(0f, 1f, elapsed / (introDuration * emergePortion));
        Vector2 start = anchor + spawnStartOffset;
        Vector2 end = anchor + Vector2.up * introFlyOffset;
        float arcHeight = 4f * launchJumpHeight * rise * (1f - rise);
        Pose(Vector2.Lerp(start, end, rise) + Vector2.up * arcHeight, rise, 0f, 0f);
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
        float distanceToHead = Vector2.Distance(target, chain.Head.position);
        if (elapsed >= attackCooldown && SelectAttack(target, distanceToTail, distanceToHead))
            return;

        // Keep the exposed tail on the approach side until the slam can be chosen.
        if (distanceToTail > tailRange || lastAttack == State.Tail || tailWeight <= 0f)
            TurnToward(target, leader);
        float targetX = Mathf.Clamp(target.x - facing * 1.35f, swimBounds.xMin, swimBounds.xMax);
        float hover = Mathf.Sin(Time.time * hoverSpeed);
        float baseHoverY = Mathf.Clamp(target.y + hoverAltitude, swimBounds.yMin, swimBounds.yMax);
        float y = baseHoverY + hover * hoverAmplitude - Mathf.Max(0f, -hover) * submergedDip;
        Vector2 wanted = ClampTo(new Vector2(targetX, y), swimBounds);
        Pose(Vector2.MoveTowards(leader, wanted, followSpeed * Time.deltaTime), 1f, 0f, 0f);
    }

    bool SelectAttack(Vector2 target, float distanceToTail, float distanceToHead)
    {
        Vector2 toPlayer = target - leader;
        bool forward = toPlayer.x * facing >= -faceDeadZone;
        float distance = toPlayer.magnitude;
        State attack;
        bool selected;

        if (!hasSelectedAttack)
        {
            selected = TryChooseWeightedAttack(distanceToTail, distance, forward, true, out attack);
        }
        else if (isFar)
        {
            if (forceDashAfterBreath)
            {
                selected = Time.time >= forcedDashReadyAt;
                attack = State.Dash;
                if (selected)
                    forceDashAfterBreath = false;
            }
            else if (Time.time - farSince >= 0.6f &&
                     Time.time >= breathCooldownEndsAt &&
                     lastAttack != State.Laser &&
                     head.SpitFrames > 0 && laser.IsReady)
            {
                attack = State.Laser;
                selected = true;
            }
            else
            {
                selected = Time.time >= nextDashAllowedAt && dashWeight > 0f;
                attack = State.Dash;
            }
        }
        else
        {
            forceDashAfterBreath = false;
            selected = TryChooseWeightedAttack(distanceToTail, distance, forward, false, out attack);
        }

        if (!selected)
            return false;

        lastAttack = attack;
        hasSelectedAttack = true;
        attackStart = leader;
        playerHit = released = impactPlayed = false;
        LogAttackDecision(attack, distanceToHead);
        if (attack == State.Dash)
            BeginDashAttack();
        else
            Enter(attack);
        return true;
    }

    bool TryChooseWeightedAttack(
        float distanceToTail, float distance, bool forward, bool allowLaser, out State attack)
    {
        float bite = lastAttack != State.Bite && head.BiteFrames > 0 && forward &&
            distance <= biteRange ? biteWeight : 0f;
        float water = allowLaser && lastAttack != State.Laser && head.SpitFrames > 0 && laser.IsReady
            ? laserWeight * (distance >= laserPreferredRange ? 1f : nearLaserWeight) : 0f;
        float tail = lastAttack != State.Tail && distanceToTail <= tailRange
            ? tailWeight * (forward ? forwardTailWeight : 1f) : 0f;
        float dash = lastAttack != State.Dash && dashWeight > 0f && Time.time >= nextDashAllowedAt
            ? dashWeight : 0f;

        float total = bite + water + tail + dash;
        if (total <= 0f)
        {
            attack = State.Swim;
            return false;
        }

        float choice = UnityEngine.Random.value * total;
        if (choice < bite)
            attack = State.Bite;
        else if (choice < bite + water)
            attack = State.Laser;
        else if (choice < bite + water + tail)
            attack = State.Tail;
        else
            attack = State.Dash;
        return true;
    }

    void UpdateDistanceState()
    {
        if (player == null || state == State.Death)
            return;

        float distance = Vector2.Distance(chain.Head.position, player.transform.position);
        float meleeRange = Mathf.Max(biteRange, tailRange);
        if (!isFar && distance > meleeRange + 2f)
        {
            isFar = true;
            farSince = Time.time;
        }
        else if (isFar && distance < meleeRange + 1f)
        {
            isFar = false;
        }
    }

    void LogAttackDecision(State attack, float distance)
    {
        if (!debugAttackLog)
            return;

        float cooldownLeft = Mathf.Max(0f, breathCooldownEndsAt - Time.time);
        string attackName = attack == State.Laser ? "Breath (Laser)" : attack.ToString();
        Debug.Log(
            $"Boss attack decision: {attackName}; MC distance {distance:F2}; {(isFar ? "FAR" : "NEAR")}; breath cooldown {cooldownLeft:F2}s.",
            this);
    }

    void BeginDashAttack()
    {
        dashPassIndex = 0;
        dashTotalPasses = dashPasses + (IsPhase2 ? phase2ExtraDashPasses : 0);
        dashStraight = 0f;
        localDashAngle = 0f;

        Rect view = GetCameraViewport();
        Vector2 target = TargetPosition();
        dashSide = leader.x <= target.x ? -1f : 1f;
        float anchorX = dashSide < 0f ? view.xMin + dashEdgeInset : view.xMax - dashEdgeInset;
        float anchorY = Mathf.Clamp(leader.y,
            Mathf.Max(view.yMin + 1.4f, arenaBounds.yMin + 1.5f),
            Mathf.Min(view.yMax - 1.4f, arenaBounds.yMax - 1.5f));
        dashStartAnchor = new Vector2(anchorX, anchorY);
        dashPassStartPos = leader;
        dashDir = ComputeAllowedDashDirection(dashStartAnchor, target, dashSide);
        dashPhase = DashPhase.Prepare;
        dashPhaseStartedAt = Time.time;
        Enter(State.Dash);
    }

    void UpdateDash()
    {
        float phaseElapsed = Time.time - dashPhaseStartedAt;
        Rect view = GetCameraViewport();

        switch (dashPhase)
        {
            case DashPhase.Prepare:
            {
                float duration = (dashPassIndex == 0 ? dashTelegraphFirst : dashTelegraphFollowup) *
                    (IsPhase2 ? phase2TelegraphScale : 1f);
                duration = Mathf.Max(0.1f, duration);

                Vector2 desiredDir = ComputeAllowedDashDirection(dashStartAnchor, TargetPosition(), dashSide);
                float trackT = Mathf.Clamp01(dashTrackRate * Time.deltaTime);
                dashDir = Vector2.Lerp(dashDir, desiredDir, trackT).normalized;

                float requiredSpeed = Vector2.Distance(dashPassStartPos, dashStartAnchor) / Mathf.Max(0.05f, duration * 0.72f);
                float moveSpeed = Mathf.Max(dashPrepareMoveSpeed, requiredSpeed);
                leader = Vector2.MoveTowards(leader, dashStartAnchor, moveSpeed * Time.deltaTime);

                UpdateDashOrientation(dashDir, applyTilt: false);
                head.ShowStatic();
                chain.Pose(leader, 1f, 0f, 0f, false, 0f, 0f);

                if (dashFX != null)
                {
                    Vector2 telegraphPos = IsInsideView(leader, view, 0.7f)
                        ? leader
                        : ClampToViewEdge(leader, view, 0.85f);
                    dashFX.ShowTelegraph(telegraphPos, dashDir, phaseElapsed);
                }

                if (dashTrigger != null)
                    dashTrigger.Hitbox.enabled = false;

                if (phaseElapsed >= duration)
                {
                    dashFX?.HideTelegraph();
                    dashDir = ComputeAllowedDashDirection(leader, TargetPosition(), dashSide);
                    dashRecoilStart = leader;
                    dashPhase = DashPhase.Lock;
                    dashPhaseStartedAt = Time.time;
                }
                break;
            }

            case DashPhase.Lock:
            {
                float t = Mathf.Clamp01(phaseElapsed / Mathf.Max(0.01f, dashRecoilDuration));
                float easeIn = t * t;
                leader = dashRecoilStart - dashDir * (dashRecoilDistance * easeIn);
                UpdateDashOrientation(dashDir, applyTilt: true);
                head.ShowStatic();
                chain.Pose(leader, 0.35f, 0f, 0f, false, 0f, localDashAngle * easeIn);

                if (phaseElapsed >= dashRecoilDuration)
                {
                    dashStartAnchor = leader;
                    playerHit = false;
                    dashFX?.PlayBurst(leader, dashDir);
                    DashBurst?.Invoke(dashBurstShakeScale);
                    if (dashTrigger != null)
                        dashTrigger.Hitbox.enabled = true;
                    dashFX?.StartTrail(leader, dashDir, chain.BodyLength);
                    UpdateDashHitbox();
                    dashPhase = DashPhase.Charge;
                    dashPhaseStartedAt = Time.time;
                }
                break;
            }

            case DashPhase.Charge:
            {
                float accel = Mathf.Clamp01(phaseElapsed / Mathf.Max(0.01f, dashEaseInDuration));
                float speed = dashSpeed * (accel * accel);
                leader += dashDir * (speed * Time.deltaTime);

                dashStraight = Mathf.Clamp01(phaseElapsed / Mathf.Max(0.01f, dashBodyStraightenDuration));
                UpdateDashOrientation(dashDir, applyTilt: true);
                head.ShowStatic();
                chain.Pose(leader, 0f, 0f, 0f, false, dashStraight, localDashAngle);
                dashFX?.UpdateTrail(leader, dashDir);
                UpdateDashHitbox();

                Vector2 tailTip = (Vector2)chain.Tail.position - dashDir * 0.75f;
                bool headOut = IsPastExitEdge(leader, view, dashDir, dashOffscreenMargin);
                bool tailOut = IsPastExitEdge(tailTip, view, dashDir, dashOffscreenMargin);
                bool safetyOut = Vector2.Distance(leader, dashStartAnchor) > 80f;

                if ((headOut && tailOut) || safetyOut)
                {
                    if (dashTrigger != null)
                        dashTrigger.Hitbox.enabled = false;
                    bool anyTrailVisible = dashFX != null && dashFX.IsTrailVisibleIn(view);
                    dashFX?.StopTrail(anyTrailVisible);
                    dashPhase = DashPhase.Reposition;
                    dashPhaseStartedAt = Time.time;
                }
                break;
            }

            case DashPhase.Reposition:
            {
                chain.Pose(leader, 0f, 0f, 0f, false, 1f, localDashAngle);
                if (phaseElapsed < dashPassPause)
                    break;

                if (dashPassIndex + 1 < dashTotalPasses)
                {
                    dashPassIndex++;
                    PlanNextDashPass(view, out dashSide, out dashStartAnchor, out Vector2 offscreenStart, out dashDir);
                    leader = offscreenStart;
                    dashPassStartPos = offscreenStart;
                    dashStraight = 0f;
                    UpdateDashOrientation(dashDir, applyTilt: false);
                    chain.SnapStraight(leader, 0f);
                    dashPhase = DashPhase.Prepare;
                    dashPhaseStartedAt = Time.time;
                }
                else
                {
                    dashReturnStart = leader;
                    dashReturnEnd = ClampTo(TargetPosition() + Vector2.up * hoverAltitude, swimBounds);
                    float arcTop = Mathf.Min(
                        arenaBounds.height > 0f ? arenaBounds.yMax - 1.5f : swimBounds.yMax + 2f,
                        Mathf.Max(dashReturnStart.y, dashReturnEnd.y) + 2.2f);
                    dashReturnControl = new Vector2((dashReturnStart.x + dashReturnEnd.x) * 0.5f, arcTop);
                    dashPhase = DashPhase.Return;
                    dashPhaseStartedAt = Time.time;
                }
                break;
            }

            case DashPhase.Return:
            {
                float t = Mathf.Clamp01(phaseElapsed / Mathf.Max(0.05f, dashReturnDuration));
                float s = Mathf.SmoothStep(0f, 1f, t);
                float inv = 1f - s;
                leader = (inv * inv) * dashReturnStart + (2f * inv * s) * dashReturnControl + (s * s) * dashReturnEnd;

                TurnToward(TargetPosition(), leader);
                bool inView = IsInsideView(leader, view, 0f);
                float restoreT = inView ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((s - 0.1f) / 0.55f)) : 0f;
                float straightRemaining = 1f - restoreT;
                chain.Pose(leader, 1f - straightRemaining, 0f, 0f, false,
                    straightRemaining, localDashAngle * straightRemaining);

                if (t >= 1f)
                {
                    nextDashAllowedAt = Time.time + dashCooldown;
                    FinishAttack();
                }
                break;
            }
        }
    }

    void PlanNextDashPass(Rect view, out float side, out Vector2 startAnchor, out Vector2 offscreenStart, out Vector2 dir)
    {
        Vector2 target = TargetPosition();
        side = -dashSide;
        float anchorX = side < 0f ? view.xMin + dashEdgeInset : view.xMax - dashEdgeInset;

        float minY = Mathf.Max(view.yMin + 1.3f, arenaBounds.height > 0f ? arenaBounds.yMin + 1.5f : view.yMin + 1.3f);
        float maxY = Mathf.Min(view.yMax - 1.3f, arenaBounds.height > 0f ? arenaBounds.yMax - 1.5f : view.yMax - 1.3f);
        if (maxY < minY)
            maxY = minY;

        float chosenAngle = 0f;
        if (allowedDashAngles != null && allowedDashAngles.Length > 0)
            chosenAngle = allowedDashAngles[UnityEngine.Random.Range(0, allowedDashAngles.Length)];

        float dx = Mathf.Max(1f, Mathf.Abs(target.x - anchorX));
        float desiredAnchorY = target.y - Mathf.Tan(chosenAngle * Mathf.Deg2Rad) * dx;
        float anchorY = Mathf.Clamp(desiredAnchorY, minY, maxY);

        startAnchor = new Vector2(anchorX, anchorY);
        dir = ComputeAllowedDashDirection(startAnchor, target, side);

        float spawnOffset = chain.BodyLength + dashOffscreenMargin + 1f;
        offscreenStart = new Vector2(
            side < 0f ? view.xMin - spawnOffset : view.xMax + spawnOffset,
            anchorY);
    }

    Vector2 ComputeAllowedDashDirection(Vector2 from, Vector2 target, float originSide)
    {
        float xSign = originSide < 0f ? 1f : -1f;
        Vector2 aim = target - from;
        if (aim.x * xSign <= 0.1f)
            aim.x = xSign * Mathf.Max(2f, Mathf.Abs(aim.x));

        float rawAngle = Mathf.Atan2(aim.y, Mathf.Abs(aim.x)) * Mathf.Rad2Deg;
        float snappedAngle = rawAngle;
        if (allowedDashAngles != null && allowedDashAngles.Length > 0)
        {
            float bestDiff = float.MaxValue;
            foreach (float candidate in allowedDashAngles)
            {
                float diff = Mathf.Abs(rawAngle - candidate);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    snappedAngle = candidate;
                }
            }
        }

        float rad = snappedAngle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(rad) * xSign, Mathf.Sin(rad)).normalized;
    }

    void UpdateDashOrientation(Vector2 direction, bool applyTilt)
    {
        facing = direction.x < 0f ? -1f : 1f;
        rig.localScale = new Vector3(facing, 1f, 1f);
        localDashAngle = applyTilt ? Mathf.Atan2(direction.y, Mathf.Abs(direction.x)) * Mathf.Rad2Deg : 0f;
    }

    void UpdateDashHitbox()
    {
        if (dashTrigger == null || !(dashTrigger.Hitbox is CapsuleCollider2D capsule))
            return;

        Vector2 headPos = chain.Head.position;
        Vector2 tailPos = (Vector2)chain.Tail.position - dashDir * 0.65f;
        Vector2 center = (headPos + tailPos) * 0.5f;
        float length = Vector2.Distance(headPos, tailPos) + 0.9f;
        float angle = Mathf.Atan2(dashDir.y, dashDir.x) * Mathf.Rad2Deg;

        capsule.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, 0f, angle));
        capsule.direction = CapsuleDirection2D.Horizontal;
        capsule.size = new Vector2(Mathf.Max(dashHitboxThickness, length), dashHitboxThickness);
        capsule.offset = Vector2.zero;
    }

    Rect GetCameraViewport()
    {
        if (arenaCamera == null)
            return swimBounds;

        float halfH = arenaCamera.orthographicSize;
        float halfW = halfH * arenaCamera.aspect;
        Vector2 pos = arenaCamera.transform.position;
        return new Rect(pos.x - halfW, pos.y - halfH, halfW * 2f, halfH * 2f);
    }

    static bool IsInsideView(Vector2 point, Rect view, float inset)
    {
        return point.x >= view.xMin + inset && point.x <= view.xMax - inset &&
               point.y >= view.yMin + inset && point.y <= view.yMax - inset;
    }

    static Vector2 ClampToViewEdge(Vector2 point, Rect view, float inset)
    {
        return new Vector2(
            Mathf.Clamp(point.x, view.xMin + inset, view.xMax - inset),
            Mathf.Clamp(point.y, view.yMin + inset, view.yMax - inset));
    }

    static bool IsPastExitEdge(Vector2 point, Rect view, Vector2 dir, float margin)
    {
        if (dir.x > 0.1f && point.x > view.xMax + margin)
            return true;
        if (dir.x < -0.1f && point.x < view.xMin - margin)
            return true;
        if (dir.y > 0.1f && point.y > view.yMax + margin)
            return true;
        if (dir.y < -0.1f && point.y < view.yMin - margin)
            return true;
        return false;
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

        if (!deathLanded)
        {
            bool inPond = pondWaterBounds.width > 0f && pondWaterBounds.height > 0f &&
                leader.x >= pondWaterBounds.xMin && leader.x <= pondWaterBounds.xMax &&
                leader.y <= pondWaterBounds.yMax && leader.y >= pondWaterBounds.yMin;

            if (inPond)
            {
                if (!deathWaterSplashPlayed)
                {
                    deathWaterSplashPlayed = true;
                    WaterImpact?.Invoke();
                }
                deathVelocityY = Mathf.MoveTowards(deathVelocityY, -1.6f, deathWaterDrag * Time.deltaTime);
            }
            else
            {
                deathVelocityY = Mathf.Max(-deathMaxFallSpeed, deathVelocityY - deathGravity * Time.deltaTime);
            }

            float fallDistance = Mathf.Max(0f, -deathVelocityY * Time.deltaTime);
            if (fallDistance > 0f)
            {
                var filter = new ContactFilter2D { useTriggers = false };
                filter.SetLayerMask(deathTerrainMask);
                int hitCount = Physics2D.Raycast(leader, Vector2.down, filter, deathHits, fallDistance + 0.35f);
                if (hitCount > 0 && deathHits[0].collider != null)
                {
                    float restY = deathHits[0].point.y + 0.25f;
                    leader.y = Mathf.Min(leader.y, restY);
                    deathVelocityY = 0f;
                    deathLanded = true;
                }
                else
                {
                    leader.y += deathVelocityY * Time.deltaTime;
                    if (arenaBounds.height > 0f && leader.y <= arenaBounds.yMin + 0.5f)
                    {
                        leader.y = arenaBounds.yMin + 0.5f;
                        deathVelocityY = 0f;
                        deathLanded = true;
                    }
                }
            }
        }

        deathStraight = Mathf.MoveTowards(deathStraight, 0f, 3f * Time.deltaTime);
        chain.Pose(leader, 0f, 0f, 0f, true, deathStraight, 0f);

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
            if (state != State.Dash)
                knockback.Apply(attack, attacker);
            return;
        }

        deathStraight = state == State.Dash ? dashStraight : 0f;
        deathVelocityY = 0f;
        deathLanded = false;
        deathWaterSplashPlayed = false;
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
        int damage = state == State.Bite ? biteDamage
            : state == State.Laser ? laserDamage
            : state == State.Dash ? dashDamage
            : tailDamage;
        int healthBefore = target.CurrentHealth;
        target.TakeDamage(damage, source);
        if (target.CurrentHealth < healthBefore && !target.IsDead &&
            source != null && source.TryGetComponent(out BossAttackTrigger attackTrigger))
            HitStop.Request(attackTrigger.HitStopSeconds);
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
        if (dashTrigger != null)
            dashTrigger.Hitbox.enabled = false;
        dashFX?.StopAll();
        laser.Stop();
    }

    void FinishAttack()
    {
        if (state == State.Laser)
        {
            breathCooldownEndsAt = Time.time + (IsPhase2 ? 7f : 9f);
            forceDashAfterBreath = true;
            forcedDashReadyAt = Time.time + 0.5f;
        }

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
            leader = state == State.Dash
                ? leader + push
                : ClampTo(leader + push, state == State.Swim ? swimBounds : headBounds);
        }
        chain.Pose(leader, swim, coil, tail, false);
    }

    bool CanAdvance(float direction, float distance, float lift)
    {
        if (state == State.Dash)
            return false;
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
    bool IsAttacking() => state == State.Bite || state == State.Laser || state == State.Tail || state == State.Dash;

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

    void OnDrawGizmosSelected()
    {
        DrawRectGizmo(swimBounds, new Color(0.2f, 0.9f, 1f, 0.7f));
        DrawRectGizmo(headBounds, new Color(1f, 0.85f, 0.2f, 0.5f));

        if (state == State.Dash)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(dashStartAnchor, 0.35f);
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(dashPassStartPos, 0.35f);
            Gizmos.color = Color.red;
            Gizmos.DrawLine(dashStartAnchor, dashStartAnchor + dashDir * 16f);
        }
    }

    static void DrawRectGizmo(Rect rect, Color color)
    {
        if (rect.width <= 0f || rect.height <= 0f)
            return;

        Gizmos.color = color;
        Vector3 center = new Vector3(rect.center.x, rect.center.y, 0f);
        Vector3 size = new Vector3(rect.width, rect.height, 0f);
        Gizmos.DrawWireCube(center, size);
    }
}
