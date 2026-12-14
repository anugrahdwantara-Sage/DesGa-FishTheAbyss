using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(CharacterHealth))]
public class PlayerAttack : MonoBehaviour
{
    [SerializeField] Collider2D attackArea;
    [SerializeField] float facingRightOffsetX = 1.3f;
    [SerializeField] float facingLeftOffsetX = -1.3f;
    [SerializeField] int damage = 1;
    [SerializeField] KnockbackAttack knockback = new KnockbackAttack
    {
        fixedWorldDirection = Vector2.right,
        force = 3f,
        upwardForce = 0.6f,
        duration = 0.16f
    };

    readonly HashSet<GameObject> attackableTargets = new HashSet<GameObject>();
    readonly HashSet<GameObject> damagedTargets = new HashSet<GameObject>();
    readonly HashSet<Collider2D> hitColliders = new HashSet<Collider2D>();
    readonly List<Collider2D> overlappingColliders = new List<Collider2D>();
    ContactFilter2D overlapFilter;
    Vector3 attackAreaDefaultPosition;
    Vector2 attackAreaDefaultOffset;
    Animator animator;
    CharacterHealth characterHealth;
    CharMovement characterMovement;
    bool attackActive;
    bool hasFacingDirection;
    bool facingLeft;
    bool isPlayer;

    public bool IsAttackActive => attackActive;

    void Awake()
    {
        isPlayer = GetComponent<CharMovement>() != null;
        animator = GetComponent<Animator>();
        characterHealth = GetComponent<CharacterHealth>();
        characterMovement = GetComponent<CharMovement>();
        if (attackArea == null)
        {
            Transform areaTransform = transform.Find("attackarea");
            if (areaTransform != null)
                attackArea = areaTransform.GetComponent<Collider2D>();
        }

        if (attackArea == null)
        {
            Debug.LogError("Assign the attackarea child Collider2D.", this);
            return;
        }

        attackAreaDefaultPosition = attackArea.transform.localPosition;
        attackAreaDefaultOffset = attackArea.offset;
        overlapFilter.SetLayerMask(Physics2D.AllLayers);
        overlapFilter.useTriggers = true;

        if (isPlayer)
            EndAttackWindow();
    }

    void OnEnable()
    {
        if (isPlayer && attackArea != null)
            EndAttackWindow();
    }

    void OnDisable()
    {
        EndAttackWindow();
    }

    void FixedUpdate()
    {
        if (!attackActive)
            return;

        if (attackArea == null ||
            animator == null ||
            characterHealth == null ||
            characterMovement == null ||
            characterHealth.IsDead ||
            characterHealth.IsHurt ||
            InputLock.IsLocked ||
            UIState.IsAnyModalOpen ||
            characterMovement.IsFishing ||
            !animator.GetCurrentAnimatorStateInfo(0).IsName("attack"))
        {
            EndAttackWindow();
            return;
        }

        PerformAttack(facingLeft, knockback, true);
    }

    public void RegisterTarget(GameObject target)
    {
        if (target != null)
            attackableTargets.Add(target);
    }

    public void UnregisterTarget(GameObject target)
    {
        attackableTargets.Remove(target);
    }

    public void SetFacing(bool isFacingLeft)
    {
        if (attackArea == null || (hasFacingDirection && facingLeft == isFacingLeft))
            return;

        facingLeft = isFacingLeft;
        hasFacingDirection = true;

        if (isPlayer)
        {
            attackArea.transform.localPosition = attackAreaDefaultPosition;
            Vector2 offset = attackAreaDefaultOffset;
            offset.x = facingLeft ? -attackAreaDefaultOffset.x : attackAreaDefaultOffset.x;
            attackArea.offset = offset;
            Physics2D.SyncTransforms();
            return;
        }

        Vector3 localPosition = attackAreaDefaultPosition;
        localPosition.x = facingLeft ? facingLeftOffsetX : facingRightOffsetX;
        attackArea.transform.localPosition = localPosition;
        Physics2D.SyncTransforms();
    }

    public void PerformAttack(bool facingLeft)
    {
        PerformAttack(facingLeft, knockback);
    }

    public void PerformAttack(bool facingLeft, KnockbackAttack attackKnockback)
    {
        PerformAttack(facingLeft, attackKnockback, false);
    }

    public void BeginAttackWindow(bool isFacingLeft)
    {
        if (!isPlayer || attackArea == null)
            return;

        SetFacing(isFacingLeft);
        damagedTargets.Clear();
        hitColliders.Clear();
        attackActive = true;
        attackArea.enabled = true;
        Physics2D.SyncTransforms();
        PerformAttack(facingLeft, knockback, true);
    }

    public void EndAttackWindow()
    {
        attackActive = false;
        if (isPlayer && attackArea != null && attackArea.enabled)
        {
            attackArea.enabled = false;
            Physics2D.SyncTransforms();
        }
    }

    void PerformAttack(bool facingLeft, KnockbackAttack attackKnockback, bool skipAlreadyHit)
    {
        if (attackArea == null)
        {
            Debug.LogError("Cannot attack because the attackarea Collider2D is not assigned.", this);
            return;
        }

        SetFacing(facingLeft);

        if (!skipAlreadyHit)
            damagedTargets.Clear();
        overlappingColliders.Clear();
        attackArea.Overlap(overlapFilter, overlappingColliders);

        for (int i = 0; i < overlappingColliders.Count; i++)
        {
            Collider2D hit = overlappingColliders[i];
            GameObject target = hit.attachedRigidbody != null
                ? hit.attachedRigidbody.gameObject
                : hit.gameObject;

            bool isRegistered = attackableTargets.Contains(target);
            bool isSceneEnemy = isPlayer && (
                target.GetComponent<Enemy1AI>() != null ||
                target.GetComponent<Enemy2Spitter>() != null ||
                target.GetComponent<EnemyBrute>() != null);
            if ((!isRegistered && !isSceneEnemy) ||
                (skipAlreadyHit && hitColliders.Contains(hit)) ||
                !damagedTargets.Add(target))
                continue;

            if (skipAlreadyHit)
                hitColliders.Add(hit);

            IDamageable damageable = target.GetComponentInParent<IDamageable>();
            if (damageable == null)
            {
                Debug.LogError("Attack target needs an IDamageable component.", target);
                continue;
            }

            if (isPlayer)
                HitSound.PlayAttack(hit.bounds.center);
            damageable.TakeDamage(damage, transform, attackKnockback);
            CharacterHealth health = target.GetComponent<CharacterHealth>();
            Enemy2Spitter spitter = target.GetComponent<Enemy2Spitter>();
            if ((health != null && health.CurrentHealth <= 0) ||
                (spitter != null && spitter.IsDead))
                attackableTargets.Remove(target);
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (!attackActive ||
            attackArea == null ||
            !attackArea.enabled ||
            Camera.current == null ||
            Camera.current.cameraType != CameraType.SceneView)
            return;

        BoxCollider2D box = attackArea as BoxCollider2D;
        if (box == null)
            return;

        Color previousColor = Gizmos.color;
        Matrix4x4 previousMatrix = Gizmos.matrix;
        Gizmos.color = Color.red;
        Gizmos.matrix = box.transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.offset, box.size);
        Gizmos.matrix = previousMatrix;
        Gizmos.color = previousColor;
    }
#endif
}
