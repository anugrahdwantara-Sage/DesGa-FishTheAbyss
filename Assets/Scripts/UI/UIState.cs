using UnityEngine;

/// <summary>
/// Tracks open modal UI screens and coordinates Time.timeScale pausing across systems.
/// </summary>
public static class UIState
{
    static int pauseModalCount;
    static float timeScaleBeforePause = 1f;
    static bool isBackpackOpen;
    static bool isRespawnOpen;
    static bool isCutsceneOrDialogActive;

    public static bool IsBackpackOpen
    {
        get => isBackpackOpen;
        set => isBackpackOpen = value;
    }

    public static bool IsRespawnOpen
    {
        get => isRespawnOpen;
        set => isRespawnOpen = value;
    }

    public static bool IsCutsceneOrDialogActive
    {
        get => isCutsceneOrDialogActive;
        set => isCutsceneOrDialogActive = value;
    }

    public static bool IsAnyModalOpen => isBackpackOpen || isRespawnOpen;
    public static bool IsPaused => pauseModalCount > 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnLoad()
    {
        pauseModalCount = 0;
        timeScaleBeforePause = 1f;
        isBackpackOpen = false;
        isRespawnOpen = false;
        isCutsceneOrDialogActive = false;
    }

    public static void PushPause()
    {
        if (pauseModalCount == 0)
        {
            timeScaleBeforePause = Time.timeScale;
            Time.timeScale = 0f;
        }
        pauseModalCount++;
    }

    public static void PopPause()
    {
        if (pauseModalCount <= 0)
            return;

        pauseModalCount--;
        if (pauseModalCount == 0)
            Time.timeScale = timeScaleBeforePause;
    }

    public static void ForceClearAll()
    {
        if (pauseModalCount > 0)
            Time.timeScale = timeScaleBeforePause;

        pauseModalCount = 0;
        timeScaleBeforePause = 1f;
        isBackpackOpen = false;
        isRespawnOpen = false;
        isCutsceneOrDialogActive = false;
    }
}
