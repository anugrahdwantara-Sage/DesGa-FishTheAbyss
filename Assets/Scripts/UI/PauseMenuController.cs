using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Persistent Escape Pause Menu (Continue, Settings, Exit to Main Menu)
/// and shared Settings + Key Bindings modal accessible from both MainMenu and in-game Pause.
/// Canvas sort order 95 (above Backpack 90, below Respawn 100 and ScreenFader 1000).
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    public enum ViewMode
    {
        None = 0,
        Pause = 1,
        SettingsFromPause = 2,
        SettingsFromMainMenu = 3,
        KeybindsFromPause = 4,
        KeybindsFromMainMenu = 5
    }

    sealed class UIButtonRow : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        PauseMenuController owner;
        ViewMode panelGroup;
        int index;

        public void Bind(PauseMenuController controller, ViewMode group, int rowIndex)
        {
            owner = controller;
            panelGroup = group;
            index = rowIndex;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            owner?.OnRowHovered(panelGroup, index);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                owner?.OnRowClicked(panelGroup, index);
        }
    }

    const int KeybindResetIndex = 11;
    const int KeybindBackIndex = 12;

    static PauseMenuController instance;

    readonly List<Image> pauseRowBackgrounds = new List<Image>();
    readonly List<TMP_Text> pauseRowLabels = new List<TMP_Text>();
    readonly List<Image> settingsRowBackgrounds = new List<Image>();
    readonly List<TMP_Text> settingsRowLabels = new List<TMP_Text>();
    readonly List<Image> keybindRowBackgrounds = new List<Image>();
    readonly List<TMP_Text> keybindRowLabels = new List<TMP_Text>();
    readonly List<TMP_Text> keybindValueTexts = new List<TMP_Text>();

    Canvas rootCanvas;
    CanvasGroup rootGroup;
    GameObject pausePanel;
    GameObject settingsPanel;
    GameObject keybindsPanel;
    TMP_Text pauseAreaSubtitle;
    TMP_Text pauseTitle;
    TMP_Text settingsTitle;
    TMP_Text keybindsTitle;
    TMP_Text volumeValueText;
    TMP_Text fullscreenValueText;
    TMP_Text vsyncValueText;
    TMP_Text minimapValueText;
    TMP_Text languageValueText;
    TMP_Text keybindStatusText;

    ViewMode mode = ViewMode.None;
    int pauseSelectedIndex;
    int settingsSelectedIndex;
    int keybindSelectedIndex;
    int listeningKeybindIndex = -1;
    bool holdsPause;
    bool holdsInputLock;
    bool isTransitioning;
    Action mainMenuClosedCallback;

    public static PauseMenuController Instance => EnsureInstance();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (SceneManager.GetActiveScene().name == GameSession.EndingSceneName)
            return;
        EnsureInstance();
    }

    public static PauseMenuController EnsureInstance()
    {
        if (SceneManager.GetActiveScene().name == GameSession.EndingSceneName)
            return null;

        if (instance != null)
            return instance;

        PauseMenuController existing = FindAnyObjectByType<PauseMenuController>();
        if (existing != null)
        {
            instance = existing;
            DontDestroyOnLoad(instance.gameObject);
            return instance;
        }

        GameObject go = new GameObject("PauseMenuController");
        instance = go.AddComponent<PauseMenuController>();
        DontDestroyOnLoad(go);
        return instance;
    }

    public static void OpenMainMenuSettings(Action onClosed)
    {
        PauseMenuController controller = EnsureInstance();
        controller.ShowSettingsFromMainMenu(onClosed);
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
        GameSettings.EnsureLoaded();
        GameKeybinds.EnsureLoaded();
        BuildUI();
        HideImmediate();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        ReleaseLocks();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode loadMode)
    {
        isTransitioning = false;
        if (scene.name == GameSession.EndingSceneName)
        {
            Destroy(gameObject);
            return;
        }

        if (mode != ViewMode.None)
            ForceCloseImmediate();
    }

    void Update()
    {
        if (isTransitioning)
            return;

        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        bool escapePressed = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
            (gamepad != null && gamepad.startButton.wasPressedThisFrame);

        string activeScene = SceneManager.GetActiveScene().name;
        if (activeScene == GameSession.EndingSceneName)
            return;
        bool isMainMenu = string.IsNullOrEmpty(activeScene) || activeScene == GameSession.MainMenuSceneName;

        if (mode == ViewMode.None)
        {
            if (isMainMenu || !escapePressed)
                return;

            if (CanOpenPauseMenu())
                OpenPauseMenu();
            return;
        }

        if (IsKeybindsView(mode) && listeningKeybindIndex >= 0)
        {
            HandleKeybindListening(keyboard);
            return;
        }

        if (escapePressed)
        {
            HandleEscapeWhileOpen();
            return;
        }

        HandleMenuNavigation(keyboard, gamepad);
    }

    bool CanOpenPauseMenu()
    {
        if (UIState.IsAnyModalOpen || UIState.IsCutsceneOrDialogActive)
            return false;

        if (Time.frameCount == UIState.LastModalClosedFrame ||
            Time.frameCount == MetroidvaniaMapHUD.LastExpandedMapClosedFrame ||
            MetroidvaniaMapHUD.IsExpandedMapOpen)
            return false;

        if (InputLock.IsLocked || Boss.IsAnyBossEmerging)
            return false;

        return true;
    }

    void OpenPauseMenu()
    {
        UILayoutUtility.EnsureEventSystem();
        GameSettings.EnsureLoaded();
        GameKeybinds.EnsureLoaded();

        mode = ViewMode.Pause;
        pauseSelectedIndex = 0;
        listeningKeybindIndex = -1;

        if (pauseAreaSubtitle != null)
            pauseAreaSubtitle.text = MetroidvaniaMapHUD.FormatSceneDisplayName(SceneManager.GetActiveScene().name);

        UIState.IsPauseMenuOpen = true;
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
        ShowRoot(true);
        ShowOnlyPanel(pausePanel);
        RefreshLocalizedTexts();
        RefreshSelectionVisuals();
    }

    public void ClosePauseMenu()
    {
        if (mode == ViewMode.None)
            return;

        if (mode == ViewMode.SettingsFromMainMenu || mode == ViewMode.KeybindsFromMainMenu)
        {
            CloseMainMenuSettings();
            return;
        }

        listeningKeybindIndex = -1;
        mode = ViewMode.None;
        UIState.IsPauseMenuOpen = false;
        ReleaseLocks();
        HideImmediate();
        HealthHUDController.Instance?.UpdateModalVisibility();
    }

    void ShowSettingsFromMainMenu(Action onClosed)
    {
        if (mode != ViewMode.None)
            return;

        UILayoutUtility.EnsureEventSystem();
        GameSettings.EnsureLoaded();
        GameKeybinds.EnsureLoaded();
        mainMenuClosedCallback = onClosed;
        mode = ViewMode.SettingsFromMainMenu;
        settingsSelectedIndex = 0;
        listeningKeybindIndex = -1;

        RefreshSettingsTexts();
        RefreshLocalizedTexts();
        ShowRoot(true);
        ShowOnlyPanel(settingsPanel);
        RefreshSelectionVisuals();
    }

    void CloseMainMenuSettings()
    {
        listeningKeybindIndex = -1;
        mode = ViewMode.None;
        HideImmediate();
        Action callback = mainMenuClosedCallback;
        mainMenuClosedCallback = null;
        callback?.Invoke();
    }

    void OpenSettingsFromPause()
    {
        mode = ViewMode.SettingsFromPause;
        settingsSelectedIndex = 0;
        RefreshSettingsTexts();
        RefreshLocalizedTexts();
        ShowOnlyPanel(settingsPanel);
        RefreshSelectionVisuals();
    }

    void OpenKeybindsFromSettings()
    {
        mode = mode == ViewMode.SettingsFromMainMenu
            ? ViewMode.KeybindsFromMainMenu
            : ViewMode.KeybindsFromPause;
        keybindSelectedIndex = 0;
        listeningKeybindIndex = -1;
        SetKeybindStatus("Click or press Enter on an action to rebind (ESC cancels)");
        RefreshKeybindTexts();
        ShowOnlyPanel(keybindsPanel);
        RefreshSelectionVisuals();
    }

    void ReturnToSettingsFromKeybinds()
    {
        listeningKeybindIndex = -1;
        mode = mode == ViewMode.KeybindsFromMainMenu
            ? ViewMode.SettingsFromMainMenu
            : ViewMode.SettingsFromPause;
        RefreshSettingsTexts();
        ShowOnlyPanel(settingsPanel);
        RefreshSelectionVisuals();
    }

    void ReturnToPauseFromSettings()
    {
        mode = ViewMode.Pause;
        ShowOnlyPanel(pausePanel);
        RefreshSelectionVisuals();
    }

    void ShowOnlyPanel(GameObject activePanel)
    {
        if (pausePanel != null)
            pausePanel.SetActive(activePanel == pausePanel);
        if (settingsPanel != null)
            settingsPanel.SetActive(activePanel == settingsPanel);
        if (keybindsPanel != null)
            keybindsPanel.SetActive(activePanel == keybindsPanel);
    }

    void HandleEscapeWhileOpen()
    {
        switch (mode)
        {
            case ViewMode.Pause:
                ClosePauseMenu();
                break;
            case ViewMode.SettingsFromPause:
                ReturnToPauseFromSettings();
                break;
            case ViewMode.SettingsFromMainMenu:
                CloseMainMenuSettings();
                break;
            case ViewMode.KeybindsFromPause:
            case ViewMode.KeybindsFromMainMenu:
                ReturnToSettingsFromKeybinds();
                break;
        }
    }

    void HandleKeybindListening(Keyboard keyboard)
    {
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            listeningKeybindIndex = -1;
            SetKeybindStatus("Rebind cancelled.");
            RefreshKeybindTexts();
            RefreshSelectionVisuals();
            return;
        }

        if (GameKeybinds.TryCapturePressedKey(out Key capturedKey))
        {
            GameAction targetAction = GameKeybinds.GetActionAt(listeningKeybindIndex);
            GameKeybinds.Rebind(targetAction, capturedKey, out GameAction? swappedWith);
            listeningKeybindIndex = -1;

            if (swappedWith.HasValue)
            {
                SetKeybindStatus(
                    $"Bound {GameKeybinds.GetActionLabel(targetAction)} to [{GameKeybinds.FormatKeyName(capturedKey)}] " +
                    $"(swapped with {GameKeybinds.GetActionLabel(swappedWith.Value)}).");
            }
            else
            {
                SetKeybindStatus(
                    $"Bound {GameKeybinds.GetActionLabel(targetAction)} to [{GameKeybinds.FormatKeyName(capturedKey)}].");
            }

            RefreshKeybindTexts();
            RefreshSelectionVisuals();
        }
    }

    void HandleMenuNavigation(Keyboard keyboard, Gamepad gamepad)
    {
        bool up = (keyboard != null && (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)) ||
            (gamepad != null && gamepad.dpad.up.wasPressedThisFrame);
        bool down = (keyboard != null && (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)) ||
            (gamepad != null && gamepad.dpad.down.wasPressedThisFrame);
        bool left = (keyboard != null && (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)) ||
            (gamepad != null && gamepad.dpad.left.wasPressedThisFrame);
        bool right = (keyboard != null && (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)) ||
            (gamepad != null && gamepad.dpad.right.wasPressedThisFrame);
        bool submit = (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)) ||
            (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame);

        if (mode == ViewMode.Pause)
        {
            if (up)
            {
                pauseSelectedIndex = Mathf.Max(0, pauseSelectedIndex - 1);
                RefreshSelectionVisuals();
            }
            else if (down)
            {
                pauseSelectedIndex = Mathf.Min(pauseRowBackgrounds.Count - 1, pauseSelectedIndex + 1);
                RefreshSelectionVisuals();
            }
            else if (submit)
            {
                ExecutePauseOption(pauseSelectedIndex);
            }
            return;
        }

        if (IsSettingsView(mode))
        {
            if (up)
            {
                settingsSelectedIndex = Mathf.Max(0, settingsSelectedIndex - 1);
                RefreshSelectionVisuals();
            }
            else if (down)
            {
                settingsSelectedIndex = Mathf.Min(settingsRowBackgrounds.Count - 1, settingsSelectedIndex + 1);
                RefreshSelectionVisuals();
            }
            else if (left)
            {
                AdjustSettingRow(settingsSelectedIndex, -1);
            }
            else if (right || submit)
            {
                AdjustSettingRow(settingsSelectedIndex, 1);
            }
            return;
        }

        if (IsKeybindsView(mode))
        {
            if (up || down || left || right)
            {
                MoveKeybindSelection(up, down, left, right);
                RefreshSelectionVisuals();
            }
            else if (submit)
            {
                ExecuteKeybindRow(keybindSelectedIndex);
            }
        }
    }

    void MoveKeybindSelection(bool up, bool down, bool left, bool right)
    {
        if (left)
        {
            if (keybindSelectedIndex >= 6 && keybindSelectedIndex <= 10)
                keybindSelectedIndex -= 6;
            else if (keybindSelectedIndex == KeybindBackIndex)
                keybindSelectedIndex = KeybindResetIndex;
        }
        else if (right)
        {
            if (keybindSelectedIndex >= 0 && keybindSelectedIndex <= 4)
                keybindSelectedIndex += 6;
            else if (keybindSelectedIndex == 5)
                keybindSelectedIndex = 10;
            else if (keybindSelectedIndex == KeybindResetIndex)
                keybindSelectedIndex = KeybindBackIndex;
        }
        else if (up)
        {
            if (keybindSelectedIndex == KeybindResetIndex)
                keybindSelectedIndex = 5;
            else if (keybindSelectedIndex == KeybindBackIndex)
                keybindSelectedIndex = 10;
            else if (keybindSelectedIndex == 6)
                keybindSelectedIndex = 6;
            else if (keybindSelectedIndex > 0)
                keybindSelectedIndex--;
        }
        else if (down)
        {
            if (keybindSelectedIndex == 5)
                keybindSelectedIndex = KeybindResetIndex;
            else if (keybindSelectedIndex == 10)
                keybindSelectedIndex = KeybindBackIndex;
            else if (keybindSelectedIndex < 5 || (keybindSelectedIndex >= 6 && keybindSelectedIndex < 10))
                keybindSelectedIndex++;
        }
    }

    internal void OnRowHovered(ViewMode group, int index)
    {
        if (isTransitioning || mode == ViewMode.None || listeningKeybindIndex >= 0)
            return;

        if (group == ViewMode.Pause)
            pauseSelectedIndex = Mathf.Clamp(index, 0, pauseRowBackgrounds.Count - 1);
        else if (group == ViewMode.SettingsFromPause)
            settingsSelectedIndex = Mathf.Clamp(index, 0, settingsRowBackgrounds.Count - 1);
        else if (group == ViewMode.KeybindsFromPause)
            keybindSelectedIndex = Mathf.Clamp(index, 0, keybindRowBackgrounds.Count - 1);

        RefreshSelectionVisuals();
    }

    internal void OnRowClicked(ViewMode group, int index)
    {
        if (isTransitioning || mode == ViewMode.None || listeningKeybindIndex >= 0)
            return;

        if (group == ViewMode.Pause)
        {
            pauseSelectedIndex = Mathf.Clamp(index, 0, pauseRowBackgrounds.Count - 1);
            RefreshSelectionVisuals();
            ExecutePauseOption(pauseSelectedIndex);
        }
        else if (group == ViewMode.SettingsFromPause)
        {
            settingsSelectedIndex = Mathf.Clamp(index, 0, settingsRowBackgrounds.Count - 1);
            RefreshSelectionVisuals();
            AdjustSettingRow(settingsSelectedIndex, 1);
        }
        else if (group == ViewMode.KeybindsFromPause)
        {
            keybindSelectedIndex = Mathf.Clamp(index, 0, keybindRowBackgrounds.Count - 1);
            RefreshSelectionVisuals();
            ExecuteKeybindRow(keybindSelectedIndex);
        }
    }

    void ExecutePauseOption(int index)
    {
        switch (index)
        {
            case 0:
                ClosePauseMenu();
                break;
            case 1:
                OpenSettingsFromPause();
                break;
            case 2:
                ExitToMainMenu();
                break;
        }
    }

    void AdjustSettingRow(int index, int delta)
    {
        switch (index)
        {
            case 0:
                GameSettings.SetMasterVolume(Mathf.Round((GameSettings.MasterVolume + delta * 0.1f) * 10f) / 10f);
                RefreshSettingsTexts();
                break;
            case 1:
                GameSettings.SetFullscreen(!GameSettings.Fullscreen);
                RefreshSettingsTexts();
                break;
            case 2:
                GameSettings.SetVSync(!GameSettings.VSync);
                RefreshSettingsTexts();
                break;
            case 3:
                GameSettings.SetShowMinimap(!GameSettings.ShowMinimap);
                RefreshSettingsTexts();
                break;
            case 4:
                GameSettings.SetLanguage((GameSettings.Language + delta + 3) % 3);
                RefreshSettingsTexts();
                RefreshLocalizedTexts();
                break;
            case 5:
                OpenKeybindsFromSettings();
                break;
            case 6:
                GameSettings.ResetDefaults();
                RefreshSettingsTexts();
                RefreshLocalizedTexts();
                break;
            case 7:
                if (mode == ViewMode.SettingsFromPause)
                    ReturnToPauseFromSettings();
                else if (mode == ViewMode.SettingsFromMainMenu)
                    CloseMainMenuSettings();
                break;
        }
    }

    void ExecuteKeybindRow(int index)
    {
        if (index >= 0 && index < GameKeybinds.ActionCount)
        {
            listeningKeybindIndex = index;
            GameAction action = GameKeybinds.GetActionAt(index);
            SetKeybindStatus($"Press new key for {GameKeybinds.GetActionLabel(action)}... (ESC to cancel)");
            RefreshKeybindTexts();
            RefreshSelectionVisuals();
            return;
        }

        if (index == KeybindResetIndex)
        {
            GameKeybinds.ResetDefaults();
            SetKeybindStatus("Key bindings reset to defaults.");
            RefreshKeybindTexts();
            RefreshSelectionVisuals();
        }
        else if (index == KeybindBackIndex)
        {
            ReturnToSettingsFromKeybinds();
        }
    }

    void ExitToMainMenu()
    {
        if (isTransitioning)
            return;

        isTransitioning = true;
        StartCoroutine(ExitToMainMenuRoutine());
    }

    IEnumerator ExitToMainMenuRoutine()
    {
        yield return ScreenFader.Instance.FadeOut(0.4f);

        mode = ViewMode.None;
        listeningKeybindIndex = -1;
        HideImmediate();
        UIState.ForceClearAll();
        InputLock.ForceClear();
        holdsPause = false;
        holdsInputLock = false;

        GameSession.NewRun();

        foreach (CharMovement player in FindObjectsByType<CharMovement>())
            Destroy(player.gameObject);
        foreach (HealthHUDController hud in FindObjectsByType<HealthHUDController>())
            Destroy(hud.gameObject);
        foreach (BackpackUIController backpack in FindObjectsByType<BackpackUIController>())
            Destroy(backpack.gameObject);
        foreach (RespawnScreenController respawn in FindObjectsByType<RespawnScreenController>())
            Destroy(respawn.gameObject);

        AsyncOperation op = SceneManager.LoadSceneAsync(GameSession.MainMenuSceneName, LoadSceneMode.Single);
        if (op != null)
        {
            while (!op.isDone)
                yield return null;
        }

        isTransitioning = false;
    }

    public void CloseForEnding()
    {
        mode = ViewMode.None;
        listeningKeybindIndex = -1;
        mainMenuClosedCallback = null;
        UIState.IsPauseMenuOpen = false;
        ReleaseLocks();
        HideImmediate();
    }

    void ForceCloseImmediate()
    {
        mode = ViewMode.None;
        listeningKeybindIndex = -1;
        mainMenuClosedCallback = null;
        UIState.IsPauseMenuOpen = false;
        ReleaseLocks();
        HideImmediate();
    }

    void ShowRoot(bool show)
    {
        if (rootGroup == null)
            return;

        rootGroup.alpha = show ? 1f : 0f;
        rootGroup.blocksRaycasts = show;
        rootGroup.interactable = show;
    }

    void HideImmediate()
    {
        ShowRoot(false);
        if (pausePanel != null)
            pausePanel.SetActive(false);
        if (settingsPanel != null)
            settingsPanel.SetActive(false);
        if (keybindsPanel != null)
            keybindsPanel.SetActive(false);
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

    void RefreshSettingsTexts()
    {
        if (volumeValueText != null)
            volumeValueText.text = $"<  {Mathf.RoundToInt(GameSettings.MasterVolume * 100f)}%  >";
        if (fullscreenValueText != null)
            fullscreenValueText.text = GameSettings.Fullscreen ? "ON" : "OFF";
        if (vsyncValueText != null)
            vsyncValueText.text = GameSettings.VSync ? "ON" : "OFF";
        if (minimapValueText != null)
            minimapValueText.text = GameSettings.ShowMinimap ? "ON" : "OFF";
        if (languageValueText != null)
            languageValueText.text = $"<  {GameLocalization.Get(GameSettings.Language == 0 ? "language_english" : GameSettings.Language == 1 ? "language_indonesia" : "language_jawa")}  >";
    }

    void RefreshLocalizedTexts()
    {
        if (pauseTitle != null) pauseTitle.text = GameLocalization.Get("paused");
        if (settingsTitle != null) settingsTitle.text = GameLocalization.Get("settings_title");
        if (keybindsTitle != null) keybindsTitle.text = GameLocalization.Get("keybind_title");
        SetLabel(pauseRowLabels, 0, "continue");
        SetLabel(pauseRowLabels, 1, "settings");
        SetLabel(pauseRowLabels, 2, "exit");
        SetLabel(settingsRowLabels, 0, "master_volume");
        SetLabel(settingsRowLabels, 1, "fullscreen");
        SetLabel(settingsRowLabels, 2, "vsync");
        SetLabel(settingsRowLabels, 3, "minimap");
        SetLabel(settingsRowLabels, 4, "language");
        SetLabel(settingsRowLabels, 5, "key_bindings");
        SetLabel(settingsRowLabels, 6, "reset");
        SetLabel(settingsRowLabels, 7, "back");
        SetLabel(keybindRowLabels, KeybindResetIndex, "reset");
        SetLabel(keybindRowLabels, KeybindBackIndex, "back");
    }

    static void SetLabel(List<TMP_Text> labels, int index, string key)
    {
        if (index >= 0 && index < labels.Count && labels[index] != null)
            labels[index].text = GameLocalization.Get(key);
    }

    void RefreshKeybindTexts()
    {
        for (int i = 0; i < keybindValueTexts.Count; i++)
        {
            TMP_Text txt = keybindValueTexts[i];
            if (txt == null)
                continue;

            if (i == listeningKeybindIndex)
            {
                txt.text = "[ ... ]";
                txt.color = new Color(1f, 0.85f, 0.35f);
            }
            else
            {
                GameAction action = GameKeybinds.GetActionAt(i);
                txt.text = $"[{GameKeybinds.GetDisplayName(action)}]";
                txt.color = new Color(0.96f, 0.91f, 0.66f);
            }
        }
    }

    void SetKeybindStatus(string status)
    {
        if (keybindStatusText != null)
            keybindStatusText.text = status;
    }

    void RefreshSelectionVisuals()
    {
        GameSessionConfig cfg = GameSession.Config;
        Sprite normalSpr = cfg != null ? cfg.menuButtonNormalSprite : null;
        Sprite selectedSpr = cfg != null ? cfg.menuButtonSelectedSprite : null;

        for (int i = 0; i < pauseRowBackgrounds.Count; i++)
            ApplyRowStyle(pauseRowBackgrounds[i], pauseRowLabels[i], i == pauseSelectedIndex, false, normalSpr, selectedSpr);

        for (int i = 0; i < settingsRowBackgrounds.Count; i++)
            ApplyRowStyle(settingsRowBackgrounds[i], settingsRowLabels[i], i == settingsSelectedIndex, false, normalSpr, selectedSpr);

        for (int i = 0; i < keybindRowBackgrounds.Count; i++)
            ApplyRowStyle(keybindRowBackgrounds[i], keybindRowLabels[i], i == keybindSelectedIndex, i == listeningKeybindIndex, normalSpr, selectedSpr);
    }

    static void ApplyRowStyle(Image bg, TMP_Text label, bool selected, bool listening, Sprite normalSpr, Sprite selectedSpr)
    {
        if (bg != null)
        {
            if (normalSpr != null && selectedSpr != null)
            {
                bg.sprite = (selected || listening) ? selectedSpr : normalSpr;
                bg.type = Image.Type.Sliced;
                bg.color = listening
                    ? new Color(1f, 0.86f, 0.45f, 0.98f)
                    : selected
                        ? new Color(0.88f, 0.96f, 1f, 0.95f)
                        : new Color(0.55f, 0.68f, 0.78f, 0.75f);
            }
            else
            {
                bg.color = listening
                    ? new Color(0.48f, 0.36f, 0.14f, 0.96f)
                    : selected
                        ? new Color(0.16f, 0.42f, 0.56f, 0.96f)
                        : new Color(0.08f, 0.14f, 0.20f, 0.88f);
            }
        }

        if (label != null)
            label.color = (selected || listening) ? new Color(0.96f, 0.99f, 1f) : new Color(0.76f, 0.86f, 0.92f);
    }

    static bool IsSettingsView(ViewMode m) => m == ViewMode.SettingsFromPause || m == ViewMode.SettingsFromMainMenu;
    static bool IsKeybindsView(ViewMode m) => m == ViewMode.KeybindsFromPause || m == ViewMode.KeybindsFromMainMenu;

    void BuildUI()
    {
        rootCanvas = gameObject.AddComponent<Canvas>();
        UILayoutUtility.ConfigureCanvas(rootCanvas, 95);
        rootGroup = gameObject.AddComponent<CanvasGroup>();

        GameSessionConfig cfg = GameSession.Config;
        TMP_FontAsset headingFont = cfg != null ? cfg.headingFont : null;
        TMP_FontAsset bodyFont = cfg != null ? cfg.bodyFont : headingFont;
        Sprite panelSprite = cfg != null ? cfg.menuPanelSprite : null;
        Sprite dividerSprite = cfg != null ? cfg.menuDividerSprite : null;

        GameObject dimObj = CreateRect("DimOverlay", transform, out RectTransform dimRt);
        UILayoutUtility.StretchFullScreen(dimRt);
        Image dimImg = dimObj.AddComponent<Image>();
        dimImg.color = new Color(0.02f, 0.04f, 0.07f, 0.74f);

        // 1) Pause Panel
        pausePanel = CreatePanelFrame("PausePanel", transform, 440f, 400f, panelSprite);
        pauseTitle = CreateText("PauseTitle", pausePanel.transform, new Vector2(0f, 146f), new Vector2(360f, 44f),
            "PAUSED", 30f, headingFont, new Color(0.86f, 0.96f, 1f), TextAlignmentOptions.Center);
        pauseAreaSubtitle = CreateText("PauseSubtitle", pausePanel.transform, new Vector2(0f, 110f), new Vector2(360f, 26f),
            "", 16f, bodyFont, new Color(0.58f, 0.80f, 0.90f), TextAlignmentOptions.Center);
        CreateDivider(pausePanel.transform, 84f, 320f, dividerSprite);

        CreateMenuRow(pausePanel.transform, ViewMode.Pause, 0, "Continue", Vector2.up * 20f, 340f, 54f, headingFont, out _);
        CreateMenuRow(pausePanel.transform, ViewMode.Pause, 1, "Setting", Vector2.up * -48f, 340f, 54f, headingFont, out _);
        CreateMenuRow(pausePanel.transform, ViewMode.Pause, 2, "Exit to Main Menu", Vector2.up * -116f, 340f, 54f, headingFont, out _);

        // 2) Settings Panel
        settingsPanel = CreatePanelFrame("SettingsPanel", transform, 560f, 620f, panelSprite);
        settingsTitle = CreateText("SettingsTitle", settingsPanel.transform, new Vector2(0f, 264f), new Vector2(460f, 44f),
            "SETTINGS", 30f, headingFont, new Color(0.86f, 0.96f, 1f), TextAlignmentOptions.Center);
        CreateDivider(settingsPanel.transform, 228f, 420f, dividerSprite);

        volumeValueText = CreateSettingRow(settingsPanel.transform, 0, "Master Volume", 126f, headingFont, bodyFont, true);
        fullscreenValueText = CreateSettingRow(settingsPanel.transform, 1, "Fullscreen", 70f, headingFont, bodyFont, false);
        vsyncValueText = CreateSettingRow(settingsPanel.transform, 2, "VSync", 14f, headingFont, bodyFont, false);
        minimapValueText = CreateSettingRow(settingsPanel.transform, 3, "Corner Minimap", -42f, headingFont, bodyFont, false);
        languageValueText = CreateSettingRow(settingsPanel.transform, 4, "Language", -98f, headingFont, bodyFont, false);
        CreateMenuRow(settingsPanel.transform, ViewMode.SettingsFromPause, 5, "Key Bindings", new Vector2(0f, -154f), 460f, 46f, headingFont, out _);
        CreateMenuRow(settingsPanel.transform, ViewMode.SettingsFromPause, 6, "Reset to Defaults", new Vector2(0f, -210f), 460f, 42f, bodyFont, out _);
        CreateMenuRow(settingsPanel.transform, ViewMode.SettingsFromPause, 7, "Back", new Vector2(0f, -266f), 260f, 46f, headingFont, out _);

        // 3) Key Bindings Panel
        keybindsPanel = CreatePanelFrame("KeybindsPanel", transform, 740f, 540f, panelSprite);
        keybindsTitle = CreateText("KeybindsTitle", keybindsPanel.transform, new Vector2(0f, 224f), new Vector2(560f, 42f),
            "KEY BINDINGS", 28f, headingFont, new Color(0.86f, 0.96f, 1f), TextAlignmentOptions.Center);
        CreateDivider(keybindsPanel.transform, 192f, 560f, dividerSprite);
        keybindStatusText = CreateText("KeybindStatus", keybindsPanel.transform, new Vector2(0f, 166f), new Vector2(660f, 28f),
            "Click or press Enter on an action to rebind (ESC cancels)", 15f, bodyFont,
            new Color(0.76f, 0.92f, 0.98f), TextAlignmentOptions.Center);

        for (int i = 0; i < GameKeybinds.ActionCount; i++)
        {
            bool rightColumn = i >= 6;
            int rowInCol = rightColumn ? i - 6 : i;
            float colX = rightColumn ? 168f : -168f;
            float rowY = 116f - rowInCol * 48f;
            GameAction action = GameKeybinds.GetActionAt(i);
            TMP_Text valText = CreateKeybindRow(
                keybindsPanel.transform,
                i,
                GameKeybinds.GetActionLabel(action),
                new Vector2(colX, rowY),
                headingFont,
                bodyFont);
            keybindValueTexts.Add(valText);
        }

        CreateMenuRow(keybindsPanel.transform, ViewMode.KeybindsFromPause, KeybindResetIndex, "Reset Keys", new Vector2(-150f, -206f), 240f, 46f, bodyFont, out _);
        CreateMenuRow(keybindsPanel.transform, ViewMode.KeybindsFromPause, KeybindBackIndex, "Back", new Vector2(150f, -206f), 240f, 46f, headingFont, out _);
    }

    GameObject CreatePanelFrame(string objName, Transform parent, float w, float h, Sprite panelSprite)
    {
        GameObject panel = CreateRect(objName, parent, out RectTransform rt);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(w, h);

        Image img = panel.AddComponent<Image>();
        if (panelSprite != null)
        {
            img.sprite = panelSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.14f, 0.20f, 0.28f, 0.97f);
        }
        else
        {
            img.color = new Color(0.05f, 0.09f, 0.14f, 0.96f);
        }
        return panel;
    }

    void CreateDivider(Transform parent, float y, float width, Sprite dividerSprite)
    {
        GameObject div = CreateRect("Divider", parent, out RectTransform rt);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(width, 10f);

        Image img = div.AddComponent<Image>();
        if (dividerSprite != null)
            img.sprite = dividerSprite;
        img.color = new Color(0.65f, 0.88f, 0.96f, 0.75f);
    }

    void CreateMenuRow(
        Transform parent,
        ViewMode group,
        int index,
        string labelText,
        Vector2 pos,
        float width,
        float height,
        TMP_FontAsset font,
        out RectTransform rowRt)
    {
        GameObject row = CreateRect($"Row_{labelText}", parent, out rowRt);
        rowRt.anchorMin = new Vector2(0.5f, 0.5f);
        rowRt.anchorMax = new Vector2(0.5f, 0.5f);
        rowRt.pivot = new Vector2(0.5f, 0.5f);
        rowRt.anchoredPosition = pos;
        rowRt.sizeDelta = new Vector2(width, height);

        Image bg = row.AddComponent<Image>();
        UIButtonRow handler = row.AddComponent<UIButtonRow>();
        handler.Bind(this, group, index);

        TMP_Text text = CreateText("Label", row.transform, Vector2.zero, new Vector2(width - 24f, height),
            labelText, 20f, font, Color.white, TextAlignmentOptions.Center);

        if (group == ViewMode.Pause)
        {
            pauseRowBackgrounds.Add(bg);
            pauseRowLabels.Add(text);
        }
        else if (group == ViewMode.SettingsFromPause)
        {
            settingsRowBackgrounds.Add(bg);
            settingsRowLabels.Add(text);
        }
        else
        {
            keybindRowBackgrounds.Add(bg);
            keybindRowLabels.Add(text);
        }
    }

    TMP_Text CreateSettingRow(
        Transform parent,
        int index,
        string labelText,
        float y,
        TMP_FontAsset labelFont,
        TMP_FontAsset valueFont,
        bool addStepButtons)
    {
        CreateMenuRow(parent, ViewMode.SettingsFromPause, index, labelText, new Vector2(0f, y), 460f, 46f, labelFont, out RectTransform rowRt);
        TMP_Text mainLabel = settingsRowLabels[settingsRowLabels.Count - 1];
        mainLabel.alignment = TextAlignmentOptions.Left;
        mainLabel.fontSize = 18f;
        mainLabel.rectTransform.anchoredPosition = new Vector2(-10f, 0f);
        mainLabel.rectTransform.sizeDelta = new Vector2(410f, 46f);

        TMP_Text valText = CreateText("Value", rowRt, new Vector2(130f, 0f), new Vector2(150f, 40f),
            "", 18f, valueFont, new Color(0.96f, 0.91f, 0.66f), TextAlignmentOptions.Center);

        if (addStepButtons)
        {
            CreateStepHitbox("StepDown", rowRt, new Vector2(72f, 0f), () => AdjustSettingRow(index, -1));
            CreateStepHitbox("StepUp", rowRt, new Vector2(188f, 0f), () => AdjustSettingRow(index, 1));
        }

        return valText;
    }

    TMP_Text CreateKeybindRow(
        Transform parent,
        int index,
        string labelText,
        Vector2 pos,
        TMP_FontAsset labelFont,
        TMP_FontAsset valueFont)
    {
        const float rowWidth = 314f;
        const float rowHeight = 42f;
        CreateMenuRow(parent, ViewMode.KeybindsFromPause, index, labelText, pos, rowWidth, rowHeight, labelFont, out RectTransform rowRt);

        TMP_Text mainLabel = keybindRowLabels[keybindRowLabels.Count - 1];
        mainLabel.alignment = TextAlignmentOptions.Left;
        mainLabel.fontSize = 15f;
        mainLabel.rectTransform.anchoredPosition = new Vector2(-42f, 0f);
        mainLabel.rectTransform.sizeDelta = new Vector2(196f, rowHeight);

        return CreateText("KeyValue", rowRt, new Vector2(96f, 0f), new Vector2(104f, rowHeight),
            "", 15f, valueFont, new Color(0.96f, 0.91f, 0.66f), TextAlignmentOptions.Center);
    }

    static void CreateStepHitbox(string name, Transform parent, Vector2 offset, Action onClick)
    {
        GameObject hit = CreateRect(name, parent, out RectTransform rt);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = offset;
        rt.sizeDelta = new Vector2(42f, 42f);

        Image img = hit.AddComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0f);
        Button btn = hit.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() => onClick?.Invoke());
    }

    static GameObject CreateRect(string name, Transform parent, out RectTransform rt)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        rt = go.AddComponent<RectTransform>();
        return go;
    }

    static TMP_Text CreateText(
        string name,
        Transform parent,
        Vector2 anchoredPos,
        Vector2 size,
        string content,
        float fontSize,
        TMP_FontAsset font,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject go = CreateRect(name, parent, out RectTransform rt);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null)
            tmp.font = font;
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }
}
