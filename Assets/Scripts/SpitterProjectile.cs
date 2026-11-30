using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Animator))]
public class SpitterProjectile : MonoBehaviour
{
    [SerializeField] float speed = 7f;
    [SerializeField] float arc;
    [SerializeField] float maxLifetime;
    [SerializeField] float cleanupDistance = 60f;
    [SerializeField] int damage = 1;
    [SerializeField] LayerMask hitMask = -1;
    [SerializeField] LayerMask ignoreMask;
    [SerializeField] bool hitOtherEnemies;
    [SerializeField] float impactDuration = 0.35f;

    public bool HasHit => hasHit;

    static readonly int HitTrigger = Animator.StringToHash("Hit");

    Rigidbody2D body;
    Collider2D projectileCollider;
    Animator animator;
    Enemy2Spitter owner;
    Transform target;
    Vector2 velocity;
    float age;
    bool initialized;
    bool hasHit;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        projectileCollider = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        projectileCollider.isTrigger = true;
        transform.localScale = Vector3.one;
    }

    public void Initialize(Enemy2Spitter projectileOwner, Transform playerTarget, Vector2 direction)
    {
        owner = projectileOwner;
        target = playerTarget;
        Vector2 launchDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        velocity = launchDirection * speed;
        body.linearVelocity = velocity;
        initialized = true;

        float angle = Mathf.Atan2(launchDirection.y, launchDirection.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        if (owner != null)
        {
            Collider2D[] ownerColliders = owner.GetComponentsInChildren<Collider2D>();
            for (int i = 0; i < ownerColliders.Length; i++)
            {
                if (ownerColliders[i] != null)
                    Physics2D.IgnoreCollision(projectileCollider, ownerColliders[i], true);
            }
        }
    }

    void Update()
    {
        if (!initialized || hasHit)
            return;

        age += Time.deltaTime;
        if (maxLifetime > 0f && age >= maxLifetime)
        {
            Destroy(gameObject);
            return;
        }

        Transform cleanupTarget = target;
        if (cleanupTarget == null && Camera.main != null)
            cleanupTarget = Camera.main.transform;

        if (cleanupTarget != null &&
            (cleanupTarget.position - transform.position).sqrMagnitude > cleanupDistance * cleanupDistance)
        {
            Destroy(gameObject);
        }
    }

    void FixedUpdate()
    {
        if (!initialized || hasHit)
            return;

        velocity += Vector2.up * arc * Time.fixedDeltaTime;
        body.MovePosition(body.position + velocity * Time.fixedDeltaTime);
        if (velocity.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            body.MoveRotation(angle);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TryHit(other);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        TryHit(collision.collider);
    }

    void TryHit(Collider2D other)
    {
        if (hasHit || ShouldIgnore(other))
            return;

        hasHit = true;
        velocity = Vector2.zero;
        body.linearVelocity = Vector2.zero;
        projectileCollider.enabled = false;

        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable != null)
            damageable.TakeDamage(damage, owner != null ? owner.transform : null);

        if (!animator.HasState(0, Animator.StringToHash("Base Layer.Impact")))
        {
            Debug.LogError("Projectile Animator needs an Impact state.", this);
            Destroy(gameObject, impactDuration);
            return;
        }

        animator.ResetTrigger(HitTrigger);
        animator.SetTrigger(HitTrigger);
        Destroy(gameObject, impactDuration + 0.1f);
    }

    bool ShouldIgnore(Collider2D other)
    {
        if (other == null)
            return true;

        int layerBit = 1 << other.gameObject.layer;
        if ((ignoreMask.value & layerBit) != 0 || (hitMask.value & layerBit) == 0)
            return true;

        if (owner != null && other.GetComponentInParent<Enemy2Spitter>() == owner)
            return true;

        if (other.GetComponentInParent<SpitterProjectile>() != null)
            return true;

        bool isEnemy = other.GetComponentInParent<Enemy2Spitter>() != null ||
            other.GetComponentInParent<Enemy1AI>() != null;
        if (isEnemy && !hitOtherEnemies)
            return true;

        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        return other.isTrigger && damageable == null;
    }

    public void FinishImpact()
    {
        if (hasHit)
            Destroy(gameObject);
    }
}
