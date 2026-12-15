using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Animator), typeof(BoxCollider2D))]
[RequireComponent(typeof(HitFlash), typeof(KnockbackReceiver))]
public class EnemyBrute : MonoBehaviour, IDamageable
{
    enum BehaviorState
    {
        Spawn, Idle, Chase, Punch, GuardRaise, GuardHold, GuardBlock, GuardLower,
        Counter, Recovery, Death
    }

    [SerializeField] BruteAttackHitbox punchHitbox;
    [SerializeField] BruteAttackHitbox counterHitbox;
    [SerializeField] BruteAttackHitbox spawnHitbox;
    [SerializeField] Vector2 spawnStartOffset = new Vector2(0f, -2f);
    [SerializeField, Min(0f)] float launchJumpHeight = 1.5f;
    [SerializeField, Min(1)] int maxHealth = 15;
    [SerializeField, Min(0f)] float moveSpeed = 1.8f;
    [SerializeField, Min(0f)] float detectionRange = 8f;
    [SerializeField, Min(0f)] float punchRange = 1.35f;
    [SerializeField, Min(0f)] float punchVerticalRange = 0.75f;
    [SerializeField, Min(0f)] float punchCooldown = 1.4f;
    [SerializeField, Min(0f)] float chainWindow = 2f;
    [SerializeField, Min(0f)] float guardHoldDuration = 2f;
    [SerializeField, Min(0f)] float guardBlockDuration = 0.08f;
    [SerializeField, Min(0f)] float counterRecovery = 0.35f;
    [SerializeField, Min(0f)] float counterHitStopSeconds = 0.09f;
    [SerializeField, Min(0f)] float hitInvulnerability = 0.3f;
    [SerializeField] ParticleSystem blockSpark;
    [SerializeField] LayerMask terrainMask = 1;
    [SerializeField, Min(0f)] float groundForwardOffset = 0.15f;
    [SerializeField, Min(0f)] float groundProbeLift = 0.08f;
    [SerializeField, Min(0f)] float groundCheckLength = 0.28f;
    [SerializeField, Min(0f)] float wallCheckLength = 0.15f;

    static readonly int StateParameter = Animator.StringToHash("State");

    public event Action OnDeath;
    public int CurrentHealth { get; private set; }
    public bool SpawnAnimationFinished => AnimationFinished(BehaviorState.Spawn);
    public Vector2 SpawnStartOffset => spawnStartOffset;
    public float LaunchJumpHeight => launchJumpHeight;

    Rigidbody2D body;
    BoxCollider2D bodyCollider;
    Animator animator;
    HitFlash hitFlash;
    KnockbackReceiver knockback;
    Transform target;
    Collider2D targetCollider;
    BehaviorState state;
    float stateEndsAt;
    float nextPunchAt;
    float nextDamageAt;
    float chainEndsAt;
    bool hasFirstHit;
    bool guardQueued;
    bool spawnHitArmed;
    bool spawnHitHadPhysicsStep;
    Vector3 spawnStartPosition;
    Vector3 spawnLandingPosition;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
        animator = GetComponent<Animator>();
        hitFlash = GetComponent<HitFlash>();
        knockback = GetComponent<KnockbackReceiver>();
        knockback.Bind(bodyCollider, CanAdvance, GetKnockbackState);
        CurrentHealth = maxHealth;
        EnterState(BehaviorState.Idle);
    }

    public void BeginSpawn(Transform player, Vector3 landingPosition)
    {
        target = player;
        targetCollider = player.GetComponent<Collider2D>();
        spawnStartPosition = transform.position;
        spawnLandingPosition = landingPosition;
        EnterState(BehaviorState.Spawn);
    }

    public void FinishSpawn()
    {
        if (state != BehaviorState.Spawn)
            return;

        transform.position = spawnLandingPosition;
        EnterState(BehaviorState.Idle);
        spawnHitbox.Arm();
        spawnHitArmed = true;
        spawnHitHadPhysicsStep = false;
    }

    void Update()
    {
        switch (state)
        {
            case BehaviorState.Spawn:
                UpdateSpawnTrajectory();
                break;
            case BehaviorState.Punch:
                if (AnimationFinished(state))
                    EnterState(BehaviorState.Idle);
                break;
            case BehaviorState.GuardRaise:
                if (AnimationFinished(state))
                    EnterState(BehaviorState.GuardHold, guardHoldDuration);
                break;
            case BehaviorState.GuardHold:
                if (Time.time >= stateEndsAt)
                    EnterState(BehaviorState.GuardLower);
                break;
            case BehaviorState.GuardBlock:
                if (Time.time >= stateEndsAt)
                {
                    FaceTarget();
                    EnterState(BehaviorState.Counter);
                }
                break;
            case BehaviorState.GuardLower:
                if (AnimationFinished(state))
                    FinishGuard(BehaviorState.Idle);
                break;
            case BehaviorState.Counter:
                if (AnimationFinished(state))
                    FinishGuard(BehaviorState.Recovery, counterRecovery);
                break;
            case BehaviorState.Recovery:
                if (Time.time >= stateEndsAt)
                    EnterState(BehaviorState.Idle);
                break;
        }
    }

    void FixedUpdate()
    {
        if (spawnHitArmed)
        {
            if (!spawnHitHadPhysicsStep)
            {
                spawnHitHadPhysicsStep = true;
                return;
            }

            spawnHitbox.Disarm();
            spawnHitArmed = false;
        }

        if (state != BehaviorState.Idle && state != BehaviorState.Chase)
            return;

        if (guardQueued && !knockback.IsPushing)
        {
            guardQueued = false;
            EnterState(BehaviorState.GuardRaise);
            return;
        }

        if (target == null)
        {
            EnterLocomotion(BehaviorState.Idle);
            return;
        }

        Vector2 difference = TargetCenter() - (Vector2)bodyCollider.bounds.center;
        if (difference.sqrMagnitude > detectionRange * detectionRange)
        {
            EnterLocomotion(BehaviorState.Idle);
            return;
        }

        FaceTarget();
        float direction = Mathf.Sign(difference.x);
        if (Mathf.Abs(difference.x) <= punchRange)
        {
            if (Mathf.Abs(difference.y) <= punchVerticalRange && Time.time >= nextPunchAt &&
                !TerrainAhead(bodyCollider.bounds.center, new Vector2(direction, 0f), Mathf.Abs(difference.x)))
            {
                nextPunchAt = Time.time + punchCooldown;
                EnterState(BehaviorState.Punch);
            }
            else
            {
                EnterLocomotion(BehaviorState.Idle);
            }
            return;
        }

        if (!CanAdvance(direction))
        {
            EnterLocomotion(BehaviorState.Idle);
            return;
        }

        EnterLocomotion(BehaviorState.Chase);
        MoveHorizontally(direction * moveSpeed);
    }

    public void TakeDamage(int damage)
    {
        TakeDamage(damage, null);
    }

    public void TakeDamage(int damage, Transform attacker)
    {
        TakeDamage(damage, attacker, default);
    }

    public void TakeDamage(int damage, Transform attacker, KnockbackAttack attackKnockback)
    {
        if (damage <= 0 || state == BehaviorState.Spawn || state == BehaviorState.Death)
            return;

        if (state == BehaviorState.GuardHold)
        {
            if (Time.time < stateEndsAt)
            {
                if (blockSpark != null)
                    blockSpark.Play();
                EnterState(BehaviorState.GuardBlock, guardBlockDuration);
                return;
            }
            EnterState(BehaviorState.GuardLower);
        }

        if (state == BehaviorState.GuardBlock || state == BehaviorState.Counter)
            return;

        bool guarding = state == BehaviorState.GuardRaise || state == BehaviorState.GuardLower;
        if (!guarding && Time.time < nextDamageAt)
            return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        hitFlash.Flash();
        if (CurrentHealth == 0)
        {
            EnterState(BehaviorState.Death);
            knockback.Cancel();
            bodyCollider.enabled = false;
            body.simulated = false;
            GameSession.Instance?.GrantEnemyDefeatedLoot();
            OnDeath?.Invoke();
            Destroy(gameObject);
            return;
        }

        knockback.Apply(attackKnockback, attacker);
        if (guarding)
            return;

        nextDamageAt = Time.time + hitInvulnerability;
        if (guardQueued)
            return;

        if (hasFirstHit && Time.time <= chainEndsAt)
        {
            hasFirstHit = false;
            guardQueued = true;
            return;
        }

        hasFirstHit = true;
        chainEndsAt = Time.time + chainWindow;
    }

    public void EnablePunchHitbox()
    {
        if (state == BehaviorState.Punch)
            punchHitbox.Arm();
    }

    public void EnableCounterHitbox()
    {
        if (state == BehaviorState.Counter)
            counterHitbox.Arm(counterHitStopSeconds);
    }

    public void DisableAttackHitboxes()
    {
        punchHitbox.Disarm();
        counterHitbox.Disarm();
    }

    void OnDisable()
    {
        DisableAttackHitboxes();
        spawnHitbox.Disarm();
        spawnHitArmed = false;
    }

    void FinishGuard(BehaviorState nextState, float duration = 0f)
    {
        hasFirstHit = false;
        nextDamageAt = Time.time;
        EnterState(nextState, duration);
    }

    void EnterLocomotion(BehaviorState locomotionState)
    {
        if (state != locomotionState)
            EnterState(locomotionState);
        else if (locomotionState == BehaviorState.Idle)
            MoveHorizontally(0f);
    }

    void EnterState(BehaviorState nextState, float duration = 0f)
    {
        DisableAttackHitboxes();
        spawnHitbox.Disarm();
        spawnHitArmed = false;
        MoveHorizontally(0f);
        state = nextState;
        stateEndsAt = Time.time + duration;
        animator.SetInteger(StateParameter, (int)nextState);
        animator.Play("Base Layer." + nextState, 0, 0f);
    }

    bool AnimationFinished(BehaviorState expected)
    {
        AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
        return current.shortNameHash == Animator.StringToHash(expected.ToString()) && current.normalizedTime >= 1f;
    }

    void UpdateSpawnTrajectory()
    {
        AnimatorStateInfo animation = animator.GetCurrentAnimatorStateInfo(0);
        if (animation.shortNameHash != Animator.StringToHash(BehaviorState.Spawn.ToString()))
            return;

        float progress = Mathf.Clamp01(animation.normalizedTime);
        float horizontalProgress = 1f - (1f - progress) * (1f - progress);
        float arcHeight = 4f * launchJumpHeight * progress * (1f - progress);
        transform.position = new Vector3(
            Mathf.Lerp(spawnStartPosition.x, spawnLandingPosition.x, horizontalProgress),
            Mathf.Lerp(spawnStartPosition.y, spawnLandingPosition.y, progress) + arcHeight,
            Mathf.Lerp(spawnStartPosition.z, spawnLandingPosition.z, progress));
    }

    Vector2 TargetCenter()
    {
        return targetCollider != null ? (Vector2)targetCollider.bounds.center : (Vector2)target.position;
    }

    void FaceTarget()
    {
        if (target == null)
            return;

        float difference = TargetCenter().x - transform.position.x;
        if (difference == 0f)
            return;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * Mathf.Sign(difference);
        transform.localScale = scale;
    }

    void MoveHorizontally(float velocity)
    {
        knockback.SetMoveSpeed(velocity);
    }

    KnockbackState GetKnockbackState()
    {
        switch (state)
        {
            case BehaviorState.Idle: return KnockbackState.Idle;
            case BehaviorState.Chase: return KnockbackState.Moving;
            case BehaviorState.Punch: return KnockbackState.Attack;
            case BehaviorState.GuardRaise: return KnockbackState.GuardRaise;
            case BehaviorState.GuardHold: return KnockbackState.GuardHold;
            case BehaviorState.GuardBlock: return KnockbackState.GuardBlock;
            case BehaviorState.GuardLower: return KnockbackState.GuardLower;
            case BehaviorState.Counter: return KnockbackState.Counter;
            case BehaviorState.Recovery: return KnockbackState.Recovery;
            default: return KnockbackState.None;
        }
    }

    bool CanAdvance(float direction, float travel = 0f, float lift = 0f)
    {
        Bounds bounds = bodyCollider.bounds;
        Vector2 wallOrigin = new Vector2(bounds.center.x + direction * bounds.extents.x, bounds.center.y);
        Vector2 groundOrigin = new Vector2(
            wallOrigin.x + direction * (groundForwardOffset + travel), bounds.min.y + groundProbeLift);
        return TerrainAhead(groundOrigin, Vector2.down, groundCheckLength + lift) &&
            !TerrainAhead(wallOrigin, new Vector2(direction, 0f), wallCheckLength);
    }

    bool TerrainAhead(Vector2 origin, Vector2 direction, float distance)
    {
        foreach (RaycastHit2D hit in Physics2D.RaycastAll(origin, direction, distance, terrainMask))
        {
            if (!hit.collider.isTrigger && hit.rigidbody != body)
                return true;
        }
        return false;
    }
}
