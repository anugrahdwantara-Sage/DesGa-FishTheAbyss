using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EndingSequenceController : MonoBehaviour
{
    enum CreditLineType
    {
        Heading,
        Name,
        Gap
    }

    struct CreditLine
    {
        public CreditLineType type;
        public string text;
    }

    [Header("Scene References")]
    [SerializeField] Canvas endingCanvas;
    [SerializeField] Image blackBackground;
    [SerializeField] TextAsset creditsText;
    [SerializeField] TMP_FontAsset headingFont;
    [SerializeField] TMP_FontAsset nameFont;
    [SerializeField] Material titleGlowMaterial;

    [Header("Credits")]
    [SerializeField, Min(0f)] float creditsFadeInDuration = 1f;
    [SerializeField, Min(0f)] float creditsScrollSpeed = 60f;
    [SerializeField, Min(0f)] float creditsFastScrollSpeed = 240f;
    [SerializeField, Min(0f)] float headingFontSize = 40f;
    [SerializeField, Min(0f)] float nameFontSize = 28f;
    [SerializeField, Min(0f)] float creditsGapHeight = 36f;
    [SerializeField] Color headingColor = new Color32(191, 233, 245, 255);
    [SerializeField] Color nameColor = new Color32(232, 238, 240, 255);
    [SerializeField, Min(0f)] float creditsBottomOffset = 24f;

    [Header("Final Text")]
    [SerializeField, Min(0f)] float blackAfterCreditsDuration = 2f;
    [SerializeField, Min(0f)] float firstLineFadeInDuration = 2f;
    [SerializeField, Min(0f)] float firstLineHoldDuration = 3f;
    [SerializeField, Min(0f)] float secondLineFadeInDuration = 3f;
    [SerializeField, Min(0f)] float finalTextHoldDuration = 4f;
    [SerializeField, Min(0f)] float finalTextFadeOutDuration = 2.5f;
    [SerializeField, Min(0f)] float finalBlackDuration = 1.5f;
    [SerializeField] Color firstLineColor = new Color32(191, 233, 245, 255);
    [SerializeField] Color secondLineColor = new Color32(143, 166, 178, 255);

    [Header("Audio")]
    [SerializeField, Min(0f)] float audioFadeOutDuration = 2f;

    CanvasGroup creditsGroup;
    CanvasGroup finalTextGroup;
    RectTransform creditsContent;
    TMP_Text firstLine;
    TMP_Text secondLine;
    InputAction submitAction;
    InputActionAsset runtimeInputAsset;
    float creditsContentHeight;

    IEnumerator Start()
    {
        if (!ValidateReferences())
            yield break;

        UIState.ForceClearAll();
        InputLock.Acquire();
        ScreenFader.Instance.SetAlpha(0f);
        SetupSubmitAction();
        if (!BuildCredits())
        {
            InputLock.Release();
            yield break;
        }

        BuildFinalText();
        StartCoroutine(FadeAudioOut());
        yield return PlaySequence();
    }

    void OnDestroy()
    {
        submitAction?.Disable();
        if (runtimeInputAsset != null)
            Destroy(runtimeInputAsset);
        else
            submitAction?.Dispose();
    }

    bool ValidateReferences()
    {
        if (endingCanvas == null || blackBackground == null || creditsText == null ||
            headingFont == null || nameFont == null || titleGlowMaterial == null)
        {
            Debug.LogError("EndingSequenceController is missing a required scene reference.", this);
            return false;
        }

        return true;
    }

    void SetupSubmitAction()
    {
        GameSessionConfig config = GameSession.Config;
        if (config != null && config.inputActions != null)
        {
            runtimeInputAsset = Instantiate(config.inputActions);
            InputActionMap uiMap = runtimeInputAsset.FindActionMap("UI", false);
            if (uiMap != null)
                submitAction = uiMap.FindAction("Submit", false);
        }

        if (submitAction == null)
        {
            if (runtimeInputAsset != null)
            {
                Destroy(runtimeInputAsset);
                runtimeInputAsset = null;
            }

            submitAction = new InputAction("Credits Submit", InputActionType.Button);
            submitAction.AddBinding("<Keyboard>/space");
            submitAction.AddBinding("<Keyboard>/enter");
        }

        submitAction.Enable();
    }

    bool BuildCredits()
    {
        Canvas.ForceUpdateCanvases();
        RectTransform canvasRect = endingCanvas.transform as RectTransform;

        GameObject viewportObject = new GameObject("Credits Viewport", typeof(RectTransform), typeof(RectMask2D));
        RectTransform viewport = viewportObject.GetComponent<RectTransform>();
        viewport.SetParent(endingCanvas.transform, false);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = Vector2.zero;
        viewport.offsetMax = Vector2.zero;

        GameObject contentObject = new GameObject("Credits Content", typeof(RectTransform), typeof(CanvasGroup));
        creditsContent = contentObject.GetComponent<RectTransform>();
        creditsContent.SetParent(viewport, false);
        creditsContent.anchorMin = new Vector2(0.5f, 1f);
        creditsContent.anchorMax = new Vector2(0.5f, 1f);
        creditsContent.pivot = new Vector2(0.5f, 1f);
        creditsContent.anchoredPosition = new Vector2(0f, -canvasRect.rect.height - creditsBottomOffset);
        creditsContent.sizeDelta = new Vector2(Mathf.Max(0f, canvasRect.rect.width - 80f), 0f);
        creditsGroup = contentObject.GetComponent<CanvasGroup>();
        creditsGroup.alpha = 0f;
        creditsGroup.blocksRaycasts = false;
        creditsGroup.interactable = false;

        List<CreditLine> lines = ParseCredits();
        if (lines.Count == 0)
        {
            Debug.LogError("Credits.txt contains no displayable lines.", this);
            return false;
        }

        float y = 0f;
        for (int i = 0; i < lines.Count; i++)
        {
            CreditLine line = lines[i];
            if (line.type == CreditLineType.Gap)
            {
                y += creditsGapHeight;
                continue;
            }

            bool isHeading = line.type == CreditLineType.Heading;
            float fontSize = isHeading ? headingFontSize : nameFontSize;
            float rowHeight = fontSize * 1.4f;
            TMP_Text text = CreateText(
                isHeading ? "Credit Heading" : "Credit Name",
                line.text,
                isHeading ? headingFont : nameFont,
                fontSize,
                isHeading ? headingColor : nameColor,
                null);
            RectTransform textRect = text.transform as RectTransform;
            textRect.SetParent(creditsContent, false);
            textRect.anchorMin = new Vector2(0.5f, 1f);
            textRect.anchorMax = new Vector2(0.5f, 1f);
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.anchoredPosition = new Vector2(0f, -y - rowHeight * 0.5f);
            textRect.sizeDelta = new Vector2(creditsContent.sizeDelta.x, rowHeight);
            y += rowHeight;
        }

        creditsContentHeight = y;
        creditsContent.sizeDelta = new Vector2(creditsContent.sizeDelta.x, creditsContentHeight);
        return true;
    }

    List<CreditLine> ParseCredits()
    {
        List<CreditLine> lines = new List<CreditLine>();
        using (StringReader reader = new StringReader(creditsText.text))
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Length == 0)
                {
                    lines.Add(new CreditLine { type = CreditLineType.Gap });
                }
                else if (line.StartsWith("# "))
                {
                    lines.Add(new CreditLine { type = CreditLineType.Heading, text = line.Substring(2) });
                }
                else if (line.StartsWith("-"))
                {
                    string name = line.Length > 1 && line[1] == ' ' ? line.Substring(2) : line.Substring(1);
                    lines.Add(new CreditLine { type = CreditLineType.Name, text = name });
                }
                else
                {
                    lines.Add(new CreditLine { type = CreditLineType.Name, text = line });
                }
            }
        }

        return lines;
    }

    void BuildFinalText()
    {
        GameObject groupObject = new GameObject("Final Text", typeof(RectTransform), typeof(CanvasGroup));
        RectTransform groupRect = groupObject.GetComponent<RectTransform>();
        groupRect.SetParent(endingCanvas.transform, false);
        groupRect.anchorMin = Vector2.zero;
        groupRect.anchorMax = Vector2.one;
        groupRect.offsetMin = Vector2.zero;
        groupRect.offsetMax = Vector2.zero;
        finalTextGroup = groupObject.GetComponent<CanvasGroup>();

        firstLine = CreateText(
            "Conquered Line",
            "You've conquered the abyss",
            headingFont,
            64f,
            firstLineColor,
            titleGlowMaterial);
        firstLine.transform.SetParent(groupRect, false);
        SetCenteredTextRect(firstLine.rectTransform, 0f, 30f, 1200f, 110f);
        SetTextAlpha(firstLine, 0f);

        secondLine = CreateText(
            "Final Line",
            "At least for now.",
            nameFont,
            36f,
            secondLineColor,
            null);
        secondLine.transform.SetParent(groupRect, false);
        SetCenteredTextRect(secondLine.rectTransform, 0f, -40f, 1100f, 80f);
        SetTextAlpha(secondLine, 0f);
    }

    IEnumerator PlaySequence()
    {
        StartCoroutine(FadeCanvasGroup(creditsGroup, 1f, creditsFadeInDuration));
        yield return ScrollCredits();

        yield return new WaitForSecondsRealtime(blackAfterCreditsDuration);
        yield return FadeText(firstLine, 1f, firstLineFadeInDuration);
        yield return new WaitForSecondsRealtime(firstLineHoldDuration);
        yield return FadeText(secondLine, 1f, secondLineFadeInDuration);
        yield return new WaitForSecondsRealtime(finalTextHoldDuration);
        yield return FadeCanvasGroup(finalTextGroup, 0f, finalTextFadeOutDuration);
        yield return new WaitForSecondsRealtime(finalBlackDuration);
        yield return ReturnToMainMenu();
    }

    IEnumerator ScrollCredits()
    {
        while (creditsContent.anchoredPosition.y < creditsContentHeight)
        {
            float speed = IsSpeedUpHeld() ? creditsFastScrollSpeed : creditsScrollSpeed;
            Vector2 position = creditsContent.anchoredPosition;
            position.y = Mathf.MoveTowards(
                position.y,
                creditsContentHeight,
                speed * Time.unscaledDeltaTime);
            creditsContent.anchoredPosition = position;
            yield return null;
        }

        creditsContent.anchoredPosition = new Vector2(0f, creditsContentHeight);
        if (creditsGroup.alpha < 1f)
            yield return FadeCanvasGroup(creditsGroup, 1f, creditsFadeInDuration);
    }

    bool IsSpeedUpHeld()
    {
        return submitAction != null && submitAction.IsPressed() ||
            GameKeybinds.IsPressed(GameAction.Attack);
    }

    IEnumerator ReturnToMainMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(GameSession.MainMenuSceneName))
        {
            Debug.LogError($"Scene '{GameSession.MainMenuSceneName}' is not included in the Build Settings.", this);
            yield break;
        }

        ScreenFader.Instance.SetAlpha(1f);
        UIState.ForceClearAll();
        InputLock.ForceClear();
        GameSession.NewRun();

        foreach (CharMovement player in FindObjectsByType<CharMovement>())
            Destroy(player.gameObject);
        foreach (HealthHUDController hud in FindObjectsByType<HealthHUDController>())
            Destroy(hud.gameObject);
        foreach (BackpackUIController backpack in FindObjectsByType<BackpackUIController>())
            Destroy(backpack.gameObject);
        foreach (RespawnScreenController respawn in FindObjectsByType<RespawnScreenController>())
            Destroy(respawn.gameObject);

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(GameSession.MainMenuSceneName, LoadSceneMode.Single);
        if (loadOperation == null)
        {
            Debug.LogError($"Could not start loading scene '{GameSession.MainMenuSceneName}'.", this);
            yield break;
        }

        while (!loadOperation.isDone)
            yield return null;
    }

    IEnumerator FadeAudioOut()
    {
        AudioSource[] sources = FindObjectsByType<AudioSource>();
        List<AudioSource> activeSources = new List<AudioSource>();
        List<float> startingVolumes = new List<float>();
        for (int i = 0; i < sources.Length; i++)
        {
            if (sources[i] != null && sources[i].isPlaying)
            {
                activeSources.Add(sources[i]);
                startingVolumes.Add(sources[i].volume);
            }
        }

        if (activeSources.Count == 0)
            yield break;

        if (audioFadeOutDuration <= 0f)
        {
            for (int i = 0; i < activeSources.Count; i++)
            {
                if (activeSources[i] != null)
                    activeSources[i].Stop();
            }
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < audioFadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float alpha = 1f - Mathf.Clamp01(elapsed / audioFadeOutDuration);
            for (int i = 0; i < activeSources.Count; i++)
            {
                if (activeSources[i] != null)
                    activeSources[i].volume = startingVolumes[i] * alpha;
            }
            yield return null;
        }

        for (int i = 0; i < activeSources.Count; i++)
        {
            if (activeSources[i] != null)
                activeSources[i].Stop();
        }
    }

    static TMP_Text CreateText(
        string objectName,
        string value,
        TMP_FontAsset font,
        float fontSize,
        Color color,
        Material material)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = font;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        if (material != null)
            text.fontSharedMaterial = material;
        return text;
    }

    static void SetCenteredTextRect(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    static void SetTextAlpha(TMP_Text text, float alpha)
    {
        Color color = text.color;
        color.a = Mathf.Clamp01(alpha);
        text.color = color;
    }

    static IEnumerator FadeText(TMP_Text text, float targetAlpha, float duration)
    {
        float startAlpha = text.color.a;
        if (duration <= 0f)
        {
            SetTextAlpha(text, targetAlpha);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            SetTextAlpha(text, Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }
        SetTextAlpha(text, targetAlpha);
    }

    static IEnumerator FadeCanvasGroup(CanvasGroup group, float targetAlpha, float duration)
    {
        float startAlpha = group.alpha;
        if (duration <= 0f)
        {
            group.alpha = targetAlpha;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        group.alpha = targetAlpha;
    }

}
