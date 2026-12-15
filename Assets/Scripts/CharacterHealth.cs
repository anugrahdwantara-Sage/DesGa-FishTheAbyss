using System;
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
    public bool IsHurt => !isPlayer && useHurtAnimation && isHurt;
    public bool IsDead => CurrentHealth <= 0;

    public event Action<int, int> OnHealthChanged;
    public event Action<int> OnMaxHealthChanged;
    public event Action OnPlayerDied;

    Rigidbody2D body;
    Animator animator;
    CharMovement charMovement;
    Enemy1AI enemyAI;
    HitFlash hitFlash;
    KnockbackReceiver enemyKnockback;
    Coroutine hurtCoroutine;
    Coroutine blinkCoroutine;
    SpriteRenderer[] blinkSprites;
    float[] blinkAlphas;
    bool isHurt;
    bool blinkHidden;
    bool isPlayer;
    bool deathTriggered;

    void Awake()
    {
        isPlayer = CompareTag("Player") || GetComponent<CharMovement>() != null;
        if (isPlayer && GameSession.Instance != null && GameSession.Instance.hasMaxHealthOverride)
            maxHealth = GameSession.Instance.maxHealth;

        maxHealth = Mathf.Max(1, maxHealth);
        CurrentHealth = maxHealth;
        body = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        charMovement = GetComponent<CharMovement>();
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
        if (isPlayer)
            HitSound.PlayHurt(transform.position);
        StopBlink();
        hitFlash?.Flash();
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth == 0)
        {
            if (isPlayer)
            {
                if (!deathTriggered)
                {
                    deathTriggered = true;
                    charMovement?.InterruptAttack();
                    isHurt = false;
                    if (hurtCoroutine != null)
                    {
                        StopCoroutine(hurtCoroutine);
                        hurtCoroutine = null;
                    }
                    if (body != null)
                        body.linearVelocity = Vector2.zero;
                    OnPlayerDied?.Invoke();
                }
                return;
            }

            if (enemyAI != null)
                GameSession.Instance?.GrantEnemyDefeatedLoot();

            enemyKnockback?.Cancel();
            Destroy(gameObject);
            return;
        }

        if (enemyAI != null)
        {
            enemyKnockback.Apply(knockback, attacker);
            return;
        }

        ApplyKnockback(attacker, isPlayer ? 0.25f : 1f);
        if (!isPlayer && useHurtAnimation)
        {
            PlayHurtAnimation();

            if (hurtCoroutine != null)
                StopCoroutine(hurtCoroutine);
            hurtCoroutine = StartCoroutine(RecoverFromHurt());
        }

        if (blinkDuringInvulnerability && blinkSprites != null)
            blinkCoroutine = StartCoroutine(BlinkAfterHit());
    }

    void ApplyKnockback(Transform attacker, float strength)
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
            pushDirection * knockbackSpeed * strength,
            Mathf.Max(0f, body.linearVelocity.y) + knockbackLift * strength);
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

    public void Heal(int amount)
    {
        if (amount <= 0 || CurrentHealth <= 0)
            return;

        int previous = CurrentHealth;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        if (CurrentHealth != previous)
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void RestoreFullHealth()
    {
        deathTriggered = false;
        int previous = CurrentHealth;
        CurrentHealth = maxHealth;
        if (CurrentHealth != previous)
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void SetMaxHealth(int newMax, bool healToNewMax = false)
    {
        newMax = Mathf.Max(1, newMax);
        int oldMax = maxHealth;
        int oldCurrent = CurrentHealth;
        maxHealth = newMax;
        CurrentHealth = healToNewMax ? maxHealth : Mathf.Min(CurrentHealth, maxHealth);

        if (isPlayer)
            GameSession.Instance?.RecordMaxHealth(maxHealth);

        if (maxHealth != oldMax)
            OnMaxHealthChanged?.Invoke(maxHealth);
        if (maxHealth != oldMax || CurrentHealth != oldCurrent)
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void ResetStatusForRespawn()
    {
        if (isPlayer)
            charMovement?.InterruptAttack();

        deathTriggered = false;
        isHurt = false;
        if (hurtCoroutine != null)
        {
            StopCoroutine(hurtCoroutine);
            hurtCoroutine = null;
        }

        StopBlink();
        if (body != null)
            body.linearVelocity = Vector2.zero;
        if (animator != null && animator.HasState(0, Animator.StringToHash("Base Layer.idle")))
            animator.Play("idle", 0, 0f);

        RestoreFullHealth();
    }

    void OnDisable()
    {
        StopBlink();
    }
}
