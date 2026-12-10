using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
public class AbilityUnlockPickup : MonoBehaviour
{
    public enum AbilityType
    {
        Dash = 0,
        DoubleJump = 1,
        AbyssalKey = 2,
        HealthVessel = 3
    }

    [SerializeField] AbilityType abilityType = AbilityType.Dash;
    [SerializeField] string customFlag;
    [SerializeField] string displayName;
    [SerializeField] Transform visualTransform;
    [SerializeField] float bobAmplitude = 0.14f;
    [SerializeField] float bobSpeed = 2.4f;

    CharMovement playerInRange;
    Vector3 visualBaseLocalPosition;
    Vector3 visualBaseLocalScale;
    bool collected;
    GUIStyle promptStyle;

    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        if (visualTransform == null && sr != null && sr.transform != transform)
            visualTransform = sr.transform;
        if (sr != null && sr.sprite == null)
            AssignFallbackSprite(sr);
        if (visualTransform != null)
        {
            visualBaseLocalPosition = visualTransform.localPosition;
            visualBaseLocalScale = visualTransform.localScale;
        }
    }

    void Start()
    {
        if (IsAlreadyCollected())
        {
            collected = true;
            gameObject.SetActive(false);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        CharMovement movement = other.GetComponentInParent<CharMovement>();
        if (movement != null)
            playerInRange = movement;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        CharMovement movement = other.GetComponentInParent<CharMovement>();
        if (movement != null && movement == playerInRange)
            playerInRange = null;
    }

    void Update()
    {
        if (collected)
            return;

        if (visualTransform != null)
        {
            float offset = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            float pulse = 1f + 0.06f * Mathf.Sin(Time.time * bobSpeed * 1.4f);
            visualTransform.localPosition = visualBaseLocalPosition + new Vector3(0f, offset, 0f);
            visualTransform.localScale = visualBaseLocalScale * pulse;
        }

        if (playerInRange == null || InputLock.IsLocked || UIState.IsAnyModalOpen)
            return;

        CharacterHealth health = playerInRange.GetComponent<CharacterHealth>();
        if (health != null && health.IsDead)
            return;

        Gamepad gamepad = Gamepad.current;
        bool interactPressed = GameKeybinds.WasPressedThisFrame(GameAction.Interact) ||
            (gamepad != null && gamepad.buttonNorth.wasPressedThisFrame);

        if (interactPressed)
            Claim(playerInRange);
    }

    void AssignFallbackSprite(SpriteRenderer sr)
    {
        GameSessionConfig cfg = GameSession.Config;
        if (cfg == null)
            return;

        switch (abilityType)
        {
            case AbilityType.Dash:
                if (cfg.spinnerLure != null) sr.sprite = cfg.spinnerLure.icon;
                break;
            case AbilityType.AbyssalKey:
                if (cfg.oldKey != null) sr.sprite = cfg.oldKey.icon;
                break;
            case AbilityType.DoubleJump:
            case AbilityType.HealthVessel:
                if (cfg.glowFish != null) sr.sprite = cfg.glowFish.icon;
                break;
        }
    }

    bool IsAlreadyCollected()
    {
        GameSession session = GameSession.Instance;
        if (session == null)
            return false;

        string flag = GetFlagName();
        return !string.IsNullOrEmpty(flag) && session.flags.Contains(flag);
    }

    string GetFlagName()
    {
        if (!string.IsNullOrEmpty(customFlag))
            return customFlag;

        switch (abilityType)
        {
            case AbilityType.Dash:
                return GameSession.DashUnlockedFlag;
            case AbilityType.DoubleJump:
                return GameSession.DoubleJumpUnlockedFlag;
            case AbilityType.AbyssalKey:
                return "Pickup_AbyssalKey";
            case AbilityType.HealthVessel:
                return $"Pickup_Vessel_{gameObject.scene.name}";
            default:
                return string.Empty;
        }
    }

    string GetTitle()
    {
        if (!string.IsNullOrEmpty(displayName))
            return displayName;

        switch (abilityType)
        {
            case AbilityType.Dash:
                return "Tide Dash Relic";
            case AbilityType.DoubleJump:
                return "Abyssal Wings Relic";
            case AbilityType.AbyssalKey:
                return "Abyssal Key";
            case AbilityType.HealthVessel:
                return "Abyssal Vessel (+1 Max HP)";
            default:
                return "Relic";
        }
    }

    void Claim(CharMovement movement)
    {
        collected = true;
        GameSession session = GameSession.Instance;
        string flag = GetFlagName();
        if (session != null && !string.IsNullOrEmpty(flag))
            session.flags.Add(flag);

        switch (abilityType)
        {
            case AbilityType.Dash:
                movement.UnlockDash();
                MetroidvaniaMapHUD.ShowToast($"Unlocked Tide Dash! Press [{GameKeybinds.GetDisplayName(GameAction.Dash)}] to dash.");
                break;
            case AbilityType.DoubleJump:
                movement.UnlockDoubleJump();
                MetroidvaniaMapHUD.ShowToast($"Unlocked Double Jump! Press [{GameKeybinds.GetDisplayName(GameAction.Jump)}] again mid-air.");
                break;
            case AbilityType.AbyssalKey:
                ItemData keyItem = GameSession.Config != null ? GameSession.Config.oldKey : null;
                if (session != null && keyItem != null)
                    session.Inventory.TryAdd(keyItem, 1);
                MetroidvaniaMapHUD.ShowToast("Obtained Abyssal Key! Opens the Sealed Gate in Sunken Crossroads.");
                break;
            case AbilityType.HealthVessel:
                CharacterHealth health = movement.GetComponent<CharacterHealth>();
                if (health != null)
                    health.SetMaxHealth(health.MaxHealth + 1, healToNewMax: true);
                MetroidvaniaMapHUD.ShowToast("Max Health Increased! Full Health Restored.");
                break;
        }

        gameObject.SetActive(false);
    }

    void OnGUI()
    {
        if (collected || playerInRange == null || InputLock.IsLocked || UIState.IsAnyModalOpen)
            return;

        CharacterHealth health = playerInRange.GetComponent<CharacterHealth>();
        if (health != null && health.IsDead)
            return;

        if (promptStyle == null)
        {
            promptStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.96f, 0.78f) }
            };
        }

        string text = $"[{GameKeybinds.GetDisplayName(GameAction.Interact)}] Claim {GetTitle()}";
        Vector2 size = promptStyle.CalcSize(new GUIContent(text)) + new Vector2(28f, 14f);
        Rect rect = new Rect((Screen.width - size.x) * 0.5f, Screen.height - 92f, size.x, size.y);
        Color prev = GUI.color;
        GUI.color = new Color(0.08f, 0.12f, 0.18f, 0.92f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = new Color(0.95f, 0.78f, 0.35f, 0.95f);
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2f), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(rect, text, promptStyle);
        GUI.color = prev;
    }
}
