using System;
using UnityEngine;

[DisallowMultipleComponent]
public class BruteFishingSpawn : MonoBehaviour
{
    [SerializeField] EnemyBrute brutePrefab;
    [SerializeField] Vector2 landingOffset = new Vector2(1.5f, 0f);

    public EnemyBrute Prefab => brutePrefab;
    public Vector3 LandingPosition => transform.position + (Vector3)landingOffset;
    public event Action BruteDefeated;

    public void TrackDefeat(EnemyBrute brute)
    {
        brute.OnDeath += () => BruteDefeated?.Invoke();
    }
}
