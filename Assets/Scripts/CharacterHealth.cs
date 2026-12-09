using System.Collections;
using UnityEngine;

public class CharacterHealth : MonoBehaviour, IDamageable
{
    [SerializeField] int maxHealth = 5;
    [SerializeField] float hurtDuration = 0.583f;
    [SerializeField] float knockbackSpeed = 2.5f;
    [SerializeField] float knockbackLift = 0.25f;
    [SerializeField] bool useHurtAnimation = true;
    [Tooltip("Blink during post-hit recovery. This setting does not grant damage immunity.")]
    [SerializeField] bool blinkDuringInvulnerability;
    [SerializeField, Min(0.01f)] float blinkInterval = 0.1f;

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsHurt => useHurtAnimation && isHurt;

    Rigidbody2D body;
    Animator animator;
    Enemy1AI enemyAI;
    HitFlash hitFlash;
    KnockbackReceiver enemyKnockback;
    Coroutine hurtCoroutine;
    Coroutine blinkCoroutine;
    SpriteRenderer[] blinkSprites;
    float[] blinkAlphas;
    bool isHurt;
    bool blinkHidden;

    void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        CurrentHealth = maxHealth;
        body = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        enemyAI = GetComponent<Enemy1AI>();
        hitFlash = GetComponent<HitFlash>();
        if (enemyAI != null)
            enemyKnockback = GetComponent<KnockbackReceiver>();
        else if (hitFlash != null)
        {
            blinkSprites = GetComponentsInChildren<SpriteRenderer>(true);
            blinkAlphas = new float[blinkSprites.Length];
        }
    }

    public void TakeDamage(int damage)
    {
        TakeDamage(damage, null);
    }

    public void TakeDamage(int damage, Transform attacker)
    {
        TakeDamage(damage, attacker, default);
    }

    public void TakeDamage(int damage, Transform attacker, KnockbackAttack knockback)
    {
        if (damage <= 0)
        {
            Debug.LogError("Damage must be greater than zero.", this);
            return;
        }

        if (CurrentHealth <= 0 || (enemyAI != null && !enemyAI.TryAcceptHit()))
            return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        StopBlink();
        hitFlash?.Flash();

        if (CurrentHealth == 0)
        {
            enemyKnockback?.Cancel();
            Destroy(gameObject);
            return;
        }

        if (enemyAI != null)
        {
            enemyKnockback.Apply(knockback, attacker);
            return;
        }

        ApplyKnockback(attacker);
        if (useHurtAnimation)
        {
            PlayHurtAnimation();

            if (hurtCoroutine != null)
                StopCoroutine(hurtCoroutine);
            hurtCoroutine = StartCoroutine(RecoverFromHurt());
        }

        if (blinkDuringInvulnerability && blinkSprites != null)
            blinkCoroutine = StartCoroutine(BlinkAfterHit());
    }

    void ApplyKnockback(Transform attacker)
    {
        if (body == null || attacker == null)
            return;

        float differenceX = transform.position.x - attacker.position.x;
        float pushDirection;
        if (Mathf.Abs(differenceX) < 0.01f)
        {
            SpriteRenderer attackerSprite = attacker.GetComponent<SpriteRenderer>();
            pushDirection = attackerSprite != null && attackerSprite.flipX ? 1f : -1f;
        }
        else
        {
            pushDirection = Mathf.Sign(differenceX);
        }

        body.linearVelocity = new Vector2(
            pushDirection * knockbackSpeed,
            Mathf.Max(0f, body.linearVelocity.y) + knockbackLift);
    }

    void PlayHurtAnimation()
    {
        if (animator == null || !animator.HasState(0, Animator.StringToHash("Base Layer.hurt")))
        {
            Debug.LogError("Character Animator needs a 'hurt' state.", this);
            return;
        }

        animator.Play("hurt", 0, 0f);
    }

    IEnumerator RecoverFromHurt()
    {
        isHurt = true;
        yield return new WaitForSeconds(Mathf.Max(0.01f, hurtDuration));
        isHurt = false;
        hurtCoroutine = null;
    }

    IEnumerator BlinkAfterHit()
    {
        float endsAt = Time.time + Mathf.Max(0.01f, hurtDuration);
        float nextBlinkAt = Time.time + Mathf.Max(0.01f, blinkInterval);
        while (blinkDuringInvulnerability && Time.time < endsAt)
        {
            if (Time.time >= nextBlinkAt)
            {
                SetBlinkHidden(!blinkHidden);
                nextBlinkAt = Time.time + Mathf.Max(0.01f, blinkInterval);
            }

            yield return null;
        }

        SetBlinkHidden(false);
        blinkCoroutine = null;
    }

    void StopBlink()
    {
        if (blinkCoroutine != null)
        {
            StopCoroutine(blinkCoroutine);
            blinkCoroutine = null;
        }

        SetBlinkHidden(false);
    }

    void SetBlinkHidden(bool hidden)
    {
        if (hidden == blinkHidden)
            return;

        blinkHidden = hidden;
        for (int i = 0; i < blinkSprites.Length; i++)
        {
            SpriteRenderer sprite = blinkSprites[i];
            if (sprite == null)
                continue;

            Color color = sprite.color;
            if (hidden)
                blinkAlphas[i] = color.a;
            color.a = hidden ? 0f : blinkAlphas[i];
            sprite.color = color;
        }
    }

    void OnDisable()
    {
        StopBlink();
    }
}
