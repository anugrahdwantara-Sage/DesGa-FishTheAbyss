using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public class SceneLoadingPortal : MonoBehaviour
{
    [SerializeField] string destinationScene;

    CharMovement playerInRange;
    bool loading;

    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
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

        Keyboard keyboard = Keyboard.current;
        bool interactPressed = keyboard != null && keyboard.eKey.wasPressedThisFrame;
        Gamepad gamepad = Gamepad.current;
        interactPressed |= gamepad != null && gamepad.buttonNorth.wasPressedThisFrame;
        if (!interactPressed)
            return;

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
        SceneLoadingOverlay.Begin(destinationScene, playerInRange);
    }
}

public sealed class SceneLoadingOverlay : MonoBehaviour
{
    static SceneLoadingOverlay instance;

    CharMovement player;
    string destinationScene;
    bool sceneLoadedHandled;

    public static void Begin(string sceneName, CharMovement movement)
    {
        if (instance != null)
            return;

        GameObject overlayObject = new GameObject("SceneLoadingOverlay");
        instance = overlayObject.AddComponent<SceneLoadingOverlay>();
        instance.destinationScene = sceneName;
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

            GameObject spawn = GameObject.Find("PlayerSpawn");
            if (spawn != null)
                player.transform.position = spawn.transform.position;

            player.SetFollowCamera(Camera.main);
            player.ResetAfterRoomTransition();
            player.SnapCameraToPlayer();
        }
    }
}
