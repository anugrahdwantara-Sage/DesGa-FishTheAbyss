using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// View-only Backpack UI controller (Canvas sort order 90).
/// 4 category tabs (Items, Fish, Gear, Keys), 5x4 grid, detail preview column.
/// </summary>
public class BackpackUIController : MonoBehaviour
{
    const int Columns = 5;
    const int Rows = 4;
    const int SlotCount = Columns * Rows;

    static BackpackUIController instance;

    [Header("Root & Fade")]
    [SerializeField] CanvasGroup rootGroup;
    [SerializeField] float fadeDuration = 0.15f;

    [Header("Tabs")]
    [SerializeField] Image[] tabFrameImages;
    [SerializeField] Image[] tabIconImages;
    [SerializeField] Sprite tabNormalSprite;
    [SerializeField] Sprite tabSelectedSprite;
    [SerializeField] TMP_Text sectionTitleText;
    [SerializeField] Button arrowLeftButton;
    [SerializeField] Button arrowRightButton;

    [Header("Grid")]
    [SerializeField] BackpackSlotView[] slotViews;
    [SerializeField] RectTransform selectionCursor;

    [Header("Detail Column")]
    [SerializeField] Image detailPreviewIcon;
    [SerializeField] TMP_Text detailNameText;
    [SerializeField] TMP_Text detailDescriptionText;
    [SerializeField] TMP_Text detailOwnedText;

    [Header("Navigation")]
    [SerializeField] float repeatInitialDelay = 0.32f;
    [SerializeField] float repeatInterval = 0.12f;
    [SerializeField] InputActionAsset inputActions;

    public static BackpackUIController Instance => instance;

    ItemCategory currentTab = ItemCategory.Items;
    int selectedSlot;
    bool isOpen;
    bool holdsPause;
    bool holdsInputLock;

    InputAction backpackAction;
    InputAction cancelAction;
    InputAction tabLeftAction;
    InputAction tabRightAction;
    InputAction navigateAction;
    InputAction submitAction;
    InputActionAsset runtimeAsset;
    bool ownsAsset;

    Vector2Int heldNav;
    float nextRepeatTime;
    Coroutine fadeCoroutine;

    CharMovement playerMovement;
    CharacterHealth playerHealth;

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
            UILayoutUtility.ConfigureCanvas(canvas, 90);

        for (int i = 0; i < slotViews.Length; i++)
        {
            if (slotViews[i] != null)
                slotViews[i].Bind(this, i);
        }

        if (arrowLeftButton != null)
            arrowLeftButton.onClick.AddListener(() => SwitchTabDelta(-1));
        if (arrowRightButton != null)
            arrowRightButton.onClick.AddListener(() => SwitchTabDelta(1));

        SetupActions();
        HideImmediate();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start()
    {
        BindReferences();
        if (GameSession.Instance != null)
            GameSession.Instance.Inventory.OnChanged += RefreshUI;
    }

    void OnEnable()
    {
        EnableActions(true);
    }

    void OnDisable()
    {
        EnableActions(false);
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (GameSession.Instance != null)
            GameSession.Instance.Inventory.OnChanged -= RefreshUI;

        ReleaseLocks();

        if (runtimeAsset != null)
            Destroy(runtimeAsset);
        if (!ownsAsset)
        {
            backpackAction?.Dispose();
            cancelAction?.Dispose();
            tabLeftAction?.Dispose();
            tabRightAction?.Dispose();
            navigateAction?.Dispose();
            submitAction?.Dispose();
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == GameSession.MainMenuSceneName || scene.name == GameSession.EndingSceneName)
        {
            Destroy(gameObject);
            return;
        }

        BindReferences();
    }

    void BindReferences()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        playerMovement = playerObj != null ? playerObj.GetComponent<CharMovement>() : null;
        playerHealth = playerObj != null ? playerObj.GetComponent<CharacterHealth>() : null;
    }

    void SetupActions()
    {
        if (inputActions == null)
        {
            GameSessionConfig cfg = GameSession.Config;
            if (cfg != null)
                inputActions = cfg.inputActions;
        }

        if (inputActions != null)
        {
            runtimeAsset = Instantiate(inputActions);
            InputActionMap uiMap = runtimeAsset.FindActionMap("UI", false);
            if (uiMap != null)
            {
                backpackAction = uiMap.FindAction("Backpack", false);
                cancelAction = uiMap.FindAction("Cancel", false);
                tabLeftAction = uiMap.FindAction("TabLeft", false);
                tabRightAction = uiMap.FindAction("TabRight", false);
                navigateAction = uiMap.FindAction("Navigate", false);
                submitAction = uiMap.FindAction("Submit", false);
                ownsAsset = true;
                return;
            }
            Destroy(runtimeAsset);
            runtimeAsset = null;
        }

        backpackAction = new InputAction("Backpack", InputActionType.Button);
        backpackAction.AddBinding("<Keyboard>/tab");
        backpackAction.AddBinding("<Keyboard>/i");
        backpackAction.AddBinding("<Gamepad>/select");

        cancelAction = new InputAction("Cancel", InputActionType.Button);
        cancelAction.AddBinding("<Keyboard>/escape");
        cancelAction.AddBinding("<Gamepad>/buttonEast");

        tabLeftAction = new InputAction("TabLeft", InputActionType.Button);
        tabLeftAction.AddBinding("<Keyboard>/q");
        tabLeftAction.AddBinding("<Gamepad>/leftShoulder");

        tabRightAction = new InputAction("TabRight", InputActionType.Button);
        tabRightAction.AddBinding("<Keyboard>/e");
        tabRightAction.AddBinding("<Gamepad>/rightShoulder");

        navigateAction = new InputAction("Navigate", InputActionType.Value);
        navigateAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/s")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/a")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/d")
            .With("Right", "<Keyboard>/rightArrow");
        navigateAction.AddBinding("<Gamepad>/dpad");
        navigateAction.AddBinding("<Gamepad>/leftStick");

        submitAction = new InputAction("Submit", InputActionType.Button);
        submitAction.AddBinding("<Keyboard>/enter");
        submitAction.AddBinding("<Keyboard>/space");
        submitAction.AddBinding("<Gamepad>/buttonSouth");
        ownsAsset = false;
    }

    void EnableActions(bool enable)
    {
        if (enable)
        {
            backpackAction?.Enable();
            cancelAction?.Enable();
            tabLeftAction?.Enable();
            tabRightAction?.Enable();
            navigateAction?.Enable();
            submitAction?.Enable();
        }
        else
        {
            backpackAction?.Disable();
            cancelAction?.Disable();
            tabLeftAction?.Disable();
            tabRightAction?.Disable();
            navigateAction?.Disable();
            submitAction?.Disable();
        }
    }

    void Update()
    {
#if UNITY_EDITOR
        if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
            GameSession.Instance?.DebugAddSampleItems();
#else
        if (Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
            GameSession.Instance?.DebugAddSampleItems();
#endif

        bool customBackpackKey = GameKeybinds.GetKey(GameAction.Backpack) != Key.Tab;
        bool togglePressed = customBackpackKey
            ? GameKeybinds.WasPressedThisFrame(GameAction.Backpack) ||
              (Gamepad.current != null && Gamepad.current.selectButton.wasPressedThisFrame)
            : (backpackAction != null && backpackAction.WasPressedThisFrame());

        if (togglePressed)
        {
            if (isOpen)
                Close();
            else if (CanOpen())
                Open();
            return;
        }

        if (!isOpen)
            return;

        if (cancelAction != null && cancelAction.WasPressedThisFrame())
        {
            Close();
            return;
        }

        if (tabLeftAction != null && tabLeftAction.WasPressedThisFrame())
            SwitchTabDelta(-1);
        else if (tabRightAction != null && tabRightAction.WasPressedThisFrame())
            SwitchTabDelta(1);

        HandleGridNavigation();

        if (submitAction != null && submitAction.WasPressedThisFrame())
            OnSlotSubmit(selectedSlot);
    }

    bool CanOpen()
    {
        if (SceneManager.GetActiveScene().name == GameSession.MainMenuSceneName)
            return false;

        if (UIState.IsRespawnOpen || UIState.IsCutsceneOrDialogActive)
            return false;

        if (Boss.IsAnyBossEmerging)
            return false;

        if (playerHealth == null || playerMovement == null)
            BindReferences();

        if (playerHealth != null && playerHealth.IsDead)
            return false;

        if (playerMovement != null && playerMovement.IsFishing)
            return false;

        return true;
    }

    public void Open()
    {
        if (isOpen || !CanOpen())
            return;

        isOpen = true;
        selectedSlot = 0;
        heldNav = Vector2Int.zero;

        UIState.IsBackpackOpen = true;
        if (!holdsPause)
        {
            UIState.PushPause();
            holdsPause = true;
        }
        if (!holdsInputLock)
        {
            InputLock.Acquire();
            holdsInputLock = true;
        }

        HealthHUDController.Instance?.UpdateModalVisibility();
        RefreshUI();

        if (rootGroup != null)
        {
            rootGroup.blocksRaycasts = true;
            rootGroup.interactable = true;
        }

        StartFade(1f);
    }

    public void Close()
    {
        if (!isOpen)
            return;

        isOpen = false;
        heldNav = Vector2Int.zero;

        UIState.IsBackpackOpen = false;
        ReleaseLocks();
        HealthHUDController.Instance?.UpdateModalVisibility();

        if (rootGroup != null)
        {
            rootGroup.blocksRaycasts = false;
            rootGroup.interactable = false;
        }

        StartFade(0f);
    }

    public void ForceCloseImmediate()
    {
        isOpen = false;
        heldNav = Vector2Int.zero;
        UIState.IsBackpackOpen = false;
        ReleaseLocks();
        HideImmediate();
        HealthHUDController.Instance?.UpdateModalVisibility();
    }

    void HideImmediate()
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        if (rootGroup != null)
        {
            rootGroup.alpha = 0f;
            rootGroup.blocksRaycasts = false;
            rootGroup.interactable = false;
        }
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

    void StartFade(float targetAlpha)
    {
        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeRoutine(targetAlpha));
    }

    IEnumerator FadeRoutine(float targetAlpha)
    {
        if (rootGroup == null)
            yield break;

        float start = rootGroup.alpha;
        if (fadeDuration <= 0f)
        {
            rootGroup.alpha = targetAlpha;
            fadeCoroutine = null;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            rootGroup.alpha = Mathf.Lerp(start, targetAlpha, Mathf.Clamp01(elapsed / fadeDuration));
            yield return null;
        }

        rootGroup.alpha = targetAlpha;
        fadeCoroutine = null;
    }

    public void SelectTab(int tabIndex)
    {
        int clamped = Mathf.Clamp(tabIndex, 0, 3);
        ItemCategory next = (ItemCategory)clamped;
        if (next == currentTab)
            return;

        currentTab = next;
        selectedSlot = 0;
        RefreshUI();
    }

    void SwitchTabDelta(int delta)
    {
        int next = Mathf.Clamp((int)currentTab + delta, 0, 3);
        SelectTab(next);
    }

    void HandleGridNavigation()
    {
        Vector2 raw = navigateAction != null ? navigateAction.ReadValue<Vector2>() : Vector2.zero;
        int dx = raw.x > 0.5f ? 1 : raw.x < -0.5f ? -1 : 0;
        int dy = raw.y > 0.5f ? -1 : raw.y < -0.5f ? 1 : 0;

        Vector2Int dir = new Vector2Int(dx, dy);
        if (dir == Vector2Int.zero)
        {
            heldNav = Vector2Int.zero;
            return;
        }

        if (dir != heldNav)
        {
            heldNav = dir;
            MoveSlot(dir.x, dir.y);
            nextRepeatTime = Time.unscaledTime + repeatInitialDelay;
        }
        else if (Time.unscaledTime >= nextRepeatTime)
        {
            MoveSlot(dir.x, dir.y);
            nextRepeatTime = Time.unscaledTime + repeatInterval;
        }
    }

    void MoveSlot(int dx, int dy)
    {
        int col = Mathf.Clamp((selectedSlot % Columns) + dx, 0, Columns - 1);
        int row = Mathf.Clamp((selectedSlot / Columns) + dy, 0, Rows - 1);
        int next = row * Columns + col;
        if (next != selectedSlot)
            SelectSlot(next);
    }

    public void SelectSlot(int index)
    {
        selectedSlot = Mathf.Clamp(index, 0, SlotCount - 1);
        UpdateSelectionCursor();
        UpdateDetailColumn();
    }

    internal void HandleSlotPointerEnter(int index)
    {
        if (!isOpen)
            return;

        SelectSlot(index);
    }

    internal void HandleSlotPointerClick(int index)
    {
        if (!isOpen)
            return;

        SelectSlot(index);
        OnSlotSubmit(selectedSlot);
    }

    public void OnSlotSubmit(int slotIndex)
    {
        // TODO: Implement item use/equip/drop
    }

    void RefreshUI()
    {
        UpdateTabsVisual();
        UpdateGridSlots();
        UpdateSelectionCursor();
        UpdateDetailColumn();
    }

    void UpdateTabsVisual()
    {
        int activeIdx = (int)currentTab;
        for (int i = 0; i < tabFrameImages.Length; i++)
        {
            bool selected = i == activeIdx;
            if (tabFrameImages[i] != null)
                tabFrameImages[i].sprite = selected ? tabSelectedSprite : tabNormalSprite;
            if (i < tabIconImages.Length && tabIconImages[i] != null)
            {
                Color c = tabIconImages[i].color;
                c.a = selected ? 1f : 0.55f;
                tabIconImages[i].color = c;
            }
        }

        if (sectionTitleText != null)
            sectionTitleText.text = currentTab.ToString().ToUpperInvariant();
    }

    void UpdateGridSlots()
    {
        Inventory inv = GameSession.Instance?.Inventory;
        IReadOnlyList<Inventory.ItemStack> stacks = inv?.GetStacks(currentTab);

        for (int i = 0; i < slotViews.Length; i++)
        {
            if (slotViews[i] == null)
                continue;

            Inventory.ItemStack stack = stacks != null && i < stacks.Count ? stacks[i] : null;
            slotViews[i].SetStack(stack);
        }
    }

    void UpdateSelectionCursor()
    {
        if (selectionCursor == null)
            return;

        int col = selectedSlot % Columns;
        int row = selectedSlot / Columns;
        float slotX = 220f + col * 92f;
        float slotY = 246f + row * 92f;
        UILayoutUtility.SetTopLeftRect(selectionCursor, slotX - 8f, slotY - 8f, 96f, 96f);
    }

    void UpdateDetailColumn()
    {
        Inventory inv = GameSession.Instance?.Inventory;
        IReadOnlyList<Inventory.ItemStack> stacks = inv?.GetStacks(currentTab);
        Inventory.ItemStack stack = stacks != null && selectedSlot >= 0 && selectedSlot < stacks.Count
            ? stacks[selectedSlot]
            : null;

        bool hasItem = stack != null && stack.item != null && stack.count > 0;
        if (!hasItem)
        {
            if (detailPreviewIcon != null) detailPreviewIcon.enabled = false;
            if (detailNameText != null) detailNameText.enabled = false;
            if (detailDescriptionText != null) detailDescriptionText.enabled = false;
            if (detailOwnedText != null) detailOwnedText.enabled = false;
            return;
        }

        ItemData item = stack.item;
        if (detailPreviewIcon != null)
        {
            detailPreviewIcon.sprite = item.icon;
            detailPreviewIcon.enabled = item.icon != null;
        }
        if (detailNameText != null)
        {
            detailNameText.text = item.displayName;
            detailNameText.enabled = true;
        }
        if (detailDescriptionText != null)
        {
            detailDescriptionText.text = item.description;
            detailDescriptionText.enabled = true;
        }
        if (detailOwnedText != null)
        {
            int totalOwned = inv.GetCount(item);
            detailOwnedText.text = $"Owned x{totalOwned}";
            detailOwnedText.enabled = true;
        }
    }
}
