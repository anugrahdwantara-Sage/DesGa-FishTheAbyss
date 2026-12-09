using UnityEngine;

/// <summary>
/// Counter-based gameplay input lock so multiple UI systems (Backpack, RespawnScreen, Fader)
/// can lock and release gameplay input independently without disabling scripts.
/// </summary>
public static class InputLock
{
    static int lockCount;

    public static bool IsLocked => lockCount > 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnLoad()
    {
        lockCount = 0;
    }

    public static void Acquire()
    {
        lockCount++;
    }

    public static void Release()
    {
        if (lockCount > 0)
            lockCount--;
    }

    public static void ForceClear()
    {
        lockCount = 0;
    }
}
