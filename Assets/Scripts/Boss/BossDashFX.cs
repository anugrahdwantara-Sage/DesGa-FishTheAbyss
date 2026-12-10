using UnityEngine;

public class BossDashFX : MonoBehaviour
{
    [Header("Renderers")]
    [SerializeField] SpriteRenderer telegraphRenderer;
    [SerializeField] SpriteRenderer burstRenderer;
    [SerializeField] SpriteRenderer trailRenderer;

    [Header("Sprites")]
    [SerializeField] Sprite[] telegraphFrames;
    [SerializeField] Sprite[] burstFrames;
    [SerializeField] Sprite[] trailLoopFrames;
    [SerializeField] Sprite[] trailFadeFrames;

    [Header("Timings (seconds per frame)")]
    [SerializeField, Min(0.01f)] float telegraphFrameDuration = 0.08f;
    [SerializeField, Min(0.01f)] float burstFrameDuration = 0.06f;
    [SerializeField, Min(0.01f)] float trailLoopFrameDuration = 0.05f;
    [SerializeField, Min(0.01f)] float trailFadeFrameDuration = 0.06f;

    [Header("Trail Sizing")]
    [SerializeField, Min(0.1f)] float trailThicknessScale = 1.05f;

    float burstTimer = -1f;
    float trailTimer;
    float activeTrailLength = 6f;
    bool trailLoopActive;
    bool trailFadeActive;

    public bool IsTrailVisibleIn(Rect view)
    {
        if (trailRenderer == null || !trailRenderer.enabled)
            return false;

        Bounds b = trailRenderer.bounds;
        return b.max.x >= view.xMin && b.min.x <= view.xMax &&
               b.max.y >= view.yMin && b.min.y <= view.yMax;
    }

    void Awake()
    {
        StopAll();
    }

    void Update()
    {
        if (burstTimer >= 0f && burstRenderer != null)
        {
            burstTimer += Time.deltaTime;
            int frame = Mathf.FloorToInt(burstTimer / burstFrameDuration);
            if (frame >= burstFrames.Length)
            {
                burstTimer = -1f;
                burstRenderer.enabled = false;
            }
            else
            {
                burstRenderer.sprite = burstFrames[frame];
            }
        }

        if (trailLoopActive && trailRenderer != null && trailLoopFrames.Length > 0)
        {
            trailTimer += Time.deltaTime;
            int frame = Mathf.FloorToInt(trailTimer / trailLoopFrameDuration) % trailLoopFrames.Length;
            trailRenderer.sprite = trailLoopFrames[frame];
            ApplyTrailSize(trailLoopFrames[frame]);
        }
        else if (trailFadeActive && trailRenderer != null)
        {
            trailTimer += Time.deltaTime;
            int frame = Mathf.FloorToInt(trailTimer / trailFadeFrameDuration);
            if (frame >= trailFadeFrames.Length)
            {
                trailFadeActive = false;
                trailRenderer.enabled = false;
            }
            else
            {
                trailRenderer.sprite = trailFadeFrames[frame];
                ApplyTrailSize(trailFadeFrames[frame]);
            }
        }
    }

    public void ShowTelegraph(Vector2 worldPos, Vector2 direction, float elapsed)
    {
        if (telegraphRenderer == null || telegraphFrames.Length == 0)
            return;

        ApplyOrientation(telegraphRenderer.transform, worldPos, direction, 1f);
        int frame = Mathf.FloorToInt(Mathf.Max(0f, elapsed) / telegraphFrameDuration) % telegraphFrames.Length;
        telegraphRenderer.sprite = telegraphFrames[frame];
        telegraphRenderer.enabled = true;
    }

    public void HideTelegraph()
    {
        if (telegraphRenderer != null)
            telegraphRenderer.enabled = false;
    }

    public void PlayBurst(Vector2 worldPos, Vector2 direction)
    {
        if (burstRenderer == null || burstFrames.Length == 0)
            return;

        ApplyOrientation(burstRenderer.transform, worldPos, direction, 1f);
        burstTimer = 0f;
        burstRenderer.sprite = burstFrames[0];
        burstRenderer.enabled = true;
    }

    public void StartTrail(Vector2 headWorldPos, Vector2 direction, float bodyLength)
    {
        if (trailRenderer == null || trailLoopFrames.Length == 0)
            return;

        activeTrailLength = Mathf.Max(0.5f, bodyLength);
        trailLoopActive = true;
        trailFadeActive = false;
        trailTimer = 0f;
        trailRenderer.drawMode = SpriteDrawMode.Tiled;
        trailRenderer.sprite = trailLoopFrames[0];
        ApplyTrailSize(trailLoopFrames[0]);
        ApplyOrientation(trailRenderer.transform, headWorldPos, direction, trailThicknessScale);
        trailRenderer.enabled = true;
    }

    public void UpdateTrail(Vector2 headWorldPos, Vector2 direction)
    {
        if (trailRenderer == null || !trailLoopActive)
            return;

        ApplyOrientation(trailRenderer.transform, headWorldPos, direction, trailThicknessScale);
    }

    public void StopTrail(bool playFade)
    {
        trailLoopActive = false;
        if (trailRenderer == null)
            return;

        if (playFade && trailFadeFrames.Length > 0 && trailRenderer.enabled)
        {
            trailFadeActive = true;
            trailTimer = 0f;
            trailRenderer.sprite = trailFadeFrames[0];
            ApplyTrailSize(trailFadeFrames[0]);
        }
        else
        {
            trailFadeActive = false;
            trailRenderer.enabled = false;
        }
    }

    public void StopAll()
    {
        burstTimer = -1f;
        trailLoopActive = false;
        trailFadeActive = false;
        if (telegraphRenderer != null)
            telegraphRenderer.enabled = false;
        if (burstRenderer != null)
            burstRenderer.enabled = false;
        if (trailRenderer != null)
            trailRenderer.enabled = false;
    }

    void ApplyTrailSize(Sprite sprite)
    {
        if (sprite == null)
            return;

        float height = sprite.rect.height / Mathf.Max(1f, sprite.pixelsPerUnit);
        trailRenderer.size = new Vector2(activeTrailLength, height);
    }

    static void ApplyOrientation(Transform target, Vector2 worldPos, Vector2 direction, float scaleY)
    {
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.right;
        else
            direction.Normalize();

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float flipY = direction.x < 0f ? -1f : 1f;
        target.SetPositionAndRotation(worldPos, Quaternion.Euler(0f, 0f, angle));
        target.localScale = new Vector3(1f, flipY * scaleY, 1f);
    }
}
