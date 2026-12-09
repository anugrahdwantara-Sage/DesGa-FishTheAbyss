using System;
using UnityEngine;

public enum KnockbackDirection
{
    AwayFromAttacker,
    FixedWorldDirection
}

[Serializable]
public struct KnockbackAttack
{
    public KnockbackDirection direction;
    public Vector2 fixedWorldDirection;
    [Min(0f)] public float force;
    [Min(0f)] public float upwardForce;
    [Min(0f)] public float duration;
}
