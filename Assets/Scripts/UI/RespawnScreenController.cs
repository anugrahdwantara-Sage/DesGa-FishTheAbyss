using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Respawn screen controller (Canvas sort order 100).
/// Triggers once on player death, fades elements in sequence (unscaled time), pauses Time.timeScale,
/// and handles Respawn (reload checkpoint scene) or Back to Menu (discard run).
/// </summary>
public class RespawnScreenController : MonoBehaviour
{
    static RespawnScreenController instance;

    [Header("Visual Groups")]
    [SerializeField] CanvasGroup rootGroup;
    [SerializeField] CanvasGroup dimOverlayGroup;
    [SerializeField] CanvasGroup emptyVesselsGroup;
    [SerializeField] CanvasGroup titleGroup;
    [SerializeField] CanvasGroup titleOrnamentGroup;
    [SerializeField] CanvasGroup buttonsGroup;
    [SerializeField] MenuButtonGroup menuButtonGroup;

    [Header("Timings (Unscaled)")]
    [SerializeField] float showDelay = 1.0f;
    [SerializeField] float dimFadeDuration = 0.8f;
    [SerializeField] float vesselsDelay = 0.3f;
    [SerializeField] float vesselsFadeDuration = 0.5f;
    [SerializeField] float titleFadeDuration = 0.6f;
    [SerializeField] float buttonsDelay = 0.4f;
    [SerializeField] float buttonsFadeDuration = 0.35f;
    [SerializeField] float transitionFadeDuration = 0.4f;

    CharacterHealth boundPlayerHealth;
    bool deathSequenceActive;
    bool actionInProgress;
    bool holdsInputLock;
    bool holdsPause;
    bool sceneReloadCompleted;

    public static RespawnScreenController Instance => instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        Canvas canvas = GetComponent<Canvas>();
        if (canvas != null)
            UILayoutUtility.ConfigureCanvas(canvas, 100);

        HideImmediate();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start()
    {
        UILayoutUtility.EnsureEventSystem();
        BindToPlayer();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        UnbindPlayer();
        ReleaseLocks();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == GameSession.MainMenuSceneName || scene.name == GameSession.EndingSceneName)
        {
            Destroy(gameObject);
            return;
        }

        UILayoutUtility.EnsureEventSystem();
        BindToPlayer();
    }

    public void BindToPlayer()
    {
        UnbindPlayer();

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null)
            return;

        CharacterHealth health = playerObj.GetComponent<CharacterHealth>();
        if (health == null)
            return;

        boundPlayerHealth = health;
        boundPlayerHealth.OnPlayerDied += HandlePlayerDied;
    }

    void UnbindPlayer()
    {
        if (boundPlayerHealth != null)
        {
            boundPlayerHealth.OnPlayerDied -= HandlePlayerDied;
            boundPlayerHealth = null;
        }
    }

    void HandlePlayerDied()
    {
        if (deathSequenceActive)
            return;

        deathSequenceActive = true;
        actionInProgress = false;

        if (!holdsInputLock)
        {
            InputLock.Acquire();
            holdsInputLock = true;
        }

        if (BackpackUIController.Instance != null)
            BackpackUIController.Instance.ForceCloseImmediate();

        StartCoroutine(ShowSequenceRoutine());
    }

    IEnumerator ShowSequenceRoutine()
    {
        if (showDelay > 0f)
            yield return new WaitForSecondsRealtime(showDelay);

        UIState.IsRespawnOpen = true;
        HealthHUDController.Instance?.UpdateModalVisibility();

        if (rootGroup != null)
        {
            rootGroup.alpha = 1f;
            rootGroup.blocksRaycasts = true;
            rootGroup.interactable = true;
        }

        if (menuButtonGroup != null)
        {
            menuButtonGroup.SetInteractable(false);
            menuButtonGroup.SelectIndex(0);
        }

        yield return FadeGroup(dimOverlayGroup, dimFadeDuration);
        yield return new WaitForSecondsRealtime(vesselsDelay);
        yield return FadeGroup(emptyVesselsGroup, vesselsFadeDuration);

        StartCoroutine(FadeGroup(titleGroup, titleFadeDuration));
        yield return FadeGroup(titleOrnamentGroup, titleFadeDuration);

        yield return new WaitForSecondsRealtime(buttonsDelay);
        yield return FadeGroup(buttonsGroup, buttonsFadeDuration);

        if (!holdsPause)
        {
            UIState.PushPause();
            holdsPause = true;
        }

        if (menuButtonGroup != null)
        {
            menuButtonGroup.SelectIndex(0);
            menuButtonGroup.SetInteractable(true);
        }
    }

    public void OnRespawnPressed()
    {
        if (!deathSequenceActive || actionInProgress)
            return;

        actionInProgress = true;
        if (menuButtonGroup != null)
            menuButtonGroup.SetInteractable(false);

        StartCoroutine(RespawnRoutine());
    }

    public void OnBackToMenuPressed()
    {
        if (!deathSequenceActive || actionInProgress)
            return;

        actionInProgress = true;
        if (menuButtonGroup != null)
            menuButtonGroup.SetInteractable(false);

        StartCoroutine(BackToMenuRoutine());
    }

    IEnumerator RespawnRoutine()
    {
        yield return ScreenFader.Instance.FadeOut(transitionFadeDuration);

        HideImmediate();
        UIState.IsRespawnOpen = false;
        if (holdsPause)
        {
            UIState.PopPause();
            holdsPause = false;
        }

        GameSession session = GameSession.Instance;
        string targetScene = session != null && session.hasCheckpoint && !string.IsNullOrEmpty(session.checkpointScene)
            ? session.checkpointScene
            : SceneManager.GetActiveScene().name;

        CharMovement persistentPlayer = FindPersistentPlayer();
        sceneReloadCompleted = false;
        SceneManager.sceneLoaded += OnRespawnSceneLoaded;
        AsyncOperation op = SceneManager.LoadSceneAsync(targetScene, LoadSceneMode.Single);
        if (op != null)
        {
            while (!op.isDone || !sceneReloadCompleted)
                yield return null;
        }
        else
        {
            SceneManager.sceneLoaded -= OnRespawnSceneLoaded;
        }

        // Wait one frame for Awake/Start on newly loaded objects
        yield return null;

        GameObject playerObj = ResolvePlayerAfterReload(persistentPlayer);
        if (playerObj != null)
        {
            if (session != null && session.hasCheckpoint)
            {
                playerObj.transform.position = session.checkpointPosition;
            }
            else
            {
                GameObject spawn = GameObject.Find("PlayerSpawn");
                if (spawn != null)
                    playerObj.transform.position = spawn.transform.position;
            }

            CharacterHealth health = playerObj.GetComponent<CharacterHealth>();
            if (health != null)
            {
                if (session != null && session.hasMaxHealthOverride)
                    health.SetMaxHealth(session.maxHealth, healToNewMax: false);
                health.ResetStatusForRespawn();
            }

            CharMovement movement = playerObj.GetComponent<CharMovement>();
            if (movement != null)
            {
                movement.SetFollowCamera(Camera.main);
                movement.ResetAfterRoomTransition();
                movement.SnapCameraToPlayer();
            }
        }

        BindToPlayer();
        HealthHUDController.Instance?.BindToPlayer();
        HealthHUDController.Instance?.UpdateModalVisibility();

        yield return ScreenFader.Instance.FadeIn(transitionFadeDuration);

        deathSequenceActive = false;
        actionInProgress = false;
        if (holdsInputLock)
        {
            InputLock.Release();
            holdsInputLock = false;
        }
    }

    void OnRespawnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= OnRespawnSceneLoaded;
        sceneReloadCompleted = true;
    }

    IEnumerator BackToMenuRoutine()
    {
        yield return ScreenFader.Instance.FadeOut(transitionFadeDuration);

        HideImmediate();
        UIState.ForceClearAll();
        InputLock.ForceClear();
        holdsPause = false;
        holdsInputLock = false;
        deathSequenceActive = false;
        actionInProgress = false;

        GameSession.NewRun();

        foreach (CharMovement player in FindObjectsByType<CharMovement>())
            Destroy(player.gameObject);
        foreach (HealthHUDController hud in FindObjectsByType<HealthHUDController>())
            Destroy(hud.gameObject);
        foreach (BackpackUIController backpack in FindObjectsByType<BackpackUIController>())
            Destroy(backpack.gameObject);

        AsyncOperation op = SceneManager.LoadSceneAsync(GameSession.MainMenuSceneName, LoadSceneMode.Single);
        if (op != null)
        {
            while (!op.isDone)
                yield return null;
        }

        Destroy(gameObject);
    }

    static CharMovement FindPersistentPlayer()
    {
        foreach (CharMovement candidate in FindObjectsByType<CharMovement>())
        {
            if (candidate.gameObject.scene.name == "DontDestroyOnLoad")
                return candidate;
        }
        return null;
    }

    static GameObject ResolvePlayerAfterReload(CharMovement persistentPlayer)
    {
        CharMovement scenePlayer = null;
        foreach (CharMovement candidate in FindObjectsByType<CharMovement>())
        {
            if (candidate != null && candidate != persistentPlayer)
            {
                scenePlayer = candidate;
                break;
            }
        }

        if (scenePlayer != null)
        {
            if (persistentPlayer != null)
                Destroy(persistentPlayer.gameObject);
            return scenePlayer.gameObject;
        }

        if (persistentPlayer != null)
            return persistentPlayer.gameObject;

        return GameObject.FindWithTag("Player");
    }

    void HideImmediate()
    {
        if (rootGroup != null)
        {
            rootGroup.alpha = 0f;
            rootGroup.blocksRaycasts = false;
            rootGroup.interactable = false;
        }
        if (dimOverlayGroup != null) dimOverlayGroup.alpha = 0f;
        if (emptyVesselsGroup != null) emptyVesselsGroup.alpha = 0f;
        if (titleGroup != null) titleGroup.alpha = 0f;
        if (titleOrnamentGroup != null) titleOrnamentGroup.alpha = 0f;
        if (buttonsGroup != null) buttonsGroup.alpha = 0f;
        if (menuButtonGroup != null) menuButtonGroup.SetInteractable(false);
    }

    void ReleaseLocks()
    {
        if (holdsPause)
        {
            UIState.PopPause();
            holdsPause = false;
        }
        if (holdsInputLock)
        {
            InputLock.Release();
            holdsInputLock = false;
        }
    }

    static IEnumerator FadeGroup(CanvasGroup group, float duration)
    {
        if (group == null)
            yield break;

        if (duration <= 0f)
        {
            group.alpha = 1f;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }

        group.alpha = 1f;
    }
}
