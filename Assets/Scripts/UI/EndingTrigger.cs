using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EndingTrigger : MonoBehaviour
{
    public const string EndingPlayedFlag = "EndingPlayed";

    [SerializeField, Min(0f)] float delayAfterImpact = 3f;
    [SerializeField, Min(0f)] float fadeToBlackDuration = 1.5f;

    bool delayOriginSet;
    bool bossDefeated;
    bool transitionStarted;
    float lethalImpactTime;

    public void OnLethalBossWaterImpact()
    {
        if (delayOriginSet || transitionStarted)
            return;

        delayOriginSet = true;
        lethalImpactTime = Time.unscaledTime;
        TryStartEnding();
    }

    public void OnBossDefeated()
    {
        bossDefeated = true;
        if (!delayOriginSet)
        {
            // Some death positions never enter the pond bounds, so do not strand the run if WaterImpact is absent.
            delayOriginSet = true;
            lethalImpactTime = Time.unscaledTime;
        }
        TryStartEnding();
    }

    void TryStartEnding()
    {
        if (transitionStarted || !delayOriginSet || !bossDefeated)
            return;

        GameSession session = GameSession.Instance;
        if (session == null || session.flags.Contains(EndingPlayedFlag))
            return;

        transitionStarted = true;
        StartCoroutine(BeginEnding());
    }

    IEnumerator BeginEnding()
    {
        float remainingDelay = lethalImpactTime + delayAfterImpact - Time.unscaledTime;
        if (remainingDelay > 0f)
            yield return new WaitForSecondsRealtime(remainingDelay);

        GameSession session = GameSession.Instance;
        if (session == null || !session.flags.Contains(BossArena.BossDefeatedFlag) ||
            session.flags.Contains(EndingPlayedFlag))
            yield break;

        if (!Application.CanStreamedLevelBeLoaded(GameSession.EndingSceneName))
        {
            Debug.LogError($"Scene '{GameSession.EndingSceneName}' is not included in the Build Settings.", this);
            transitionStarted = false;
            yield break;
        }

        session.flags.Add(EndingPlayedFlag);
        CloseModalsAndHideHud();
        InputLock.Acquire();

        ScreenFader fader = ScreenFader.Instance;
        yield return fader.FadeOut(fadeToBlackDuration);
        DestroyRunPresentation();

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(GameSession.EndingSceneName, LoadSceneMode.Single);
        if (loadOperation == null)
        {
            Debug.LogError($"Could not start loading scene '{GameSession.EndingSceneName}'.", this);
            session.flags.Remove(EndingPlayedFlag);
            InputLock.Release();
            yield return fader.FadeIn(fadeToBlackDuration);
            transitionStarted = false;
            yield break;
        }

        while (!loadOperation.isDone)
            yield return null;
    }

    static void CloseModalsAndHideHud()
    {
        BackpackUIController.Instance?.ForceCloseImmediate();
        PauseMenuController.Instance?.CloseForEnding();
        MetroidvaniaMapHUD.HideForEnding();
        HealthHUDController.Instance?.HideForEnding();
        UIState.ForceClearAll();
    }

    static void DestroyRunPresentation()
    {
        foreach (CharMovement player in FindObjectsByType<CharMovement>())
            Destroy(player.gameObject);
        foreach (HealthHUDController hud in FindObjectsByType<HealthHUDController>())
            Destroy(hud.gameObject);
        foreach (BackpackUIController backpack in FindObjectsByType<BackpackUIController>())
            Destroy(backpack.gameObject);
        foreach (RespawnScreenController respawn in FindObjectsByType<RespawnScreenController>())
            Destroy(respawn.gameObject);
    }
}
