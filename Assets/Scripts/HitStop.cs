using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class HitStop : MonoBehaviour
{
    const float RequestCooldown = 0.15f;

    static HitStop instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        EnsureInstance();
    }

    public static bool IsRunning => instance != null && instance.isRunning;
    public static float TimeScaleBeforeStop =>
        instance != null && instance.isRunning ? instance.timeScaleBeforeStop : Time.timeScale;

    float timeScaleBeforeStop = 1f;
    float stopStartedAt;
    float stopEndsAt;
    float requestedDuration;
    float ignoreRequestsUntil;
    bool isRunning;
    CharacterHealth playerHealth;

    public static void Request(float seconds)
    {
        if (seconds <= 0f)
            return;

        EnsureInstance().RequestStop(seconds);
    }

    static HitStop EnsureInstance()
    {
        if (instance != null)
            return instance;

        HitStop existing = FindAnyObjectByType<HitStop>();
        if (existing != null)
        {
            instance = existing;
            DontDestroyOnLoad(existing.gameObject);
            return existing;
        }

        GameObject host = new GameObject(nameof(HitStop));
        instance = host.AddComponent<HitStop>();
        DontDestroyOnLoad(host);
        return instance;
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
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
        BindPlayer();
    }

    void OnDisable()
    {
        EndStop();
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        UnbindPlayer();
        if (instance == this)
            instance = null;
    }

    void RequestStop(float seconds)
    {
        if (UIState.IsPaused || UIState.IsAnyModalOpen || UIState.IsPauseMenuOpen || InputLock.IsLocked)
            return;

        float now = Time.realtimeSinceStartup;
        if (now < ignoreRequestsUntil)
            return;

        if (isRunning)
        {
            if (seconds > requestedDuration)
            {
                requestedDuration = seconds;
                stopEndsAt = stopStartedAt + seconds;
            }
            return;
        }

        if (Time.timeScale <= 0f)
            return;

        timeScaleBeforeStop = Time.timeScale;
        stopStartedAt = now;
        stopEndsAt = now + seconds;
        requestedDuration = seconds;
        isRunning = true;
        Time.timeScale = 0f;
        StartCoroutine(RunStop());
    }

    IEnumerator RunStop()
    {
        while (isRunning)
        {
            float remaining = stopEndsAt - Time.realtimeSinceStartup;
            if (remaining <= 0f)
                break;

            yield return new WaitForSecondsRealtime(remaining);
        }

        EndStop();
    }

    void EndStop()
    {
        if (!isRunning)
            return;

        isRunning = false;
        Time.timeScale = UIState.IsPaused ? 0f : timeScaleBeforeStop;
        ignoreRequestsUntil = Time.realtimeSinceStartup + RequestCooldown;
        requestedDuration = 0f;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EndStop();
        BindPlayer();
    }

    void OnSceneUnloaded(Scene scene)
    {
        EndStop();
        UnbindPlayer();
    }

    void BindPlayer()
    {
        GameObject player = GameObject.FindWithTag("Player");
        CharacterHealth next = player != null ? player.GetComponent<CharacterHealth>() : null;
        if (next == playerHealth)
            return;

        UnbindPlayer();
        playerHealth = next;
        if (playerHealth != null)
            playerHealth.OnPlayerDied += OnPlayerDied;
    }

    void UnbindPlayer()
    {
        if (playerHealth != null)
            playerHealth.OnPlayerDied -= OnPlayerDied;
        playerHealth = null;
    }

    void OnPlayerDied()
    {
        EndStop();
    }
}
