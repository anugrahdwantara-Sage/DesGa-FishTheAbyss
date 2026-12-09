using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(120)]
public class BossArena : MonoBehaviour
{
    public const string SceneName = "BossArena";
    public const string BossDefeatedFlag = "BossDefeated";

    [SerializeField] Boss bossPrefab;
    [SerializeField] Transform bossSpawnPoint;
    [SerializeField] Camera arenaCamera;
    [SerializeField] GameObject barrier;
    [SerializeField] GameObject returnPortal;
    [SerializeField] Transform leftFishingSpawn;
    [SerializeField] Transform rightFishingSpawn;
    [SerializeField] GameObject fishingEnemyTemplate;
    [SerializeField] Rect roomBounds = new Rect(-27f, -6.5f, 54f, 19f);
    [SerializeField] Rect swimBounds = new Rect(-8.5f, -0.7f, 17f, 2.2f);
    [SerializeField] Rect headReach = new Rect(-13f, -0.7f, 26f, 6.8f);
    [SerializeField] Transform[] parallaxBackgrounds;
    [SerializeField, Range(0f, 1f)] float parallax = 0.14f;
    [SerializeField, Min(0f)] float shakeDuration = 0.21f;
    [SerializeField, Min(0f)] float shakeDistance = 0.18f;
    [SerializeField, Min(0)] int pixelsPerUnit = 100;

    enum Fight { Ready, Active, Won }
    Fight fight;
    Boss boss;
    CharMovement movement;
    CharacterHealth player;
    Vector3[] backgroundStarts;
    float shakeEnds;
    float introCameraBlend;

    public bool IsBossIntroRunning => fight == Fight.Active && boss != null && boss.IsEmerging;

    void Start()
    {
        foreach (CharMovement candidate in FindObjectsByType<CharMovement>())
        {
            movement = candidate;
            if (candidate.gameObject.scene != gameObject.scene)
                break; // The scene-loading portal brought the current player with it.
        }

        if (movement != null)
        {
            player = movement.GetComponent<CharacterHealth>();
            movement.SetArenaFishingSpawns(leftFishingSpawn, rightFishingSpawn, fishingEnemyTemplate, this);
        }
        backgroundStarts = new Vector3[parallaxBackgrounds.Length];
        for (int i = 0; i < parallaxBackgrounds.Length; i++)
            backgroundStarts[i] = parallaxBackgrounds[i].position;

        if (GameSession.Instance != null && GameSession.Instance.flags.Contains(BossDefeatedFlag))
        {
            fight = Fight.Won;
            if (barrier != null)
                barrier.SetActive(false);
            if (returnPortal != null)
                returnPortal.SetActive(true);
        }
    }

    public bool TryCatchBoss(CharMovement character, Transform fishingSpawn)
    {
        if (fight != Fight.Ready || character != movement || player == null ||
            (fishingSpawn != leftFishingSpawn && fishingSpawn != rightFishingSpawn))
            return false;

        if (GameSession.Instance != null && GameSession.Instance.flags.Contains(BossDefeatedFlag))
            return false;

        Vector3 spawnPosition = bossSpawnPoint.position;
        boss = Instantiate(bossPrefab, spawnPosition, Quaternion.identity);
        boss.Defeated += Finish;
        boss.WaterImpact += Shake;
        fight = Fight.Active;
        barrier.SetActive(true);
        returnPortal.SetActive(false);
        boss.Begin(player, spawnPosition, swimBounds, headReach);
        return true;
    }

    void LateUpdate()
    {
        Vector3 position = arenaCamera.transform.position;
        if (fight == Fight.Active)
        {
            introCameraBlend = Mathf.MoveTowards(introCameraBlend, boss.IsEmerging ? 1f : 0f, 4f * Time.deltaTime);
            if (introCameraBlend > 0f && movement != null)
            {
                float midpoint = (movement.transform.position.x + bossSpawnPoint.position.x) * 0.5f;
                position.x = Mathf.Lerp(position.x, midpoint, introCameraBlend);
            }
            float shake = Mathf.Clamp01((shakeEnds - Time.time) / Mathf.Max(0.01f, shakeDuration));
            if (shake > 0f)
            {
                position.x += Mathf.Sin(Time.time * 93f) * shake * shakeDistance;
                position.y += Mathf.Cos(Time.time * 117f) * shake * shakeDistance;
            }
            float halfHeight = arenaCamera.orthographicSize;
            position.x = Confine(position.x, roomBounds.xMin, roomBounds.xMax, halfHeight * arenaCamera.aspect);
            position.y = Confine(position.y, roomBounds.yMin, roomBounds.yMax, halfHeight);
        }

        if (pixelsPerUnit > 0)
        {
            position.x = Mathf.Round(position.x * pixelsPerUnit) / pixelsPerUnit;
            position.y = Mathf.Round(position.y * pixelsPerUnit) / pixelsPerUnit;
        }
        arenaCamera.transform.position = position;

        Vector2 parallaxOffset = ((Vector2)position - roomBounds.center) * parallax;
        for (int i = 0; i < parallaxBackgrounds.Length; i++)
            parallaxBackgrounds[i].position = backgroundStarts[i] + (Vector3)parallaxOffset;
    }

    void Shake()
    {
        shakeEnds = Time.time + shakeDuration;
    }

    void Finish()
    {
        fight = Fight.Won;
        if (GameSession.Instance != null)
        {
            GameSession.Instance.flags.Add(BossDefeatedFlag);
            GameSession.Instance.GrantBossDefeatedLoot();
        }
        barrier.SetActive(false);
        returnPortal.SetActive(true);
    }

    void OnGUI()
    {
        if (fight != Fight.Active || Event.current.type != EventType.Repaint)
            return;

        float width = Mathf.Min(460f, Screen.width * 0.62f);
        Rect border = new Rect((Screen.width - width) * 0.5f, 24f, width, 14f);
        Color previous = GUI.color;
        GUI.color = new Color(0.04f, 0.06f, 0.1f);
        GUI.DrawTexture(border, Texture2D.whiteTexture);
        Rect fill = new Rect(border.x + 2f, border.y + 2f,
            (border.width - 4f) * boss.CurrentHealth / boss.MaxHealth, border.height - 4f);
        GUI.color = new Color(0.91f, 0.58f, 0.28f);
        GUI.DrawTexture(fill, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    static float Confine(float value, float min, float max, float halfSize)
    {
        return 2f * halfSize < max - min ? Mathf.Clamp(value, min + halfSize, max - halfSize) : (min + max) * 0.5f;
    }
}
