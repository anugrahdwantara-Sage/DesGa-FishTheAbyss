using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    CharMovement playerInRange;

    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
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

    static CharacterHealth FindPlayerHealth()
    {
        GameObject player = GameObject.FindWithTag("Player");
        return player != null ? player.GetComponent<CharacterHealth>() : null;
    }
}
