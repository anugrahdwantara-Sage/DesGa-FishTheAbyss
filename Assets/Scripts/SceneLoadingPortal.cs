using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public class SceneLoadingPortal : MonoBehaviour
{
    [SerializeField] string destinationScene;
    [SerializeField] string destinationSpawnId = "PlayerSpawn";
    [SerializeField] string displayName;

    [Header("Optional Gate / Lock")]
    [SerializeField] bool requiresOldKey;
    [SerializeField] string requiredFlag;
    [SerializeField] string unlockFlag;
    [SerializeField] string lockedHint;
    [SerializeField] GameObject lockedVisual;

    CharMovement playerInRange;
    bool loading;
    GUIStyle promptStyle;

    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void Start()
    {
        RefreshLockVisual();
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
        if (loading || playerInRange == null || InputLock.IsLocked || UIState.IsAnyModalOpen)
            return;

        CharacterHealth health = playerInRange.GetComponent<CharacterHealth>();
        if (health != null && health.IsDead)
            return;

        bool interactPressed = GameKeybinds.WasPressedThisFrame(GameAction.Interact);
        Gamepad gamepad = Gamepad.current;
        interactPressed |= gamepad != null && gamepad.buttonNorth.wasPressedThisFrame;
        if (!interactPressed)
            return;

        if (!CanEnter(out bool unlockedJustNow))
        {
            if (!string.IsNullOrEmpty(lockedHint))
                MetroidvaniaMapHUD.ShowToast(lockedHint);
            return;
        }

        if (unlockedJustNow)
        {
            RefreshLockVisual();
            MetroidvaniaMapHUD.ShowToast("Abyssal Gate Unlocked!");
        }

        if (string.IsNullOrWhiteSpace(destinationScene))
        {
            Debug.LogError("SceneLoadingPortal needs a destination scene name.", this);
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(destinationScene))
        {
            Debug.LogError(
                $"Scene '{destinationScene}' is not included in the Build Settings.",
                this);
            return;
        }

        loading = true;
        SceneLoadingOverlay.Begin(destinationScene, destinationSpawnId, playerInRange);
    }

    bool IsPermanentlyUnlocked()
    {
        if (!requiresOldKey && string.IsNullOrEmpty(requiredFlag))
            return true;

        return !string.IsNullOrEmpty(unlockFlag) &&
            GameSession.Instance != null &&
            GameSession.Instance.flags.Contains(unlockFlag);
    }

    bool HasRequirements()
    {
        GameSession session = GameSession.Instance;
        if (requiresOldKey)
        {
            ItemData oldKey = GameSession.Config != null ? GameSession.Config.oldKey : null;
            if (session == null || oldKey == null || session.Inventory.GetCount(oldKey) <= 0)
                return false;
        }

        if (!string.IsNullOrEmpty(requiredFlag))
        {
            if (session == null || !session.flags.Contains(requiredFlag))
                return false;
        }

        return true;
    }

    bool CanEnter(out bool unlockedJustNow)
    {
        unlockedJustNow = false;
        if (IsPermanentlyUnlocked())
            return true;

        if (!HasRequirements())
            return false;

        if (!string.IsNullOrEmpty(unlockFlag) && GameSession.Instance != null)
            GameSession.Instance.flags.Add(unlockFlag);
        unlockedJustNow = true;
        return true;
    }

    void RefreshLockVisual()
    {
        if (lockedVisual != null)
            lockedVisual.SetActive(!IsPermanentlyUnlocked());
    }

    void OnGUI()
    {
        if (loading || playerInRange == null || InputLock.IsLocked || UIState.IsAnyModalOpen)
            return;

        CharacterHealth health = playerInRange.GetComponent<CharacterHealth>();
        if (health != null && health.IsDead)
            return;

        string targetLabel = !string.IsNullOrEmpty(displayName)
            ? displayName
            : MetroidvaniaMapHUD.FormatSceneDisplayName(destinationScene);

        string keyLabel = GameKeybinds.GetDisplayName(GameAction.Interact);
        string text;
        if (IsPermanentlyUnlocked())
            text = $"[{keyLabel}] Enter {targetLabel}";
        else if (HasRequirements())
            text = $"[{keyLabel}] Unlock & Enter {targetLabel}";
        else
            text = string.IsNullOrEmpty(lockedHint) ? $"Locked — {targetLabel}" : lockedHint;

        DrawBottomPrompt(text, IsPermanentlyUnlocked() || HasRequirements());
    }

    void DrawBottomPrompt(string text, bool unlocked)
    {
        if (promptStyle == null)
        {
            promptStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.92f, 0.97f, 1f) }
            };
        }

        Vector2 size = promptStyle.CalcSize(new GUIContent(text)) + new Vector2(28f, 14f);
        Rect rect = new Rect((Screen.width - size.x) * 0.5f, Screen.height - 92f, size.x, size.y);
        Color prev = GUI.color;
        GUI.color = unlocked ? new Color(0.06f, 0.14f, 0.2f, 0.9f) : new Color(0.24f, 0.08f, 0.1f, 0.92f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = unlocked ? new Color(0.45f, 0.85f, 0.95f, 0.9f) : new Color(0.95f, 0.45f, 0.45f, 0.9f);
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2f), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(rect, text, promptStyle);
        GUI.color = prev;
    }
}

public sealed class SceneLoadingOverlay : MonoBehaviour
{
    static SceneLoadingOverlay instance;

    CharMovement player;
    string destinationScene;
    string destinationSpawnId;
    bool sceneLoadedHandled;

    public static void Begin(string sceneName, CharMovement movement)
    {
        Begin(sceneName, "PlayerSpawn", movement);
    }

    public static void Begin(string sceneName, string spawnId, CharMovement movement)
    {
        if (instance != null)
            return;

        GameObject overlayObject = new GameObject("SceneLoadingOverlay");
        instance = overlayObject.AddComponent<SceneLoadingOverlay>();
        instance.destinationScene = sceneName;
        instance.destinationSpawnId = string.IsNullOrWhiteSpace(spawnId) ? "PlayerSpawn" : spawnId;
        instance.player = movement;
        DontDestroyOnLoad(overlayObject);
        instance.StartCoroutine(instance.LoadScene());
    }

    IEnumerator LoadScene()
    {
        InputLock.Acquire();
        try
        {
            yield return ScreenFader.Instance.FadeOut(0.4f);

            if (player != null)
                DontDestroyOnLoad(player.gameObject);

            sceneLoadedHandled = false;
            SceneManager.sceneLoaded += OnSceneLoaded;
            AsyncOperation loadOperation = SceneManager.LoadSceneAsync(destinationScene, LoadSceneMode.Single);
            if (loadOperation == null)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Debug.LogError($"Could not start loading scene '{destinationScene}'.", this);
                yield return ScreenFader.Instance.FadeIn(0.4f);
                Destroy(gameObject);
                yield break;
            }

            while (!loadOperation.isDone || !sceneLoadedHandled)
                yield return null;

            yield return null;
            if (player != null)
                player.SnapCameraToPlayer();

            yield return ScreenFader.Instance.FadeIn(0.4f);
        }
        finally
        {
            InputLock.Release();
            if (instance == this)
                instance = null;
        }

        Destroy(gameObject);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        sceneLoadedHandled = true;

        if (player != null)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                CharMovement[] scenePlayers = root.GetComponentsInChildren<CharMovement>(true);
                foreach (CharMovement scenePlayer in scenePlayers)
                {
                    if (scenePlayer != null && scenePlayer != player)
                        Destroy(scenePlayer.gameObject);
                }
            }

            Transform spawn = FindSpawnTransform(scene, destinationSpawnId);
            if (spawn != null)
                player.transform.position = spawn.position;

            player.SetFollowCamera(Camera.main);
            player.ResetAfterRoomTransition();
            player.SnapCameraToPlayer();
        }
    }

    static Transform FindSpawnTransform(Scene scene, string spawnId)
    {
        if (!string.IsNullOrWhiteSpace(spawnId))
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                RoomSpawnPoint[] markers = root.GetComponentsInChildren<RoomSpawnPoint>(true);
                foreach (RoomSpawnPoint marker in markers)
                {
                    if (marker != null && string.Equals(marker.SpawnId, spawnId, System.StringComparison.OrdinalIgnoreCase))
                        return marker.transform;
                }
            }

            GameObject named = GameObject.Find(spawnId);
            if (named != null)
                return named.transform;
        }

        GameObject fallback = GameObject.Find("PlayerSpawn");
        return fallback != null ? fallback.transform : null;
    }
}
