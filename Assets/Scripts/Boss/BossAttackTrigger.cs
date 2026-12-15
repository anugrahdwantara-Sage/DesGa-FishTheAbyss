using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class BossAttackTrigger : MonoBehaviour
{
    [SerializeField] Boss boss;
    [SerializeField, Min(0f)] float hitStopSeconds = 0f;

    Collider2D hitbox;
    public float HitStopSeconds => hitStopSeconds;

    public Collider2D Hitbox
    {
        get
        {
            if (hitbox == null)
                hitbox = GetComponent<Collider2D>();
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
