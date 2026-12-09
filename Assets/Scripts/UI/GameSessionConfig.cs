using UnityEngine;
using UnityEngine.InputSystem;

[CreateAssetMenu(menuName = "Fish The Abyss/Game Session Config", fileName = "GameSessionConfig")]
public class GameSessionConfig : ScriptableObject
{
    [Header("Items")]
    public ItemData wormBait;
    public ItemData caveCarp;
    public ItemData glowFish;
    public ItemData redSnapper;
    public ItemData spinnerLure;
    public ItemData oldKey;

    [Header("Input")]
    public InputActionAsset inputActions;

    [Header("UI Prefabs")]
    public GameObject screenFaderPrefab;
}
