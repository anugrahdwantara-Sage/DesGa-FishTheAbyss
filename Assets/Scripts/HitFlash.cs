using UnityEngine;

[DisallowMultipleComponent]
public class HitFlash : MonoBehaviour
{
    [SerializeField, Min(0f)] float duration = 0.1f;
    [SerializeField] Color flashColor = Color.white;

    static readonly int FlashAmount = Shader.PropertyToID("_FlashAmount");
    static readonly int FlashColor = Shader.PropertyToID("_FlashColor");

    SpriteRenderer[] renderers;
    MaterialPropertyBlock properties;
    float remaining;

    void Awake()
    {
        Initialize();
    }

    void Initialize()
    {
        properties = new MaterialPropertyBlock();
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
    }

    public void Flash()
    {
        if (!isActiveAndEnabled || duration <= 0f)
            return;

        if (properties == null || renderers == null)
            Initialize();
        remaining = duration;
        SetAmount(1f);
    }

    void Update()
    {
        if (remaining <= 0f)
            return;

        remaining = Mathf.Max(0f, remaining - Time.deltaTime);
        SetAmount(duration > 0f ? remaining / duration : 0f);
    }

    void OnDisable()
    {
        remaining = 0f;
        if (properties != null)
            SetAmount(0f);
    }

    void SetAmount(float amount)
    {
        foreach (SpriteRenderer sprite in renderers)
        {
            if (sprite == null)
                continue;

            sprite.GetPropertyBlock(properties);
            properties.SetFloat(FlashAmount, amount);
            properties.SetColor(FlashColor, flashColor);
            sprite.SetPropertyBlock(properties);
        }
    }
}
