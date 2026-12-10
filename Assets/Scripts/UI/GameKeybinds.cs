using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public enum GameAction
{
    MoveLeft = 0,
    MoveRight = 1,
    SwimUp = 2,
    SwimDown = 3,
    Jump = 4,
    Attack = 5,
    Dash = 6,
    Fish = 7,
    Interact = 8,
    Map = 9,
    Backpack = 10
}

/// <summary>
/// Central rebindable keyboard keybindings with PlayerPrefs persistence,
/// conflict swapping, and secondary arrow/shift fallbacks when unbound elsewhere.
/// </summary>
public static class GameKeybinds
{
    struct ActionInfo
    {
        public GameAction action;
        public string label;
        public Key defaultKey;
    }

    const string PrefPrefix = "FTAbyss_Keybind_";

    static readonly ActionInfo[] ActionTable =
    {
        new ActionInfo { action = GameAction.MoveLeft, label = "Move Left", defaultKey = Key.A },
        new ActionInfo { action = GameAction.MoveRight, label = "Move Right", defaultKey = Key.D },
        new ActionInfo { action = GameAction.SwimUp, label = "Swim Up", defaultKey = Key.W },
        new ActionInfo { action = GameAction.SwimDown, label = "Swim Down", defaultKey = Key.S },
        new ActionInfo { action = GameAction.Jump, label = "Jump", defaultKey = Key.J },
        new ActionInfo { action = GameAction.Attack, label = "Attack", defaultKey = Key.K },
        new ActionInfo { action = GameAction.Dash, label = "Dash", defaultKey = Key.L },
        new ActionInfo { action = GameAction.Fish, label = "Fish", defaultKey = Key.F },
        new ActionInfo { action = GameAction.Interact, label = "Interact", defaultKey = Key.E },
        new ActionInfo { action = GameAction.Map, label = "World Map", defaultKey = Key.M },
        new ActionInfo { action = GameAction.Backpack, label = "Backpack", defaultKey = Key.Tab }
    };

    static readonly Dictionary<GameAction, Key> Bindings = new Dictionary<GameAction, Key>();
    static bool initialized;

    public static int ActionCount => ActionTable.Length;
    public static event Action OnKeybindsChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        LoadAll();
    }

    public static void EnsureLoaded()
    {
        if (!initialized)
            LoadAll();
    }

    public static void LoadAll()
    {
        initialized = true;
        Bindings.Clear();
        foreach (ActionInfo info in ActionTable)
        {
            int saved = PlayerPrefs.GetInt(PrefPrefix + info.action, (int)info.defaultKey);
            Key key = Enum.IsDefined(typeof(Key), saved) && IsAllowedBindKey((Key)saved)
                ? (Key)saved
                : info.defaultKey;
            Bindings[info.action] = key;
        }
    }

    public static GameAction GetActionAt(int index)
    {
        return ActionTable[Mathf.Clamp(index, 0, ActionTable.Length - 1)].action;
    }

    public static string GetActionLabel(GameAction action)
    {
        for (int i = 0; i < ActionTable.Length; i++)
        {
            if (ActionTable[i].action == action)
                return ActionTable[i].label;
        }
        return action.ToString();
    }

    public static Key GetKey(GameAction action)
    {
        EnsureLoaded();
        return Bindings.TryGetValue(action, out Key key) ? key : Key.None;
    }

    public static Key GetDefaultKey(GameAction action)
    {
        for (int i = 0; i < ActionTable.Length; i++)
        {
            if (ActionTable[i].action == action)
                return ActionTable[i].defaultKey;
        }
        return Key.None;
    }

    public static string GetDisplayName(GameAction action)
    {
        return FormatKeyName(GetKey(action));
    }

    public static bool IsPressed(GameAction action)
    {
        EnsureLoaded();
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return false;

        Key primary = GetKey(action);
        if (IsKeyPressed(keyboard, primary))
            return true;

        Key secondary = GetUnclaimedSecondaryKey(action, primary);
        return secondary != Key.None && IsKeyPressed(keyboard, secondary);
    }

    public static bool WasPressedThisFrame(GameAction action)
    {
        EnsureLoaded();
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return false;

        Key primary = GetKey(action);
        if (WasKeyPressedThisFrame(keyboard, primary))
            return true;

        Key secondary = GetUnclaimedSecondaryKey(action, primary);
        if (secondary != Key.None && WasKeyPressedThisFrame(keyboard, secondary))
            return true;

        if (action == GameAction.Dash && primary == Key.L &&
            !IsKeyBoundAnywhere(Key.RightShift) &&
            WasKeyPressedThisFrame(keyboard, Key.RightShift))
            return true;

        return false;
    }

    public static bool TryCapturePressedKey(out Key capturedKey)
    {
        capturedKey = Key.None;
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return false;

        foreach (KeyControl control in keyboard.allKeys)
        {
            if (control == null || !control.wasPressedThisFrame)
                continue;

            if (IsAllowedBindKey(control.keyCode))
            {
                capturedKey = control.keyCode;
                return true;
            }
        }

        return false;
    }

    public static bool Rebind(GameAction action, Key newKey, out GameAction? swappedWith)
    {
        EnsureLoaded();
        swappedWith = null;
        if (!IsAllowedBindKey(newKey))
            return false;

        Key previousKey = GetKey(action);
        if (previousKey == newKey)
            return true;

        foreach (ActionInfo info in ActionTable)
        {
            if (info.action != action && Bindings[info.action] == newKey)
            {
                Bindings[info.action] = previousKey;
                PlayerPrefs.SetInt(PrefPrefix + info.action, (int)previousKey);
                swappedWith = info.action;
                break;
            }
        }

        Bindings[action] = newKey;
        PlayerPrefs.SetInt(PrefPrefix + action, (int)newKey);
        PlayerPrefs.Save();
        OnKeybindsChanged?.Invoke();
        return true;
    }

    public static void ResetDefaults()
    {
        initialized = true;
        Bindings.Clear();
        foreach (ActionInfo info in ActionTable)
        {
            Bindings[info.action] = info.defaultKey;
            PlayerPrefs.SetInt(PrefPrefix + info.action, (int)info.defaultKey);
        }
        PlayerPrefs.Save();
        OnKeybindsChanged?.Invoke();
    }

    public static bool IsAllowedBindKey(Key key)
    {
        if (key == Key.None || key == Key.Escape || key == Key.F9 ||
            key == Key.PrintScreen || key == Key.Pause ||
            key == Key.CapsLock || key == Key.NumLock || key == Key.ScrollLock ||
            key == Key.LeftMeta || key == Key.RightMeta ||
            key == Key.ContextMenu || key == Key.IMESelected)
            return false;

        return (int)key >= (int)Key.Space && (int)key <= (int)Key.F12;
    }

    public static string FormatKeyName(Key key)
    {
        switch (key)
        {
            case Key.LeftShift: return "L-Shift";
            case Key.RightShift: return "R-Shift";
            case Key.LeftCtrl: return "L-Ctrl";
            case Key.RightCtrl: return "R-Ctrl";
            case Key.LeftAlt: return "L-Alt";
            case Key.RightAlt: return "R-Alt";
            case Key.LeftArrow: return "Left";
            case Key.RightArrow: return "Right";
            case Key.UpArrow: return "Up";
            case Key.DownArrow: return "Down";
            case Key.Backquote: return "`";
            case Key.LeftBracket: return "[";
            case Key.RightBracket: return "]";
            case Key.Semicolon: return ";";
            case Key.Quote: return "'";
            case Key.Comma: return ",";
            case Key.Period: return ".";
            case Key.Slash: return "/";
            case Key.Backslash: return "\\";
            case Key.Minus: return "-";
            case Key.Equals: return "=";
            default:
                string raw = key.ToString();
                if (raw.StartsWith("Digit", StringComparison.Ordinal) && raw.Length == 6)
                    return raw.Substring(5);
                return raw;
        }
    }

    static Key GetUnclaimedSecondaryKey(GameAction action, Key primary)
    {
        Key candidate = Key.None;
        switch (action)
        {
            case GameAction.MoveLeft:
                if (primary == Key.A) candidate = Key.LeftArrow;
                break;
            case GameAction.MoveRight:
                if (primary == Key.D) candidate = Key.RightArrow;
                break;
            case GameAction.SwimUp:
                if (primary == Key.W) candidate = Key.UpArrow;
                break;
            case GameAction.SwimDown:
                if (primary == Key.S) candidate = Key.DownArrow;
                break;
            case GameAction.Dash:
                if (primary == Key.L) candidate = Key.LeftShift;
                break;
        }

        return candidate != Key.None && !IsKeyBoundAnywhere(candidate) ? candidate : Key.None;
    }

    static bool IsKeyBoundAnywhere(Key key)
    {
        foreach (Key bound in Bindings.Values)
        {
            if (bound == key)
                return true;
        }
        return false;
    }

    static bool IsKeyPressed(Keyboard keyboard, Key key)
    {
        if (key == Key.None)
            return false;

        KeyControl control = keyboard[key];
        return control != null && control.isPressed;
    }

    static bool WasKeyPressedThisFrame(Keyboard keyboard, Key key)
    {
        if (key == Key.None)
            return false;

        KeyControl control = keyboard[key];
        return control != null && control.wasPressedThisFrame;
    }
}
