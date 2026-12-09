using System;
using System.Collections.Generic;
using UnityEngine;

[Flags]
public enum KnockbackState
{
    None = 0,
    Idle = 1 << 0,
    Moving = 1 << 1,
    Attack = 1 << 2,
    GuardRaise = 1 << 3,
    GuardHold = 1 << 4,
    GuardBlock = 1 << 5,
    GuardLower = 1 << 6,
    Counter = 1 << 7,
    Recovery = 1 << 8
}

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
[DefaultExecutionOrder(100)]
public class KnockbackReceiver : MonoBehaviour
{
    [SerializeField, Min(0f)] float knockbackMultiplier = 1f;
    [SerializeField, Min(0f)] float resistance;
    [SerializeField, Min(0f)] float maxSpeed = 6f;
    [SerializeField] KnockbackState canBeKnockedBackDuringStates =
        KnockbackState.Idle | KnockbackState.Moving | KnockbackState.Attack;
    [SerializeField] bool verticalKnockback;
    [SerializeField, Min(0f)] float knockbackDurationOverride;

    const float WallSkin = 0.01f;

    readonly List<RaycastHit2D> wallHits = new List<RaycastHit2D>();
    Rigidbody2D body;
    Collider2D bodyCollider;
    Func<float, float, float, bool> canAdvance;
    Func<KnockbackState> getState;
    float desiredSpeed;
    float pushSpeed;
    float pendingVerticalSpeed;
    float startHeight;
    float remaining;
    bool pushActive;

    public bool IsPushing => pushActive;

    public void Bind(Collider2D solidCollider, Func<float, float, float, bool> movementCheck,
        Func<KnockbackState> state)
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = solidCollider;
        canAdvance = movementCheck;
        getState = state;
    }

    public void SetMoveSpeed(float speed)
    {
        desiredSpeed = speed;
        if (!pushActive)
            SetHorizontalSpeed(speed);
    }

    public void Apply(KnockbackAttack attack, Transform attacker)
    {
        if (!isActiveAndEnabled || !AllowsKnockback() || !body.simulated || knockbackMultiplier <= 0f)
            return;

        float duration = knockbackDurationOverride > 0f ? knockbackDurationOverride : attack.duration;
        if (duration <= 0f)
            return;

        Vector2 direction;
        if (attack.direction == KnockbackDirection.FixedWorldDirection)
        {
            direction = attack.fixedWorldDirection;
        }
        else
        {
            float offset = attacker != null ? body.position.x - attacker.position.x : 0f;
            direction = offset != 0f ? Vector2.right * Mathf.Sign(offset) : Vector2.zero;
        }

        if (!verticalKnockback)
            direction.y = 0f;

        Vector2 velocity = direction.normalized * attack.force;
        if (verticalKnockback)
            velocity.y += attack.upwardForce;

        float speed = Mathf.Clamp(velocity.magnitude * knockbackMultiplier - resistance, 0f, maxSpeed);
        if (speed <= 0f)
            return;

        velocity = velocity.normalized * speed;
        pushSpeed = velocity.x;
        pendingVerticalSpeed = velocity.y;
        startHeight = body.position.y;
        remaining = duration;
        pushActive = true;
    }

    public void Cancel()
    {
        if (pushActive)
            SetHorizontalSpeed(0f);

        desiredSpeed = 0f;
        pushActive = false;
        pendingVerticalSpeed = 0f;
    }

    void FixedUpdate()
    {
        if (!pushActive)
            return;

        if (remaining <= 0f || !body.simulated || !AllowsKnockback() || knockbackMultiplier <= 0f)
        {
            EndPush();
            return;
        }

        float step = Time.fixedDeltaTime;
        float horizontal = pushSpeed * Mathf.Min(remaining / step, 1f);
        float distance = Mathf.Abs(horizontal) * step;
        if (distance > 0f)
        {
            float direction = Mathf.Sign(horizontal);
            float lift = verticalKnockback ? Mathf.Max(0f, body.position.y - startHeight) : 0f;
            if (!canAdvance(direction, 0f, lift) || !canAdvance(direction, distance, lift))
                horizontal = 0f;
            else
                horizontal = direction * WallClearance(direction, distance) / step;
        }

        Vector2 velocity = body.linearVelocity;
        velocity.x = horizontal;
        velocity.y += pendingVerticalSpeed;
        body.linearVelocity = velocity;
        pendingVerticalSpeed = 0f;

        // Keep this step's velocity until the physics simulation has used it.
        remaining -= step;
    }

    void OnDisable()
    {
        Cancel();
    }

    bool AllowsKnockback()
    {
        return getState != null && (canBeKnockedBackDuringStates & getState()) != 0;
    }

    void EndPush()
    {
        pushActive = false;
        pendingVerticalSpeed = 0f;
        if (body.simulated)
            SetHorizontalSpeed(desiredSpeed);
    }

    float WallClearance(float direction, float distance)
    {
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(Physics2D.GetLayerCollisionMask(bodyCollider.gameObject.layer));
        bodyCollider.Cast(Vector2.right * direction, filter, wallHits, distance + WallSkin);
        foreach (RaycastHit2D hit in wallHits)
        {
            if (hit.normal.x * direction < -0.1f)
                distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - WallSkin));
        }
        return distance;
    }

    void SetHorizontalSpeed(float speed)
    {
        body.linearVelocity = new Vector2(speed, body.linearVelocity.y);
    }
}
