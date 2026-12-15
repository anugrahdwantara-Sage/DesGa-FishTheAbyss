using UnityEngine;

public class FishingEnemySpawnProfile : MonoBehaviour
{
    [SerializeField] GameObject enemyTemplate;
    [SerializeField] GameObject enemy2Template;

    public GameObject EnemyTemplate => enemyTemplate;
    public GameObject Enemy2Template => enemy2Template;
}
