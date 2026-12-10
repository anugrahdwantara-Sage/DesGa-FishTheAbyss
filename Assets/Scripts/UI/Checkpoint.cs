using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D), typeof(SpriteRenderer))]
public class Checkpoint : MonoBehaviour
{
    [SerializeField] Sprite inactiveSprite;
    [SerializeField] Sprite activeSprite;

    CharMovement playerInRange;
    GUIStyle promptStyle;
    SpriteRenderer spriteRenderer;
    GameSession subscribedSession;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        GetComponent<Collider2D>().isTrigger = true;

        if (inactiveSprite == null || activeSprite == null)
            Debug.LogError("Assign both inactive and active sprites to the checkpoint.", this);
    }

    void OnEnable()
    {
        subscribedSession = GameSession.Instance;
        subscribedSession.CheckpointChanged += RefreshSprite;
        RefreshSprite();
    }

    void OnDisable()
    {
        if (subscribedSession != null)
            subscribedSession.CheckpointChanged -= RefreshSprite;

        subscribedSession = null;
    }

    void RefreshSprite()
    {
        if (inactiveSprite == null || activeSprite == null)
            return;

        GameSession session = GameSession.Instance;
        bool isActive = session.hasCheckpoint &&
            session.checkpointScene == gameObject.scene.name &&
            (session.checkpointPosition - transform.position).sqrMagnitude <= 0.0001f;
        spriteRenderer.sprite = isActive ? activeSprite : inactiveSprite;
    }

    public void Activate()
    {
        string sceneName = gameObject.scene.name;
        GameSession.Instance?.SetCheckpoint(sceneName, transform.position);

        CharacterHealth health = playerInRange != null
            ? playerInRange.GetComponent<CharacterHealth>()
            : FindPlayerHealth();
        if (health != null)
            health.RestoreFullHealth();

        MetroidvaniaMapHUD.ShowToast("Checkpoint Saved & Health Restored", 2.2f);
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
        if (playerInRange == null || InputLock.IsLocked || UIState.IsAnyModalOpen)
            return;

        CharacterHealth health = playerInRange.GetComponent<CharacterHealth>();
        if (health != null && health.IsDead)
            return;

        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        bool interactPressed = (keyboard != null && keyboard.eKey.wasPressedThisFrame) ||
            (gamepad != null && gamepad.buttonNorth.wasPressedThisFrame);

        if (interactPressed)
            Activate();
    }

    void OnGUI()
    {
        if (playerInRange == null || InputLock.IsLocked || UIState.IsAnyModalOpen)
            return;

        CharacterHealth health = playerInRange.GetComponent<CharacterHealth>();
        if (health != null && health.IsDead)
            return;

        if (promptStyle == null)
        {
            promptStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.86f, 1f, 0.92f) }
            };
        }

        const string text = "[E] Rest & Save Checkpoint";
        Vector2 size = promptStyle.CalcSize(new GUIContent(text)) + new Vector2(26f, 12f);
        Rect rect = new Rect((Screen.width - size.x) * 0.5f, Screen.height - 92f, size.x, size.y);
        Color prev = GUI.color;
        GUI.color = new Color(0.06f, 0.14f, 0.16f, 0.9f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = new Color(0.4f, 0.95f, 0.72f, 0.9f);
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2f), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(rect, text, promptStyle);
        GUI.color = prev;
    }

    static CharacterHealth FindPlayerHealth()
    {
        GameObject player = GameObject.FindWithTag("Player");
        return player != null ? player.GetComponent<CharacterHealth>() : null;
    }
}
