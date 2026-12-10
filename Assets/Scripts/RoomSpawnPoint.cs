using UnityEngine;

public class RoomSpawnPoint : MonoBehaviour
{
    [SerializeField] string spawnId = "PlayerSpawn";

    public string SpawnId => spawnId;
}
