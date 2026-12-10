using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class MainMenuController : MonoBehaviour
{
    [Header("Animated Background")]
    [SerializeField] Image backgroundImage;
    [SerializeField] Sprite[] backgroundFrames;
    [SerializeField, Min(0.01f)] float frameDuration = 0.12f;

    [Header("Intro Elements")]
    [SerializeField] CanvasGroup backdropGroup;
    [SerializeField] CanvasGroup titleTopOrnamentGroup;
    [SerializeField] CanvasGroup titleGroup;
    [SerializeField] CanvasGroup titleOrnamentGroup;
    [SerializeField] CanvasGroup titleSparklesGroup;
    [SerializeField] CanvasGroup[] buttonGroups;

    [Header("Buttons")]
    [SerializeField] MenuButtonGroup menuButtonGroup;

    [Header("Timings (Unscaled)")]
    [SerializeField] float faderFadeInDuration = 0.8f;
    [SerializeField] float titleFadeDuration = 1.0f;
    [SerializeField] float ornamentDelay = 0.4f;
    [SerializeField] float ornamentFadeDuration = 0.5f;
    [SerializeField] float buttonStagger = 0.2f;
    [SerializeField] float buttonFadeDuration = 0.35f;
    [SerializeField] float sparklesPulsePeriod = 2.5f;
    [SerializeField] float startFadeOutDuration = 0.5f;
    [SerializeField] float sampleSceneFadeInDuration = 0.5f;

    int currentFrame;
    float frameTimer;
    float sparklesIntroAlpha;
    bool isTransitioning;

    void Awake()
    {
        UIState.ForceClearAll();
        InputLock.ForceClear();
        DestroyStrayRunObjects();
        UILayoutUtility.EnsureEventSystem();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        SetGroupAlpha(backdropGroup, 0f);
        SetGroupAlpha(titleGroup, 0f);
        SetGroupAlpha(titleTopOrnamentGroup, 0f);
        SetGroupAlpha(titleOrnamentGroup, 0f);
        SetGroupAlpha(titleSparklesGroup, 0f);
        if (buttonGroups != null)
        {
            for (int i = 0; i < buttonGroups.Length; i++)
                SetGroupAlpha(buttonGroups[i], 0f);
        }

        if (menuButtonGroup != null)
        {
            menuButtonGroup.SetInteractable(false);
            menuButtonGroup.SelectIndex(0);
        }

        if (backgroundImage != null && backgroundFrames != null && backgroundFrames.Length > 0)
            backgroundImage.sprite = backgroundFrames[0];
    }

    void Start()
    {
        ScreenFader.Instance.SetAlpha(1f);
        StartCoroutine(ScreenFader.Instance.FadeIn(faderFadeInDuration));
        StartCoroutine(PlayIntroSequence());
    }

    void Update()
    {
        UpdateBackgroundAnimation();
        UpdateSparklesPulse();
    }

    void UpdateBackgroundAnimation()
    {
        if (backgroundImage == null || backgroundFrames == null || backgroundFrames.Length == 0)
            return;

        frameTimer += Time.unscaledDeltaTime;
        while (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            currentFrame = (currentFrame + 1) % backgroundFrames.Length;
            backgroundImage.sprite = backgroundFrames[currentFrame];
        }
    }

    void UpdateSparklesPulse()
    {
        if (titleSparklesGroup == null || sparklesIntroAlpha <= 0f)
            return;

        float phase = (Time.unscaledTime / Mathf.Max(0.01f, sparklesPulsePeriod)) * Mathf.PI * 2f;
        float pulse = Mathf.Lerp(0.5f, 1.0f, 0.5f + 0.5f * Mathf.Sin(phase));
        titleSparklesGroup.alpha = sparklesIntroAlpha * pulse;
    }

    IEnumerator PlayIntroSequence()
    {
        StartCoroutine(FadeCanvasGroup(backdropGroup, titleFadeDuration));
        StartCoroutine(FadeCanvasGroup(titleGroup, titleFadeDuration));

        yield return new WaitForSecondsRealtime(ornamentDelay);

        StartCoroutine(FadeCanvasGroup(titleTopOrnamentGroup, ornamentFadeDuration));
        StartCoroutine(FadeCanvasGroup(titleOrnamentGroup, ornamentFadeDuration));
        StartCoroutine(FadeSparklesIntro(ornamentFadeDuration));

        if (buttonGroups != null)
        {
            for (int i = 0; i < buttonGroups.Length; i++)
            {
                StartCoroutine(FadeCanvasGroup(buttonGroups[i], buttonFadeDuration));
                if (i == 0 && menuButtonGroup != null)
                    menuButtonGroup.SetInteractable(true);

                if (i < buttonGroups.Length - 1)
                    yield return new WaitForSecondsRealtime(buttonStagger);
            }
        }
        else if (menuButtonGroup != null)
        {
            menuButtonGroup.SetInteractable(true);
        }
    }

    IEnumerator FadeSparklesIntro(float duration)
    {
        if (duration <= 0f)
        {
            sparklesIntroAlpha = 1f;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            sparklesIntroAlpha = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }

        sparklesIntroAlpha = 1f;
    }

    static IEnumerator FadeCanvasGroup(CanvasGroup group, float duration)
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

    static void SetGroupAlpha(CanvasGroup group, float alpha)
    {
        if (group != null)
            group.alpha = alpha;
    }

    public void OnStartPressed()
    {
        if (isTransitioning)
            return;

        isTransitioning = true;
        if (menuButtonGroup != null)
            menuButtonGroup.SetInteractable(false);

        ScreenFader.Instance.TransitionToScene(
            GameSession.StartingSceneName,
            startFadeOutDuration,
            sampleSceneFadeInDuration,
            GameSession.NewRun);
    }

    public void OnSettingsPressed()
    {
        if (isTransitioning)
            return;

        if (menuButtonGroup != null)
            menuButtonGroup.SetInteractable(false);

        PauseMenuController.OpenMainMenuSettings(() =>
        {
            if (menuButtonGroup != null && !isTransitioning)
                menuButtonGroup.SetInteractable(true);
        });
    }

    public void OnExitPressed()
    {
        if (isTransitioning)
            return;

        Application.Quit();
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#endif
    }

    static void DestroyStrayRunObjects()
    {
        foreach (CharMovement player in FindObjectsByType<CharMovement>())
            Destroy(player.gameObject);
        foreach (HealthHUDController hud in FindObjectsByType<HealthHUDController>())
            Destroy(hud.gameObject);
        foreach (RespawnScreenController respawn in FindObjectsByType<RespawnScreenController>())
            Destroy(respawn.gameObject);
        foreach (BackpackUIController backpack in FindObjectsByType<BackpackUIController>())
            Destroy(backpack.gameObject);
    }
}
