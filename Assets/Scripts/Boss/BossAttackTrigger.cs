using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class BossAttackTrigger : MonoBehaviour
{
    [SerializeField] Boss boss;

    BoxCollider2D hitbox;

    public BoxCollider2D Hitbox
    {
        get
        {
            if (hitbox == null)
                hitbox = GetComponent<BoxCollider2D>();
            return hitbox;
        }
    }

    void OnTriggerEnter2D(Collider2D other) => TryHit(other);
    void OnTriggerStay2D(Collider2D other) => TryHit(other);

    void TryHit(Collider2D other)
    {
        if (!Hitbox.enabled || other.isTrigger)
            return;

        CharacterHealth player = other.GetComponentInParent<CharacterHealth>();
        if (player != null && player.CompareTag("Player"))
            boss.TryHitPlayer(player, transform);
    }
}
