using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class BruteAttackHitbox : MonoBehaviour
{
    [SerializeField] Vector2 size = Vector2.one;
    [SerializeField] Vector2 offset;
    [SerializeField, Min(0)] int damage = 1;

    BoxCollider2D hitbox;
    Transform attacker;
    bool hitPlayer;

    void Awake()
    {
        hitbox = GetComponent<BoxCollider2D>();
        attacker = GetComponentInParent<EnemyBrute>().transform;
        hitbox.size = size;
        hitbox.offset = offset;
        Disarm();
    }

    public void Arm()
    {
        if (hitbox.enabled || damage <= 0)
            return;

        hitPlayer = false;
        hitbox.enabled = true;
    }

    public void Disarm()
    {
        if (hitbox != null)
            hitbox.enabled = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TryHitPlayer(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        TryHitPlayer(other);
    }

    void TryHitPlayer(Collider2D other)
    {
        if (!hitbox.enabled || hitPlayer || other.isTrigger)
            return;

        CharacterHealth player = other.GetComponentInParent<CharacterHealth>();
        if (player == null || !player.CompareTag("Player"))
            return;

        hitPlayer = true;
        player.TakeDamage(damage, attacker);
    }

    void OnValidate()
    {
        BoxCollider2D trigger = GetComponent<BoxCollider2D>();
        if (trigger == null)
            return;

        trigger.size = size;
        trigger.offset = offset;
        trigger.isTrigger = true;
    }

    void OnDrawGizmosSelected()
    {
        Matrix4x4 previousMatrix = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(offset, new Vector3(size.x, size.y, 0f));
        Gizmos.matrix = previousMatrix;
    }
}
