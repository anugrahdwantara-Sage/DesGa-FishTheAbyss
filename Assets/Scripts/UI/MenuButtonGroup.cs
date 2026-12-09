using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Shared controller for vertical button lists where each button switches between
/// separate Normal and Selected images (each with its own JSON RectTransform bounds).
/// Navigation: Up/Down (W/S, arrow keys, D-pad, left stick), Submit (Enter, Space, Gamepad South, click).
/// No wrap-around.
/// </summary>
public class MenuButtonGroup : MonoBehaviour
{
    [Serializable]
    public class ButtonEntry
    {
        public GameObject normalObject;
        public GameObject selectedObject;
        public MenuButtonItem pointerHandler;
        public UnityEvent onSubmit;
    }

    [SerializeField] List<ButtonEntry> entries = new List<ButtonEntry>();
    [SerializeField] int defaultIndex;
    [SerializeField] float repeatInitialDelay = 0.35f;
    [SerializeField] float repeatInterval = 0.14f;
    [SerializeField] InputActionAsset inputActions;

    public int SelectedIndex { get; private set; }
    public bool Interactable { get; private set; } = true;

    public event Action<int> OnSubmitted;

    InputAction navigateAction;
    InputAction submitAction;
    InputActionAsset runtimeAsset;
    bool ownsActions;
    int heldDirection;
    float nextRepeatTime;

    public void ConfigureEntries(List<ButtonEntry> newEntries, int initialIndex = 0)
    {
        entries = newEntries ?? new List<ButtonEntry>();
        defaultIndex = Mathf.Clamp(initialIndex, 0, Mathf.Max(0, entries.Count - 1));
        BindPointerHandlers();
        SelectIndex(defaultIndex);
    }

    void Awake()
    {
        BindPointerHandlers();
        SetupActions();
        SelectIndex(defaultIndex);
    }

    void OnEnable()
    {
        EnableActions(true);
    }

    void OnDisable()
    {
        EnableActions(false);
        heldDirection = 0;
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
                navigateAction = uiMap.FindAction("Navigate", false);
                submitAction = uiMap.FindAction("Submit", false);
                ownsActions = true;
                return;
            }
            Destroy(runtimeAsset);
            runtimeAsset = null;
        }

        // Fallback if no InputActionAsset is assigned
        navigateAction = new InputAction("MenuNavigate", InputActionType.Value);
        navigateAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/s")
            .With("Down", "<Keyboard>/downArrow");
        navigateAction.AddBinding("<Gamepad>/dpad");
        navigateAction.AddBinding("<Gamepad>/leftStick");

        submitAction = new InputAction("MenuSubmit", InputActionType.Button);
        submitAction.AddBinding("<Keyboard>/enter");
        submitAction.AddBinding("<Keyboard>/space");
        submitAction.AddBinding("<Gamepad>/buttonSouth");
        ownsActions = false;
    }

    void EnableActions(bool enable)
    {
        if (enable)
        {
            navigateAction?.Enable();
            submitAction?.Enable();
        }
        else
        {
            navigateAction?.Disable();
            submitAction?.Disable();
        }
    }

    void OnDestroy()
    {
        if (runtimeAsset != null)
            Destroy(runtimeAsset);

        if (!ownsActions)
        {
            navigateAction?.Dispose();
            submitAction?.Dispose();
        }
    }

    void BindPointerHandlers()
    {
        for (int i = 0; i < entries.Count; i++)
        {
            ButtonEntry entry = entries[i];
            if (entry?.pointerHandler != null)
                entry.pointerHandler.Bind(this, i);
        }
    }

    public void SetInteractable(bool interactable)
    {
        Interactable = interactable;
        if (!interactable)
            heldDirection = 0;
    }

    public void ResetSelection()
    {
        SelectIndex(defaultIndex);
    }

    public void SelectIndex(int index)
    {
        if (entries.Count == 0)
        {
            SelectedIndex = 0;
            return;
        }

        SelectedIndex = Mathf.Clamp(index, 0, entries.Count - 1);
        for (int i = 0; i < entries.Count; i++)
        {
            bool selected = i == SelectedIndex;
            if (entries[i].normalObject != null)
                entries[i].normalObject.SetActive(!selected);
            if (entries[i].selectedObject != null)
                entries[i].selectedObject.SetActive(selected);
        }
    }

    internal void HandlePointerEnter(int index)
    {
        if (!Interactable)
            return;

        SelectIndex(index);
    }

    internal void HandlePointerClick(int index)
    {
        if (!Interactable)
            return;

        SelectIndex(index);
        SubmitCurrent();
    }

    void Update()
    {
        if (!Interactable || entries.Count == 0)
            return;

        float navY = navigateAction != null ? navigateAction.ReadValue<Vector2>().y : 0f;
        int dir = navY > 0.5f ? -1 : navY < -0.5f ? 1 : 0;

        if (dir != 0)
        {
            if (dir != heldDirection)
            {
                heldDirection = dir;
                MoveSelection(dir);
                nextRepeatTime = Time.unscaledTime + repeatInitialDelay;
            }
            else if (Time.unscaledTime >= nextRepeatTime)
            {
                MoveSelection(dir);
                nextRepeatTime = Time.unscaledTime + repeatInterval;
            }
        }
        else
        {
            heldDirection = 0;
        }

        if (submitAction != null && submitAction.WasPressedThisFrame())
            SubmitCurrent();
    }

    void MoveSelection(int delta)
    {
        int next = Mathf.Clamp(SelectedIndex + delta, 0, entries.Count - 1);
        if (next != SelectedIndex)
            SelectIndex(next);
    }

    public void SubmitCurrent()
    {
        if (!Interactable || SelectedIndex < 0 || SelectedIndex >= entries.Count)
            return;

        entries[SelectedIndex].onSubmit?.Invoke();
        OnSubmitted?.Invoke(SelectedIndex);
    }
}
