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
    static bool isPauseMenuOpen;
    static bool isCutsceneOrDialogActive;
    static int lastModalClosedFrame = -1;

    public static bool IsBackpackOpen
    {
        get => isBackpackOpen;
        set
        {
            if (isBackpackOpen && !value)
                lastModalClosedFrame = Time.frameCount;
            isBackpackOpen = value;
        }
    }

    public static bool IsRespawnOpen
    {
        get => isRespawnOpen;
        set
        {
            if (isRespawnOpen && !value)
                lastModalClosedFrame = Time.frameCount;
            isRespawnOpen = value;
        }
    }

    public static bool IsPauseMenuOpen
    {
        get => isPauseMenuOpen;
        set
        {
            if (isPauseMenuOpen && !value)
                lastModalClosedFrame = Time.frameCount;
            isPauseMenuOpen = value;
        }
    }

    public static bool IsCutsceneOrDialogActive
    {
        get => isCutsceneOrDialogActive;
        set => isCutsceneOrDialogActive = value;
    }

    public static int LastModalClosedFrame => lastModalClosedFrame;
    public static bool IsAnyModalOpen => isBackpackOpen || isRespawnOpen || isPauseMenuOpen;
    public static bool IsPaused => pauseModalCount > 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnLoad()
    {
        pauseModalCount = 0;
        timeScaleBeforePause = 1f;
        isBackpackOpen = false;
        isRespawnOpen = false;
        isPauseMenuOpen = false;
        isCutsceneOrDialogActive = false;
        lastModalClosedFrame = -1;
    }

    public static void PushPause()
    {
        if (pauseModalCount == 0)
        {
            timeScaleBeforePause = HitStop.TimeScaleBeforeStop;
            Time.timeScale = 0f;
        }
        pauseModalCount++;
    }

    public static void PopPause()
    {
        if (pauseModalCount <= 0)
            return;

        pauseModalCount--;
        if (pauseModalCount == 0 && !HitStop.IsRunning)
            Time.timeScale = timeScaleBeforePause;
    }

    public static void ForceClearAll()
    {
        if (pauseModalCount > 0)
            Time.timeScale = HitStop.IsRunning ? 0f : timeScaleBeforePause;

        pauseModalCount = 0;
        timeScaleBeforePause = 1f;
        isBackpackOpen = false;
        isRespawnOpen = false;
        isPauseMenuOpen = false;
        isCutsceneOrDialogActive = false;
        lastModalClosedFrame = -1;
    }
}
