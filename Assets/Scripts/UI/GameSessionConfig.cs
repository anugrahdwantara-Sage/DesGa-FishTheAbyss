using TMPro;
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

    [Header("UI Prefabs & Styling")]
    public GameObject screenFaderPrefab;
    public Sprite menuPanelSprite;
    public Sprite menuDividerSprite;
    public Sprite menuButtonNormalSprite;
    public Sprite menuButtonSelectedSprite;
    public TMP_FontAsset headingFont;
    public TMP_FontAsset bodyFont;
}
