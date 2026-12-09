using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Persistent full-screen black fader (Canvas sort order 1000, DontDestroyOnLoad).
/// All fades use unscaled time.
/// </summary>
public class ScreenFader : MonoBehaviour
{
    static ScreenFader instance;

    [SerializeField] CanvasGroup canvasGroup;
    [SerializeField] Image blackImage;

    public static ScreenFader Instance => EnsureInstance();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    public static ScreenFader EnsureInstance()
    {
        if (instance != null)
            return instance;

        ScreenFader existing = FindAnyObjectByType<ScreenFader>();
        if (existing != null)
        {
            instance = existing;
            DontDestroyOnLoad(instance.gameObject);
            instance.InitializeComponents();
            return instance;
        }

        GameSessionConfig cfg = GameSession.Config;
        if (cfg != null && cfg.screenFaderPrefab != null)
        {
            GameObject instantiated = Instantiate(cfg.screenFaderPrefab);
            instantiated.name = "ScreenFader";
            instance = instantiated.GetComponent<ScreenFader>();
            DontDestroyOnLoad(instantiated);
            instance.InitializeComponents();
            return instance;
        }

        GameObject go = new GameObject("ScreenFader");
        instance = go.AddComponent<ScreenFader>();
        DontDestroyOnLoad(go);
        instance.BuildRuntimeHierarchy();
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
        InitializeComponents();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void InitializeComponents()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
            BuildRuntimeHierarchy();
        else
            canvas.sortingOrder = 1000;

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
        if (blackImage == null)
            blackImage = GetComponentInChildren<Image>(true);

        UpdateRaycastBlock(canvasGroup != null ? canvasGroup.alpha : 0f);
    }

    void BuildRuntimeHierarchy()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
            canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        if (GetComponent<CanvasScaler>() == null)
        {
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        if (GetComponent<GraphicRaycaster>() == null)
            gameObject.AddComponent<GraphicRaycaster>();

        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        if (blackImage == null)
        {
            GameObject imageObj = new GameObject("BlackOverlay");
            imageObj.transform.SetParent(transform, false);
            RectTransform rt = imageObj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            blackImage = imageObj.AddComponent<Image>();
            blackImage.color = Color.black;
        }

        canvasGroup.alpha = 0f;
        UpdateRaycastBlock(0f);
    }

    public void SetAlpha(float alpha)
    {
        InitializeComponents();
        float clamped = Mathf.Clamp01(alpha);
        canvasGroup.alpha = clamped;
        UpdateRaycastBlock(clamped);
    }

    public IEnumerator FadeOut(float seconds)
    {
        yield return FadeRoutine(0f, 1f, seconds);
    }

    public IEnumerator FadeIn(float seconds)
    {
        yield return FadeRoutine(1f, 0f, seconds);
    }

    public IEnumerator FadeTo(float targetAlpha, float seconds)
    {
        InitializeComponents();
        yield return FadeRoutine(canvasGroup.alpha, Mathf.Clamp01(targetAlpha), seconds);
    }

    IEnumerator FadeRoutine(float fromAlpha, float toAlpha, float seconds)
    {
        InitializeComponents();
        if (seconds <= 0f)
        {
            SetAlpha(toAlpha);
            yield break;
        }

        SetAlpha(fromAlpha);
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / seconds);
            SetAlpha(Mathf.Lerp(fromAlpha, toAlpha, t));
            yield return null;
        }

        SetAlpha(toAlpha);
    }

    public void TransitionToScene(
        string sceneName,
        float fadeOutSeconds,
        float fadeInSeconds,
        Action beforeLoad = null,
        Action afterLoad = null)
    {
        StartCoroutine(TransitionRoutine(sceneName, fadeOutSeconds, fadeInSeconds, beforeLoad, afterLoad));
    }

    IEnumerator TransitionRoutine(
        string sceneName,
        float fadeOutSeconds,
        float fadeInSeconds,
        Action beforeLoad,
        Action afterLoad)
    {
        InputLock.Acquire();
        try
        {
            yield return FadeOut(fadeOutSeconds);
            beforeLoad?.Invoke();

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (op != null)
            {
                while (!op.isDone)
                    yield return null;
            }

            yield return null;
            afterLoad?.Invoke();
            yield return FadeIn(fadeInSeconds);
        }
        finally
        {
            InputLock.Release();
        }
    }

    void UpdateRaycastBlock(float alpha)
    {
        bool blocks = alpha > 0.001f;
        if (canvasGroup != null)
            canvasGroup.blocksRaycasts = blocks;
        if (blackImage != null)
            blackImage.raycastTarget = blocks;
    }
}
