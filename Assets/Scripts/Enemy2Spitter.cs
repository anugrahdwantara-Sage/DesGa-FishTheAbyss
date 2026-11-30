using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(Collider2D))]
public class Enemy2Spitter : MonoBehaviour, IDamageable
{
    enum BehaviorState
    {
        Idle,
        Spawning,
        Attacking,
        Hurting,
        Dead
    }

    [SerializeField] Transform target;
    [SerializeField] Transform mouthPoint;
    [SerializeField] GameObject projectilePrefab;
    [SerializeField] int maxHealth = 3;
    [SerializeField] float detectRange = 12f;
    [SerializeField] float attackRange = 9f;
    [SerializeField] float keepDistance = 6f;
    [SerializeField] float attackCooldown = 2.5f;
    [SerializeField] float chaseSpeed = 1.5f;
    [SerializeField] float launchJumpHeight = 1.5f;
    [SerializeField] Vector2 spawnStartOffset = new Vector2(0f, -2f);
    [SerializeField] LayerMask lineOfSightMask = -1;
    [SerializeField] LayerMask groundMask = -1;
    [SerializeField] LayerMask wallMask = -1;
    [SerializeField] float groundForwardOffset = 0.2f;
    [SerializeField] float groundCheckLength = 0.25f;
    [SerializeField] float wallOriginOffset = 0.05f;
    [SerializeField] float wallCheckLength = 0.4f;
    [SerializeField] float edgeRecheckInterval = 0.2f;
    [SerializeField] float knockbackSpeed = 2f;
    [SerializeField] float knockbackDuration = 0.15f;

    public event Action OnDeath;

    public int CurrentHealth => currentHealth;
    public bool IsDead => state == BehaviorState.Dead;
    public float LaunchJumpHeight => launchJumpHeight;
    public Vector2 SpawnStartOffset => spawnStartOffset;

    static readonly int AttackTrigger = Animator.StringToHash("Attack");
    static readonly int HurtTrigger = Animator.StringToHash("Hurt");
    static readonly int IsDeadParameter = Animator.StringToHash("IsDead");

    Rigidbody2D body;
    Animator animator;
    Collider2D bodyCollider;
    Collider2D[] bodyColliders;
    BehaviorState state;
    int currentHealth;
    bool projectileReleased;
    bool hurtQueued;
    bool attackAnimationEntered;
    bool hurtAnimationEntered;
    Transform queuedHurtAttacker;
    float nextAttackTime;
    float knockbackTimer;
    float nextEdgeRecheckTime;
    float blockedDirection;
    float facingDirection = 1f;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        bodyCollider = GetComponent<Collider2D>();
        bodyColliders = GetComponentsInChildren<Collider2D>();
        currentHealth = Mathf.Max(1, maxHealth);
        SetFacingDirection(transform.localScale.x < 0f ? -1f : 1f);
        body.constraints |= RigidbodyConstraints2D.FreezeRotation;
    }

    void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                target = player.transform;
        }

        if (target == null)
            Debug.LogWarning("Enemy2Spitter has no target. Assign a Player Transform or use the Player tag.", this);

        PlayIdle();
    }

    void Update()
    {
        if (state == BehaviorState.Dead)
            return;

        if (state == BehaviorState.Spawning)
        {
            StopHorizontalMovement();
            PlayIdle();
            return;
        }

        if (state == BehaviorState.Attacking)
        {
            StopHorizontalMovement();
            UpdateAttackState();
            return;
        }

        if (state == BehaviorState.Hurting)
        {
            UpdateHurtState();
            return;
        }

        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                target = player.transform;
        }

        if (target == null)
        {
            StopHorizontalMovement();
            PlayIdle();
            return;
        }

        Vector2 targetPosition = GetTargetCenter();
        Vector2 difference = targetPosition - (Vector2)transform.position;
        float distance = difference.magnitude;
        if (distance > detectRange)
        {
            StopHorizontalMovement();
            PlayIdle();
            return;
        }

        float direction = Mathf.Sign(difference.x);
        if (direction != 0f)
            SetFacingDirection(direction);

        if (distance <= attackRange && Time.time >= nextAttackTime && HasLineOfSight(targetPosition))
        {
            BeginAttack();
            return;
        }

        if (distance > keepDistance)
        {
            TryChase(direction);
            return;
        }

        StopHorizontalMovement();
        PlayIdle();
    }

    void FixedUpdate()
    {
        if (state == BehaviorState.Dead)
            return;

        float direction = Mathf.Sign(body.linearVelocity.x);
        if (direction != 0f && !HasGroundAhead(direction))
            StopHorizontalMovement();

        if (state == BehaviorState.Spawning)
        {
            StopHorizontalMovement();
            return;
        }

        if (state == BehaviorState.Attacking)
        {
            StopHorizontalMovement();
            return;
        }

        if (state != BehaviorState.Hurting || knockbackTimer <= 0f)
            return;

        knockbackTimer -= Time.fixedDeltaTime;
        if (knockbackTimer <= 0f)
        {
            knockbackTimer = 0f;
            StopHorizontalMovement();
        }
    }

    public void TakeDamage(int damage)
    {
        TakeDamage(damage, null);
    }

    public void BeginSpawn()
    {
        if (state == BehaviorState.Dead)
            return;

        state = BehaviorState.Spawning;
        knockbackTimer = 0f;
        StopHorizontalMovement();
        PlayIdle();
    }

    public void FinishSpawn()
    {
        if (state != BehaviorState.Spawning)
            return;

        state = BehaviorState.Idle;
        PlayIdle();
    }

    public void TakeDamage(int damage, Transform attacker)
    {
        if (damage <= 0)
        {
            Debug.LogError("Damage must be greater than zero.", this);
            return;
        }

        if (state == BehaviorState.Dead)
            return;

        currentHealth = Mathf.Max(0, currentHealth - damage);
        if (currentHealth == 0)
        {
            Die();
            return;
        }

        if (state == BehaviorState.Attacking && projectileReleased)
        {
            hurtQueued = true;
            queuedHurtAttacker = attacker;
            return;
        }

        if (state == BehaviorState.Hurting)
            return;

        ApplyKnockback(attacker);
        state = BehaviorState.Hurting;
        hurtAnimationEntered = false;
        projectileReleased = false;
        hurtQueued = false;
        queuedHurtAttacker = null;
        animator.ResetTrigger(AttackTrigger);
        animator.ResetTrigger(HurtTrigger);
        animator.SetTrigger(HurtTrigger);
    }

    public void FireProjectile()
    {
        if (state != BehaviorState.Attacking || projectileReleased)
            return;

        projectileReleased = true;
        if (mouthPoint == null)
        {
            Debug.LogError("Assign the MouthPoint child Transform.", this);
            return;
        }

        if (projectilePrefab == null)
        {
            Debug.LogError("Assign the Enemy2 projectile prefab.", this);
            return;
        }

        Vector2 origin = mouthPoint.position;
        Vector2 targetPosition = target != null
            ? GetTargetCenter()
            : origin + Vector2.right * facingDirection;
        Vector2 direction = (targetPosition - origin).normalized;
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.right * facingDirection;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        GameObject projectileObject = Instantiate(
            projectilePrefab,
            mouthPoint.position,
            Quaternion.Euler(0f, 0f, angle));

        SpitterProjectile projectile = projectileObject.GetComponent<SpitterProjectile>();
        if (projectile == null)
        {
            Debug.LogError("The projectile prefab needs a SpitterProjectile component.", projectileObject);
            Destroy(projectileObject);
            return;
        }

        projectile.Initialize(this, target, direction);
    }

    Vector2 GetTargetCenter()
    {
        if (target == null)
            return transform.position;

        Collider2D targetCollider = target.GetComponent<Collider2D>();
        if (targetCollider == null)
            targetCollider = target.GetComponentInChildren<Collider2D>();

        return targetCollider != null ? (Vector2)targetCollider.bounds.center : (Vector2)target.position;
    }

    bool HasLineOfSight(Vector2 targetPosition)
    {
        Vector2 origin = bodyCollider != null
            ? (Vector2)bodyCollider.bounds.center
            : (Vector2)transform.position;
        Vector2 direction = targetPosition - origin;
        float distance = direction.magnitude;
        if (distance <= 0.01f)
            return true;

        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, direction / distance, distance, lineOfSightMask);
        RaycastHit2D closestHit = default;
        float closestDistance = float.PositiveInfinity;
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hitCollider = hits[i].collider;
            if (hitCollider == null || hitCollider.isTrigger || BelongsToThisEnemy(hitCollider))
                continue;

            if (hits[i].distance < closestDistance)
            {
                closestHit = hits[i];
                closestDistance = hits[i].distance;
            }
        }

        if (closestHit.collider == null)
            return true;

        if (closestHit.transform == target || closestHit.transform.IsChildOf(target))
            return true;

        IDamageable targetDamageable = target.GetComponentInParent<IDamageable>();
        IDamageable hitDamageable = closestHit.collider.GetComponentInParent<IDamageable>();
        return targetDamageable != null && ReferenceEquals(targetDamageable, hitDamageable);
    }

    void TryChase(float direction)
    {
        if (direction == 0f)
        {
            StopHorizontalMovement();
            PlayIdle();
            return;
        }

        if (blockedDirection != 0f && direction == blockedDirection)
        {
            if (Time.time < nextEdgeRecheckTime)
            {
                StopHorizontalMovement();
                PlayIdle();
                return;
            }
        }
        else
        {
            blockedDirection = 0f;
        }

        if (!HasGroundAhead(direction) || HasWallAhead(direction))
        {
            blockedDirection = direction;
            nextEdgeRecheckTime = Time.time + Mathf.Max(0.01f, edgeRecheckInterval);
            StopHorizontalMovement();
            PlayIdle();
            return;
        }

        blockedDirection = 0f;
        body.linearVelocity = new Vector2(direction * chaseSpeed, body.linearVelocity.y);
        PlayIdle();
    }

    bool HasGroundAhead(float direction)
    {
        Bounds bounds = GetBodyBounds();
        Vector2 origin = new Vector2(
            bounds.center.x + direction * (bounds.extents.x + groundForwardOffset),
            bounds.min.y + 0.04f);
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, groundCheckLength, groundMask);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hitCollider = hits[i].collider;
            if (hitCollider != null && !hitCollider.isTrigger && !BelongsToThisEnemy(hitCollider))
                return true;
        }

        return false;
    }

    bool HasWallAhead(float direction)
    {
        Bounds bounds = GetBodyBounds();
        Vector2 origin = new Vector2(
            bounds.center.x + direction * (bounds.extents.x + wallOriginOffset),
            bounds.center.y);
        RaycastHit2D[] hits = Physics2D.RaycastAll(
            origin,
            Vector2.right * direction,
            wallCheckLength,
            wallMask);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hitCollider = hits[i].collider;
            if (hitCollider == null || hitCollider.isTrigger || BelongsToThisEnemy(hitCollider))
                continue;

            if (target != null &&
                (hitCollider.transform == target || hitCollider.transform.IsChildOf(target)))
                continue;

            return true;
        }

        return false;
    }

    void BeginAttack()
    {
        state = BehaviorState.Attacking;
        attackAnimationEntered = false;
        projectileReleased = false;
        hurtQueued = false;
        nextAttackTime = Time.time + Mathf.Max(0f, attackCooldown);
        StopHorizontalMovement();
        animator.ResetTrigger(AttackTrigger);
        animator.SetTrigger(AttackTrigger);
    }

    void UpdateAttackState()
    {
        AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
        if (current.IsName("Attack"))
        {
            attackAnimationEntered = true;
            if (current.normalizedTime < 1f)
                return;
        }
        else if (!attackAnimationEntered)
        {
            return;
        }

        if (hurtQueued)
        {
            state = BehaviorState.Hurting;
            hurtAnimationEntered = false;
            hurtQueued = false;
            projectileReleased = false;
            ApplyKnockback(queuedHurtAttacker);
            queuedHurtAttacker = null;
            animator.ResetTrigger(HurtTrigger);
            animator.SetTrigger(HurtTrigger);
        }
        else
        {
            state = BehaviorState.Idle;
            projectileReleased = false;
            PlayIdle();
        }
    }

    void UpdateHurtState()
    {
        AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
        if (current.IsName("Hurt"))
        {
            hurtAnimationEntered = true;
            if (current.normalizedTime < 1f)
                return;
        }
        else if (!hurtAnimationEntered)
        {
            return;
        }

        if (hurtAnimationEntered)
        {
            state = BehaviorState.Idle;
            PlayIdle();
        }
    }

    void ApplyKnockback(Transform attacker)
    {
        float direction;
        if (attacker == null)
        {
            direction = -facingDirection;
        }
        else
        {
            float deltaX = transform.position.x - attacker.position.x;
            direction = Mathf.Abs(deltaX) > 0.01f ? Mathf.Sign(deltaX) : -facingDirection;
        }

        bool safeToMove = HasGroundAhead(direction) && !HasWallAhead(direction);
        knockbackTimer = safeToMove ? Mathf.Max(0f, knockbackDuration) : 0f;
        body.linearVelocity = new Vector2(
            safeToMove ? direction * knockbackSpeed : 0f,
            body.linearVelocity.y);
    }

    void Die()
    {
        state = BehaviorState.Dead;
        body.linearVelocity = Vector2.zero;
        body.simulated = false;
        for (int i = 0; i < bodyColliders.Length; i++)
        {
            if (bodyColliders[i] != null)
                bodyColliders[i].enabled = false;
        }

        animator.SetBool(IsDeadParameter, true);
        OnDeath?.Invoke();
        Destroy(gameObject);
    }

    bool BelongsToThisEnemy(Collider2D other)
    {
        return other.GetComponentInParent<Enemy2Spitter>() == this;
    }

    Bounds GetBodyBounds()
    {
        return bodyCollider != null
            ? bodyCollider.bounds
            : new Bounds(transform.position, new Vector3(1f, 1f, 0f));
    }

    void SetFacingDirection(float direction)
    {
        facingDirection = direction < 0f ? -1f : 1f;
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * facingDirection;
        transform.localScale = scale;
    }

    void StopHorizontalMovement()
    {
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
    }

    void PlayIdle()
    {
        AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
        if (!current.IsName("Idle"))
            animator.Play("Idle", 0, 0f);
    }

    void OnDrawGizmosSelected()
    {
        Bounds bounds = GetComponent<Collider2D>() != null
            ? GetComponent<Collider2D>().bounds
            : new Bounds(transform.position, new Vector3(1f, 1f, 0f));

        for (int i = 0; i < 2; i++)
        {
            float direction = i == 0 ? -1f : 1f;
            Vector3 groundOrigin = new Vector3(
                bounds.center.x + direction * (bounds.extents.x + groundForwardOffset),
                bounds.min.y + 0.04f,
                transform.position.z);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(groundOrigin, groundOrigin + Vector3.down * groundCheckLength);

            Vector3 wallOrigin = new Vector3(
                bounds.center.x + direction * (bounds.extents.x + wallOriginOffset),
                bounds.center.y,
                transform.position.z);
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(wallOrigin, wallOrigin + Vector3.right * direction * wallCheckLength);
        }
    }
}
