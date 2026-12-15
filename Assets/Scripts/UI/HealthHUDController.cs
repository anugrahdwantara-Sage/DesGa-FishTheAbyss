using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Event-driven pooled health HUD (Canvas sort order 10).
/// Binds to the player's CharacterHealth and rebinds on scene loads/respawn.
/// </summary>
public class HealthHUDController : MonoBehaviour
{
    static HealthHUDController instance;

    struct PendingStep
    {
        public int index;
        public bool isGain;
    }

    [Header("References")]
    [SerializeField] CanvasGroup canvasGroup;
    [SerializeField] RectTransform dropsContainer;
    [SerializeField] HealthDropView dropPrefab;
    [SerializeField] Sprite fullDropSprite;
    [SerializeField] Sprite emptyDropSprite;

    [Header("Layout (1280x720 Top-Left Reference)")]
    [SerializeField] Vector2 startPosition = new Vector2(40f, 26f);
    [SerializeField] Vector2 dropSize = new Vector2(48f, 64f);
    [SerializeField] float columnStep = 54f;
    [SerializeField] float rowSpacing = 52f;
    [SerializeField, Min(1)] int maxPerRow = 10;

    [Header("Timings (Unscaled)")]
    [SerializeField] float staggerDelay = 0.12f;
    [SerializeField] float visibilityFadeDuration = 0.2f;

    readonly List<HealthDropView> activeDrops = new List<HealthDropView>();
    readonly Stack<HealthDropView> pooledDrops = new Stack<HealthDropView>();
    readonly Queue<PendingStep> pendingSteps = new Queue<PendingStep>();

    CharacterHealth boundHealth;
    int displayedCurrent;
    int displayedMax;
    bool isVisible = true;
    Coroutine stepCoroutine;
    Coroutine fadeCoroutine;

    public static HealthHUDController Instance => instance;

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
            UILayoutUtility.ConfigureCanvas(canvas, 10);

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
        if (dropsContainer == null)
            dropsContainer = transform as RectTransform;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start()
    {
        BindToPlayer();
        RefreshVisibilityImmediate();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        UnbindPlayer();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == GameSession.MainMenuSceneName || scene.name == GameSession.EndingSceneName)
        {
            Destroy(gameObject);
            return;
        }

        BindToPlayer();
        RefreshVisibilityImmediate();
    }

    public void HideForEnding()
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }
        isVisible = false;
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;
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

        boundHealth = health;
        boundHealth.OnHealthChanged += HandleHealthChanged;
        boundHealth.OnMaxHealthChanged += HandleMaxHealthChanged;

        RebuildImmediate(boundHealth.CurrentHealth, boundHealth.MaxHealth);
    }

    void UnbindPlayer()
    {
        if (boundHealth != null)
        {
            boundHealth.OnHealthChanged -= HandleHealthChanged;
            boundHealth.OnMaxHealthChanged -= HandleMaxHealthChanged;
            boundHealth = null;
        }
    }

    public void UpdateModalVisibility()
    {
        bool shouldShow = !UIState.IsAnyModalOpen;
        if (shouldShow == isVisible)
            return;

        isVisible = shouldShow;
        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeVisibilityRoutine(shouldShow ? 1f : 0f));
    }

    void RefreshVisibilityImmediate()
    {
        isVisible = !UIState.IsAnyModalOpen;
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }
        if (canvasGroup != null)
            canvasGroup.alpha = isVisible ? 1f : 0f;
    }

    IEnumerator FadeVisibilityRoutine(float targetAlpha)
    {
        if (canvasGroup == null)
            yield break;

        float startAlpha = canvasGroup.alpha;
        if (visibilityFadeDuration <= 0f)
        {
            canvasGroup.alpha = targetAlpha;
            fadeCoroutine = null;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < visibilityFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(elapsed / visibilityFadeDuration));
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
        fadeCoroutine = null;
    }

    public void RebuildImmediate(int current, int max)
    {
        StopStepQueue();
        max = Mathf.Max(0, max);
        current = Mathf.Clamp(current, 0, max);

        while (activeDrops.Count > max)
            ReturnLastDropToPool();

        while (activeDrops.Count < max)
        {
            int idx = activeDrops.Count;
            HealthDropView drop = GetDropFromPool();
            PositionDrop(drop, idx);
            drop.SetStateImmediate(idx < current);
            activeDrops.Add(drop);
        }

        for (int i = 0; i < activeDrops.Count; i++)
        {
            PositionDrop(activeDrops[i], i);
            activeDrops[i].SetStateImmediate(i < current);
        }

        displayedCurrent = current;
        displayedMax = max;
    }

    void HandleMaxHealthChanged(int newMax)
    {
        newMax = Mathf.Max(0, newMax);
        int oldMax = displayedMax;
        if (newMax == oldMax)
            return;

        int liveCurrent = boundHealth != null ? boundHealth.CurrentHealth : Mathf.Min(displayedCurrent, newMax);

        if (newMax > oldMax)
        {
            for (int i = oldMax; i < newMax; i++)
            {
                HealthDropView drop = GetDropFromPool();
                PositionDrop(drop, i);
                bool shouldBeFull = i < liveCurrent;
                drop.PlayAppear(shouldBeFull);
                activeDrops.Add(drop);
            }
            displayedMax = newMax;
            if (liveCurrent > displayedCurrent)
                displayedCurrent = Mathf.Clamp(liveCurrent, 0, displayedMax);
        }
        else
        {
            while (activeDrops.Count > newMax)
                ReturnLastDropToPool();

            displayedMax = newMax;
            displayedCurrent = Mathf.Clamp(displayedCurrent, 0, displayedMax);
            PruneInvalidSteps();
        }
    }

    void HandleHealthChanged(int newCurrent, int newMax)
    {
        if (newMax != displayedMax)
            HandleMaxHealthChanged(newMax);

        newCurrent = Mathf.Clamp(newCurrent, 0, displayedMax);
        if (newCurrent == displayedCurrent)
            return;

        if (newCurrent < displayedCurrent)
        {
            // Damage empties highest full index first
            for (int idx = displayedCurrent - 1; idx >= newCurrent; idx--)
                pendingSteps.Enqueue(new PendingStep { index = idx, isGain = false });
        }
        else
        {
            // Heal fills lowest empty index first
            for (int idx = displayedCurrent; idx < newCurrent; idx++)
                pendingSteps.Enqueue(new PendingStep { index = idx, isGain = true });
        }

        displayedCurrent = newCurrent;
        if (stepCoroutine == null && pendingSteps.Count > 0)
            stepCoroutine = StartCoroutine(ProcessStepQueue());
    }

    IEnumerator ProcessStepQueue()
    {
        while (pendingSteps.Count > 0)
        {
            PendingStep step = pendingSteps.Dequeue();
            if (step.index >= 0 && step.index < activeDrops.Count)
            {
                if (step.isGain)
                    activeDrops[step.index].PlayRefill();
                else
                    activeDrops[step.index].PlayLose();
            }

            if (pendingSteps.Count > 0 && staggerDelay > 0f)
                yield return new WaitForSecondsRealtime(staggerDelay);
        }

        stepCoroutine = null;
    }

    void PruneInvalidSteps()
    {
        if (pendingSteps.Count == 0)
            return;

        int count = pendingSteps.Count;
        for (int i = 0; i < count; i++)
        {
            PendingStep step = pendingSteps.Dequeue();
            if (step.index >= 0 && step.index < activeDrops.Count)
                pendingSteps.Enqueue(step);
        }
    }

    void StopStepQueue()
    {
        pendingSteps.Clear();
        if (stepCoroutine != null)
        {
            StopCoroutine(stepCoroutine);
            stepCoroutine = null;
        }
    }

    HealthDropView GetDropFromPool()
    {
        HealthDropView view;
        if (pooledDrops.Count > 0)
        {
            view = pooledDrops.Pop();
            view.gameObject.SetActive(true);
        }
        else if (dropPrefab != null)
        {
            view = Instantiate(dropPrefab, dropsContainer);
        }
        else
        {
            GameObject go = new GameObject("HealthDrop", typeof(RectTransform), typeof(Image), typeof(HealthDropView));
            go.transform.SetParent(dropsContainer, false);
            Image img = go.GetComponent<Image>();
            img.raycastTarget = false;
            view = go.GetComponent<HealthDropView>();
        }

        view.ConfigureSprites(fullDropSprite, emptyDropSprite);
        return view;
    }

    void ReturnLastDropToPool()
    {
        int lastIndex = activeDrops.Count - 1;
        if (lastIndex < 0)
            return;

        HealthDropView view = activeDrops[lastIndex];
        activeDrops.RemoveAt(lastIndex);
        view.gameObject.SetActive(false);
        pooledDrops.Push(view);
    }

    void PositionDrop(HealthDropView drop, int index)
    {
        int perRow = Mathf.Max(1, maxPerRow);
        int col = index % perRow;
        int row = index / perRow;
        float x = startPosition.x + col * columnStep;
        float y = startPosition.y + row * rowSpacing;

        RectTransform rt = drop.transform as RectTransform;
        if (rt != null)
            UILayoutUtility.SetTopLeftRect(rt, x, y, dropSize.x, dropSize.y);
    }
}
