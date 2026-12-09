using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class UILayoutUtility
{
    public static readonly Vector2 ReferenceResolution = new Vector2(1280f, 720f);

    public static void ConfigureCanvas(Canvas canvas, int sortingOrder)
    {
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        canvas.pixelPerfect = false;

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null)
            scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (canvas.GetComponent<GraphicRaycaster>() == null)
            canvas.gameObject.AddComponent<GraphicRaycaster>();
    }

    /// <summary>
    /// Sets a RectTransform using top-left reference coordinates (1280x720, y downward).
    /// </summary>
    public static void SetTopLeftRect(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
    }

    /// <summary>
    /// Sets a RectTransform centered at (cx, cy) in top-left reference coordinates (1280x720, y downward).
    /// </summary>
    public static void SetTopLeftCenteredRect(RectTransform rt, float cx, float cy, float w, float h)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(cx, -cy);
        rt.sizeDelta = new Vector2(w, h);
    }

    public static void StretchFullScreen(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static void EnsureEventSystem(InputActionAsset actionsAsset = null)
    {
        EventSystem[] existing = Object.FindObjectsByType<EventSystem>();
        if (existing.Length > 0)
        {
            for (int i = 1; i < existing.Length; i++)
                Object.Destroy(existing[i].gameObject);

            EnsureInputSystemModule(existing[0], actionsAsset);
            return;
        }

        GameObject esObj = new GameObject("EventSystem");
        EventSystem es = esObj.AddComponent<EventSystem>();
        EnsureInputSystemModule(es, actionsAsset);
    }

    static void EnsureInputSystemModule(EventSystem es, InputActionAsset actionsAsset)
    {
        StandaloneInputModule legacy = es.GetComponent<StandaloneInputModule>();
        if (legacy != null)
            Object.Destroy(legacy);

        InputSystemUIInputModule module = es.GetComponent<InputSystemUIInputModule>();
        if (module == null)
            module = es.gameObject.AddComponent<InputSystemUIInputModule>();

        if (actionsAsset == null)
        {
            GameSessionConfig cfg = GameSession.Config;
            if (cfg != null)
                actionsAsset = cfg.inputActions;
        }

        if (actionsAsset != null && module.actionsAsset == null)
            module.actionsAsset = actionsAsset;
    }
}
