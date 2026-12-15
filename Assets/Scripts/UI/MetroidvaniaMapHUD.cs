using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Persistent corner minimap, toggleable full map [M], area name banner,
/// ability badge strip, and pickup/gate toast notifications.
/// </summary>
public class MetroidvaniaMapHUD : MonoBehaviour
{
    struct RoomNode
    {
        public string sceneName;
        public string displayName;
        public int gridX;
        public int gridY;
        public bool isBoss;
        public string[] neighbors;
    }

    static readonly RoomNode[] WorldRooms =
    {
        new RoomNode
        {
            sceneName = "SampleScene",
            displayName = "Whispering Grotto",
            gridX = 0, gridY = 1,
            neighbors = new[] { "SunkenCrossroads" }
        },
        new RoomNode
        {
            sceneName = "SunkenCrossroads",
            displayName = "Sunken Crossroads",
            gridX = 1, gridY = 1,
            neighbors = new[] { "SampleScene", "TidalShaft", "UpperGrotto", "NextArea" }
        },
        new RoomNode
        {
            sceneName = "TidalShaft",
            displayName = "Tidal Shaft",
            gridX = 2, gridY = 1,
            neighbors = new[] { "SunkenCrossroads", "FloodedDepths", "SkySanctum" }
        },
        new RoomNode
        {
            sceneName = "FloodedDepths",
            displayName = "Flooded Depths",
            gridX = 2, gridY = 0,
            neighbors = new[] { "TidalShaft" }
        },
        new RoomNode
        {
            sceneName = "SkySanctum",
            displayName = "Sky Sanctum",
            gridX = 2, gridY = 2,
            neighbors = new[] { "TidalShaft", "UpperGrotto" }
        },
        new RoomNode
        {
            sceneName = "UpperGrotto",
            displayName = "Upper Grotto",
            gridX = 1, gridY = 2,
            neighbors = new[] { "SkySanctum", "SunkenCrossroads" }
        },
        new RoomNode
        {
            sceneName = "NextArea",
            displayName = "Abyssal Antechamber",
            gridX = 1, gridY = 0,
            neighbors = new[] { "SunkenCrossroads", "BossArena" }
        },
        new RoomNode
        {
            sceneName = "BossArena",
            displayName = "Leviathan's Lair",
            gridX = 0, gridY = 0,
            isBoss = true,
            neighbors = new[] { "NextArea" }
        }
    };

    static readonly Dictionary<string, RoomNode> RoomByScene = BuildRoomLookup();
    static MetroidvaniaMapHUD instance;

    string currentSceneName;
    string areaBannerText;
    float areaBannerUntil;
    string toastText;
    float toastUntil;
    bool expandedMap;
    int lastExpandedMapClosedFrame = -1;

    public static bool IsExpandedMapOpen => instance != null && instance.expandedMap;
    public static int LastExpandedMapClosedFrame => instance != null ? instance.lastExpandedMapClosedFrame : -1;

    GUIStyle bannerStyle;
    GUIStyle toastStyle;
    GUIStyle labelStyle;
    GUIStyle badgeStyle;
    GUIStyle roomCodeStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (SceneManager.GetActiveScene().name == GameSession.EndingSceneName)
            return;
        EnsureInstance();
    }

    static MetroidvaniaMapHUD EnsureInstance()
    {
        if (SceneManager.GetActiveScene().name == GameSession.EndingSceneName)
            return null;

        if (instance != null)
            return instance;

        MetroidvaniaMapHUD existing = FindAnyObjectByType<MetroidvaniaMapHUD>();
        if (existing != null)
        {
            instance = existing;
            DontDestroyOnLoad(instance.gameObject);
            return instance;
        }

        GameObject go = new GameObject("MetroidvaniaMapHUD");
        instance = go.AddComponent<MetroidvaniaMapHUD>();
        DontDestroyOnLoad(go);
        return instance;
    }

    static Dictionary<string, RoomNode> BuildRoomLookup()
    {
        var map = new Dictionary<string, RoomNode>(StringComparer.Ordinal);
        foreach (RoomNode room in WorldRooms)
            map[room.sceneName] = room;
        return map;
    }

    public static string FormatSceneDisplayName(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
            return string.Empty;

        return RoomByScene.TryGetValue(sceneName, out RoomNode node)
            ? node.displayName
            : sceneName;
    }

    public static void ShowToast(string message, float duration = 3.2f)
    {
        MetroidvaniaMapHUD hud = EnsureInstance();
        if (hud == null)
            return;
        hud.toastText = message;
        hud.toastUntil = Time.unscaledTime + Mathf.Max(0.5f, duration);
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
        HandleSceneChanged(SceneManager.GetActiveScene().name);
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == GameSession.EndingSceneName)
        {
            Destroy(gameObject);
            return;
        }
        HandleSceneChanged(scene.name);
    }

    public static void HideForEnding()
    {
        if (instance == null)
            return;

        instance.expandedMap = false;
        instance.currentSceneName = GameSession.EndingSceneName;
    }

    void HandleSceneChanged(string sceneName)
    {
        currentSceneName = sceneName;
        expandedMap = false;

        if (string.IsNullOrEmpty(sceneName) || sceneName == GameSession.MainMenuSceneName ||
            sceneName == GameSession.EndingSceneName)
            return;

        GameSession.Instance?.visitedScenes.Add(sceneName);
        areaBannerText = FormatSceneDisplayName(sceneName);
        areaBannerUntil = Time.unscaledTime + 2.8f;
    }

    void Update()
    {
        if (string.IsNullOrEmpty(currentSceneName) || currentSceneName == GameSession.MainMenuSceneName ||
            currentSceneName == GameSession.EndingSceneName)
            return;

        if (UIState.IsAnyModalOpen || InputLock.IsLocked)
            return;

        Keyboard keyboard = Keyboard.current;
        if (GameKeybinds.WasPressedThisFrame(GameAction.Map))
            expandedMap = !expandedMap;
        else if (expandedMap && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            expandedMap = false;
            lastExpandedMapClosedFrame = Time.frameCount;
        }
    }

    void OnGUI()
    {
        if (string.IsNullOrEmpty(currentSceneName) || currentSceneName == GameSession.MainMenuSceneName ||
            currentSceneName == GameSession.EndingSceneName)
            return;

        if (UIState.IsAnyModalOpen)
            return;

        EnsureStyles();

        if (expandedMap)
            DrawMapPanel(new Rect((Screen.width - 540f) * 0.5f, (Screen.height - 390f) * 0.5f, 540f, 390f), true);
        else if (GameSettings.ShowMinimap)
            DrawMapPanel(new Rect(Screen.width - 214f, 16f, 198f, 154f), false);

        if (expandedMap || GameSettings.ShowMinimap)
            DrawAbilityBadges();
        DrawAreaBanner();
        DrawToast();
    }

    void DrawMapPanel(Rect panel, bool fullView)
    {
        Color prev = GUI.color;
        GUI.color = new Color(0.03f, 0.06f, 0.09f, fullView ? 0.94f : 0.82f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        DrawOutline(panel, new Color(0.32f, 0.72f, 0.86f, 0.75f), 1.5f);

        string mapKey = GameKeybinds.GetDisplayName(GameAction.Map);
        string header = fullView
            ? $"ABYSS MAP  [{mapKey}] Close   (Click/Explore Rooms to Chart)"
            : $"MAP [{mapKey}] — {FormatSceneDisplayName(currentSceneName)}";
        GUI.color = Color.white;
        GUI.Label(new Rect(panel.x + 8f, panel.y + 4f, panel.width - 16f, 20f), header, labelStyle);

        float cellW = fullView ? 124f : 44f;
        float cellH = fullView ? 74f : 26f;
        float gapX = fullView ? 38f : 14f;
        float gapY = fullView ? 34f : 12f;

        float totalW = 3f * cellW + 2f * gapX;
        float totalH = 3f * cellH + 2f * gapY;
        float originX = panel.x + (panel.width - totalW) * 0.5f;
        float originY = panel.y + 26f + (panel.height - 32f - totalH) * 0.5f;

        GameSession session = GameSession.Instance;
        HashSet<string> visited = session != null ? session.visitedScenes : null;

        // Draw room connections first
        foreach (RoomNode room in WorldRooms)
        {
            if (room.neighbors == null)
                continue;

            bool roomKnown = IsRoomVisible(room, visited);
            Vector2 centerA = CellCenter(originX, originY, cellW, cellH, gapX, gapY, room.gridX, room.gridY);
            foreach (string neighborName in room.neighbors)
            {
                if (!RoomByScene.TryGetValue(neighborName, out RoomNode neighbor))
                    continue;
                if (string.CompareOrdinal(room.sceneName, neighbor.sceneName) > 0)
                    continue;

                bool neighborKnown = IsRoomVisible(neighbor, visited);
                if (!roomKnown && !neighborKnown)
                    continue;

                Vector2 centerB = CellCenter(originX, originY, cellW, cellH, gapX, gapY, neighbor.gridX, neighbor.gridY);
                bool lockedEdge = (room.sceneName == "SunkenCrossroads" && neighbor.sceneName == "NextArea") ||
                                  (room.sceneName == "NextArea" && neighbor.sceneName == "SunkenCrossroads");
                bool edgeOpen = !lockedEdge || (session != null && session.flags.Contains("CrossroadsNextAreaGateOpen"));

                GUI.color = edgeOpen
                    ? new Color(0.45f, 0.78f, 0.9f, 0.85f)
                    : new Color(0.95f, 0.4f, 0.35f, 0.9f);

                DrawConnector(centerA, centerB, fullView ? 4f : 2.5f);
            }
        }

        // Draw room tiles
        foreach (RoomNode room in WorldRooms)
        {
            Rect cell = CellRect(originX, originY, cellW, cellH, gapX, gapY, room.gridX, room.gridY);
            bool isCurrent = room.sceneName == currentSceneName;
            bool isVisited = visited != null && visited.Contains(room.sceneName);
            bool isAdjacent = IsAdjacentToVisited(room, visited);

            if (!isCurrent && !isVisited && !isAdjacent && !room.isBoss)
            {
                GUI.color = new Color(0.12f, 0.16f, 0.22f, 0.45f);
                GUI.DrawTexture(cell, Texture2D.whiteTexture);
                continue;
            }

            if (isCurrent)
            {
                float pulse = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 5f);
                GUI.color = new Color(0.18f * pulse, 0.68f * pulse, 0.86f * pulse, 0.96f);
            }
            else if (isVisited)
            {
                GUI.color = room.isBoss
                    ? new Color(0.55f, 0.18f, 0.24f, 0.92f)
                    : new Color(0.14f, 0.32f, 0.44f, 0.92f);
            }
            else
            {
                GUI.color = room.isBoss
                    ? new Color(0.32f, 0.12f, 0.16f, 0.75f)
                    : new Color(0.16f, 0.22f, 0.28f, 0.72f);
            }

            GUI.DrawTexture(cell, Texture2D.whiteTexture);
            DrawOutline(cell, isCurrent ? new Color(0.85f, 0.98f, 1f, 1f) : new Color(0.45f, 0.72f, 0.85f, 0.75f), isCurrent ? 2f : 1f);

            GUI.color = Color.white;
            if (fullView)
            {
                string title = (isVisited || isCurrent || room.isBoss) ? room.displayName : "???";
                GUI.Label(cell, title, roomCodeStyle);
            }
            else if (room.isBoss)
            {
                GUI.Label(cell, "BOSS", roomCodeStyle);
            }
            else if (isCurrent)
            {
                GUI.Label(cell, "YOU", roomCodeStyle);
            }
        }

        GUI.color = prev;
    }

    void DrawAbilityBadges()
    {
        GameSession session = GameSession.Instance;
        if (session == null)
            return;

        var badges = new List<string>();
        if (session.HasDash)
            badges.Add($"DASH [{GameKeybinds.GetDisplayName(GameAction.Dash)}]");
        if (session.HasDoubleJump)
            badges.Add($"2x JUMP [{GameKeybinds.GetDisplayName(GameAction.Jump)}]");
        if (GameSession.Config != null && GameSession.Config.oldKey != null &&
            session.Inventory.GetCount(GameSession.Config.oldKey) > 0)
            badges.Add("ABYSSAL KEY");

        if (badges.Count == 0)
            return;

        float x = Screen.width - 214f;
        float y = 176f;
        Color prev = GUI.color;
        foreach (string badge in badges)
        {
            Rect r = new Rect(x, y, 198f, 22f);
            GUI.color = new Color(0.05f, 0.11f, 0.16f, 0.85f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            DrawOutline(r, new Color(0.4f, 0.85f, 0.92f, 0.7f), 1f);
            GUI.color = Color.white;
            GUI.Label(r, badge, badgeStyle);
            y += 26f;
        }
        GUI.color = prev;
    }

    void DrawAreaBanner()
    {
        float remaining = areaBannerUntil - Time.unscaledTime;
        if (remaining <= 0f || string.IsNullOrEmpty(areaBannerText))
            return;

        float alpha = Mathf.Clamp01(remaining * 1.4f);
        Color prev = GUI.color;
        Rect r = new Rect((Screen.width - 360f) * 0.5f, 22f, 360f, 38f);
        GUI.color = new Color(0.03f, 0.06f, 0.1f, 0.82f * alpha);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        DrawOutline(r, new Color(0.55f, 0.88f, 0.96f, 0.85f * alpha), 1.5f);
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.Label(r, areaBannerText.ToUpperInvariant(), bannerStyle);
        GUI.color = prev;
    }

    void DrawToast()
    {
        float remaining = toastUntil - Time.unscaledTime;
        if (remaining <= 0f || string.IsNullOrEmpty(toastText))
            return;

        float alpha = Mathf.Clamp01(remaining * 1.5f);
        Vector2 size = toastStyle.CalcSize(new GUIContent(toastText)) + new Vector2(36f, 18f);
        Rect r = new Rect((Screen.width - size.x) * 0.5f, 70f, size.x, size.y);
        Color prev = GUI.color;
        GUI.color = new Color(0.06f, 0.1f, 0.16f, 0.92f * alpha);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        DrawOutline(r, new Color(0.95f, 0.78f, 0.35f, 0.95f * alpha), 1.5f);
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.Label(r, toastText, toastStyle);
        GUI.color = prev;
    }

    static bool IsRoomVisible(RoomNode room, HashSet<string> visited)
    {
        return room.isBoss || (visited != null && visited.Contains(room.sceneName));
    }

    static bool IsAdjacentToVisited(RoomNode room, HashSet<string> visited)
    {
        if (visited == null || room.neighbors == null)
            return false;

        foreach (string neighbor in room.neighbors)
        {
            if (visited.Contains(neighbor))
                return true;
        }
        return false;
    }

    static Rect CellRect(float originX, float originY, float cellW, float cellH, float gapX, float gapY, int gx, int gy)
    {
        // gridY: 2 is top row, 0 is bottom row
        int rowFromTop = 2 - gy;
        return new Rect(
            originX + gx * (cellW + gapX),
            originY + rowFromTop * (cellH + gapY),
            cellW,
            cellH);
    }

    static Vector2 CellCenter(float originX, float originY, float cellW, float cellH, float gapX, float gapY, int gx, int gy)
    {
        Rect r = CellRect(originX, originY, cellW, cellH, gapX, gapY, gx, gy);
        return r.center;
    }

    static void DrawConnector(Vector2 a, Vector2 b, float thickness)
    {
        float xMin = Mathf.Min(a.x, b.x) - thickness * 0.5f;
        float yMin = Mathf.Min(a.y, b.y) - thickness * 0.5f;
        float w = Mathf.Abs(b.x - a.x) + thickness;
        float h = Mathf.Abs(b.y - a.y) + thickness;
        GUI.DrawTexture(new Rect(xMin, yMin, w, h), Texture2D.whiteTexture);
    }

    static void DrawOutline(Rect r, Color color, float t)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), Texture2D.whiteTexture);
    }

    void EnsureStyles()
    {
        if (bannerStyle != null)
            return;

        bannerStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.88f, 0.96f, 1f) }
        };
        toastStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1f, 0.94f, 0.72f) }
        };
        labelStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.76f, 0.9f, 0.96f) }
        };
        badgeStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.82f, 0.96f, 1f) }
        };
        roomCodeStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 10,
            fontStyle = FontStyle.Bold,
            wordWrap = true,
            normal = { textColor = Color.white }
        };
    }
}
