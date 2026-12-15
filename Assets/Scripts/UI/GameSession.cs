using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Holds one run's state across scene loads (no disk persistence yet).
/// Auto-created before the first scene loads so pressing Play in any scene works.
/// </summary>
public class GameSession : MonoBehaviour
{
    public const string MainMenuSceneName = "MainMenu";
    public const string StartingSceneName = "SampleScene";
    public const string EndingSceneName = "Ending";
    public const string DashUnlockedFlag = "Ability_Dash";
    public const string DoubleJumpUnlockedFlag = "Ability_DoubleJump";

    static GameSession instance;
    static GameSessionConfig cachedConfig;

    public static GameSession Instance => EnsureInstance();
    public static GameSessionConfig Config => LoadConfig();

    public string checkpointScene;
    public Vector3 checkpointPosition;
    public bool hasCheckpoint;
    public int maxHealth;
    public bool hasMaxHealthOverride;
    public Inventory Inventory { get; private set; } = new Inventory();
    public readonly HashSet<string> flags = new HashSet<string>();
    public readonly HashSet<string> visitedScenes = new HashSet<string>();
    public event System.Action CheckpointChanged;

    public bool HasDash => flags.Contains(DashUnlockedFlag);
    public bool HasDoubleJump => flags.Contains(DoubleJumpUnlockedFlag);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        cachedConfig = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        EnsureInstance();
        ScreenFader.EnsureInstance();
    }

    public static GameSession EnsureInstance()
    {
        if (instance != null)
            return instance;

        GameSession existing = FindAnyObjectByType<GameSession>();
        if (existing != null)
        {
            instance = existing;
            DontDestroyOnLoad(instance.gameObject);
            return instance;
        }

        GameObject go = new GameObject("GameSession");
        instance = go.AddComponent<GameSession>();
        DontDestroyOnLoad(go);
        return instance;
    }

    static GameSessionConfig LoadConfig()
    {
        if (cachedConfig == null)
            cachedConfig = Resources.Load<GameSessionConfig>("GameSessionConfig");
        return cachedConfig;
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
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != MainMenuSceneName && !string.IsNullOrEmpty(scene.name))
            visitedScenes.Add(scene.name);

        if (scene.name == StartingSceneName && !hasCheckpoint)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
                SetCheckpoint(scene.name, player.transform.position);
        }

        if (hasMaxHealthOverride)
        {
            CharacterHealth playerHealth = FindPlayerHealth();
            if (playerHealth != null && playerHealth.MaxHealth != maxHealth)
                playerHealth.SetMaxHealth(maxHealth, healToNewMax: false);
        }
    }

    public static void NewRun()
    {
        EnsureInstance().ResetRunData();
    }

    public void ResetRunData()
    {
        checkpointScene = string.Empty;
        checkpointPosition = Vector3.zero;
        hasCheckpoint = false;
        maxHealth = 0;
        hasMaxHealthOverride = false;
        Inventory.Clear();
        flags.Clear();
        visitedScenes.Clear();
        CheckpointChanged?.Invoke();
    }

    public void SetCheckpoint(string sceneName, Vector3 position)
    {
        checkpointScene = sceneName;
        checkpointPosition = position;
        hasCheckpoint = true;
        CheckpointChanged?.Invoke();
    }

    public void RecordMaxHealth(int newMaxHealth)
    {
        maxHealth = Mathf.Max(1, newMaxHealth);
        hasMaxHealthOverride = true;
    }

    public void GrantEnemyDefeatedLoot()
    {
        GameSessionConfig cfg = Config;
        if (cfg == null)
            return;

        TryAddWithWarning(cfg.wormBait, 1, "Enemy defeat loot (Worm Bait)");

        ItemData[] fishPool = { cfg.caveCarp, cfg.glowFish, cfg.redSnapper };
        ItemData randomFish = fishPool[Random.Range(0, fishPool.Length)];
        TryAddWithWarning(randomFish, 1, "Enemy defeat loot (Random Fish)");
    }

    public void GrantBossDefeatedLoot()
    {
        GameSessionConfig cfg = Config;
        if (cfg == null)
            return;

        TryAddWithWarning(cfg.oldKey, 1, "Boss defeat loot (Old Key)");
    }

    public void DebugAddSampleItems()
    {
        GameSessionConfig cfg = Config;
        if (cfg == null)
            return;

        TryAddWithWarning(cfg.wormBait, 3, "Debug F9");
        TryAddWithWarning(cfg.caveCarp, 2, "Debug F9");
        TryAddWithWarning(cfg.glowFish, 2, "Debug F9");
        TryAddWithWarning(cfg.redSnapper, 2, "Debug F9");
        TryAddWithWarning(cfg.spinnerLure, 1, "Debug F9");
        TryAddWithWarning(cfg.oldKey, 1, "Debug F9");
    }

    void TryAddWithWarning(ItemData item, int count, string source)
    {
        if (item == null || count <= 0)
            return;

        int unadded = Inventory.TryAdd(item, count);
        if (unadded > 0)
        {
            Debug.LogWarning(
                $"Inventory category '{item.category}' is full: could not add {unadded}x '{item.displayName}' from {source}.",
                this);
        }
    }

    static CharacterHealth FindPlayerHealth()
    {
        GameObject player = GameObject.FindWithTag("Player");
        return player != null ? player.GetComponent<CharacterHealth>() : null;
    }
}
