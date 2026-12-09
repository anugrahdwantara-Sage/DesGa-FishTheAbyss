using UnityEngine;

public class BruteVictoryGate : MonoBehaviour
{
    [SerializeField] BruteFishingSpawn fishingSpawn;
    [SerializeField] GameObject openPortal;
    [SerializeField] GameObject lockedVisual;

    static bool bruteDefeated;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession()
    {
        bruteDefeated = false;
    }

    void OnEnable()
    {
        fishingSpawn.BruteDefeated += Open;
    }

    void Start()
    {
        SetOpen(bruteDefeated);
    }

    void OnDisable()
    {
        fishingSpawn.BruteDefeated -= Open;
    }

    void Open()
    {
        bruteDefeated = true;
        SetOpen(true);
    }

    void SetOpen(bool open)
    {
        openPortal.SetActive(open);
        if (lockedVisual != null)
            lockedVisual.SetActive(!open);
    }
}
