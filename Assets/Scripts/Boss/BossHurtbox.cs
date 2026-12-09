using UnityEngine;

public class BossHurtbox : MonoBehaviour, IDamageable
{
    [SerializeField] Boss boss;
    [SerializeField, Min(0f)] float damageMultiplier = 1f;

    public void TakeDamage(int damage) => TakeDamage(damage, null);
    public void TakeDamage(int damage, Transform attacker) => TakeDamage(damage, attacker, default);

    public void TakeDamage(int damage, Transform attacker, KnockbackAttack knockback)
    {
        boss.TakeHookHit(Mathf.RoundToInt(damage * damageMultiplier), knockback, attacker);
    }
}
