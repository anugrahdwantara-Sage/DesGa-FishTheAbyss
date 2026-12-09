using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(PlayerAttack))]
[RequireComponent(typeof(HitFlash), typeof(KnockbackReceiver))]
public class Enemy1AI : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] float moveSpeed = 2f;
    [SerializeField] float detectionRange = 8f;
    [SerializeField] float attackRange = 1.4f;
    [SerializeField] float attackCooldown = 1.5f;
    [SerializeField] float attackDuration = 0.75f;
    [SerializeField] float launchJumpHeight = 1.5f;
    [SerializeField] Vector2 spawnStartOffset = new Vector2(0f, -2f);
    [SerializeField] LayerMask groundMask = -1;
    [SerializeField] float groundForwardOffset = 0.2f;
    [SerializeField] float groundCheckLength = 0.25f;
    [SerializeField] float chaseJumpForce = 8f;
    [SerializeField] float chaseJumpCooldown = 0.8f;
    [SerializeField] float chaseJumpTargetHeight = 0.35f;
    [SerializeField, Min(0f)] float hitInvulnerability = 0.15f;

    public float LaunchJumpHeight => launchJumpHeight;
    public Vector2 SpawnStartOffset => spawnStartOffset;

    readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
    Rigidbody2D body;
    Collider2D bodyCollider;
    Animator animator;
    SpriteRenderer spriteRenderer;
    PlayerAttack playerAttack;
    KnockbackReceiver knockback;
    string currentAnimation;
    float attackTimer;
    float attackCooldownTimer;
    float chaseJumpCooldownTimer;
    float nextDamageAt;
    bool isBreaching;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        playerAttack = GetComponent<PlayerAttack>();
        knockback = GetComponent<KnockbackReceiver>();
        knockback.Bind(bodyCollider, HasGroundAhead, GetKnockbackState);
        body.constraints |= RigidbodyConstraints2D.FreezeRotation;
    }

    void FixedUpdate()
    {
        float direction = Mathf.Sign(body.linearVelocity.x);
        if (direction != 0f && !HasGroundAhead(direction))
            StopMoving();
    }

    void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
                target = player.transform;
        }

        if (target == null)
            Debug.LogWarning("Enemy1AI has no target. Assign the player Transform or use the Player tag.", this);
        else
            playerAttack.RegisterTarget(target.gameObject);

        if (!isBreaching)
            PlayAnimation("idle");
    }

    void Update()
    {
        if (isBreaching)
            return;

        attackCooldownTimer -= Time.deltaTime;
        chaseJumpCooldownTimer = Mathf.Max(0f, chaseJumpCooldownTimer - Time.deltaTime);

        if (attackTimer > 0f)
        {
            attackTimer -= Time.deltaTime;
            StopMoving();
            if (attackTimer <= 0f)
                PlayAnimation("idle");
            return;
        }

        if (target == null)
        {
            StopMoving();
            PlayAnimation("idle");
            return;
        }

        float differenceX = target.position.x - transform.position.x;
        float distanceX = Mathf.Abs(differenceX);
        if (distanceX > detectionRange)
        {
            StopMoving();
            PlayAnimation("idle");
            return;
        }

        if (spriteRenderer != null && distanceX > 0.01f)
            spriteRenderer.flipX = differenceX < 0f;

        float moveDirection = Mathf.Sign(differenceX);
        bool safeToAdvance = moveDirection == 0f || HasGroundAhead(moveDirection);
        if (safeToAdvance)
            TryJumpTowardTarget(moveDirection);

        if (distanceX <= attackRange)
        {
            StopMoving();
            if (attackCooldownTimer <= 0f)
            {
                attackTimer = attackDuration;
                attackCooldownTimer = attackCooldown;
                PlayAnimation("attack");
            }
            else
            {
                PlayAnimation("idle");
            }

            return;
        }

        if (!safeToAdvance)
        {
            StopMoving();
            PlayAnimation("idle");
            return;
        }

        knockback.SetMoveSpeed(moveDirection * moveSpeed);
        PlayAnimation("walk");
    }

    public bool TryAcceptHit()
    {
        if (isBreaching || Time.time < nextDamageAt)
            return false;

        nextDamageAt = Time.time + hitInvulnerability;
        return true;
    }

    KnockbackState GetKnockbackState()
    {
        if (isBreaching)
            return KnockbackState.None;
        if (attackTimer > 0f)
            return KnockbackState.Attack;

        return currentAnimation == "walk" ? KnockbackState.Moving : KnockbackState.Idle;
    }

    void TryJumpTowardTarget(float moveDirection)
    {
        if (chaseJumpCooldownTimer > 0f)
            return;

        bool targetIsHigher = target.position.y - transform.position.y > chaseJumpTargetHeight;
        bool grounded = IsGrounded();
        bool canLeapFromWater = targetIsHigher && body.linearVelocity.y <= 0f;
        if (!grounded && !canLeapFromWater)
            return;

        if (!targetIsHigher && !IsBlockedInDirection(moveDirection))
            return;

        body.linearVelocity = new Vector2(body.linearVelocity.x, chaseJumpForce);
        chaseJumpCooldownTimer = chaseJumpCooldown;
    }

    bool IsGrounded()
    {
        int contactCount = body.GetContacts(contacts);
        for (int i = 0; i < contactCount; i++)
        {
            if (contacts[i].normal.y > 0.5f)
                return true;
        }

        return false;
    }

    bool IsBlockedInDirection(float direction)
    {
        int contactCount = body.GetContacts(contacts);
        for (int i = 0; i < contactCount; i++)
        {
            if (contacts[i].normal.x * direction < -0.5f)
                return true;
        }

        return false;
    }

    bool HasGroundAhead(float direction, float travel = 0f, float lift = 0f)
    {
        if (bodyCollider == null || direction == 0f)
            return true;

        Bounds bounds = bodyCollider.bounds;
        Vector2 origin = new Vector2(
            bounds.center.x + direction * (bounds.extents.x + groundForwardOffset + travel),
            bounds.min.y + 0.04f);
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, groundCheckLength + lift, groundMask);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hitCollider = hits[i].collider;
            if (hitCollider == null || hitCollider.isTrigger ||
                hitCollider.GetComponentInParent<Enemy1AI>() == this)
                continue;

            return true;
        }

        return false;
    }

    public void BeginBreach()
    {
        isBreaching = true;
        attackTimer = 0f;
        StopMoving();
        PlayAnimation("breach");
    }

    public void FinishBreach()
    {
        isBreaching = false;
        PlayAnimation("idle");
    }

    public void AttackHitFrame()
    {
        playerAttack.PerformAttack(spriteRenderer != null && spriteRenderer.flipX);
    }

    void StopMoving()
    {
        knockback.SetMoveSpeed(0f);
    }

    void PlayAnimation(string animationName)
    {
        if (currentAnimation == animationName)
            return;

        animator.Play(animationName, 0, 0f);
        currentAnimation = animationName;
    }
}
