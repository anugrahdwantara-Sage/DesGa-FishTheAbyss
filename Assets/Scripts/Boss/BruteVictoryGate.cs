using UnityEngine;

public class BruteVictoryGate : MonoBehaviour
{
    public const string BruteDefeatedFlag = "BruteDefeated";

    [SerializeField] BruteFishingSpawn fishingSpawn;
    [SerializeField] GameObject openPortal;
    [SerializeField] GameObject lockedVisual;

    void OnEnable()
    {
        fishingSpawn.BruteDefeated += Open;
    }

    void Start()
    {
        bool defeated = GameSession.Instance != null &&
            GameSession.Instance.flags.Contains(BruteDefeatedFlag);
        SetOpen(defeated);
    }

    void OnDisable()
    {
        fishingSpawn.BruteDefeated -= Open;
    }

    void Open()
    {
        GameSession.Instance?.flags.Add(BruteDefeatedFlag);
        SetOpen(true);
    }

    void SetOpen(bool open)
    {
        openPortal.SetActive(open);
        if (lockedVisual != null)
            lockedVisual.SetActive(!open);
    }
}
