using UnityEngine;

[DefaultExecutionOrder(150)]
public class BossPixelCamera : MonoBehaviour
{
    public const int ArtLayer = 30;

    [SerializeField] Camera sourceCamera;
    [SerializeField] Camera bossCamera;
    [SerializeField] MeshRenderer composite;
    [SerializeField, Min(1)] int pixelsPerUnit = 100;
    [SerializeField] int submergedSortingOrder = 2;
    [SerializeField] int airborneSortingOrder = 5;

    RenderTexture texture;
    MaterialPropertyBlock properties;
    int originalMask;

    public void SetSubmerged(bool submerged)
    {
        if (composite != null)
            composite.sortingOrder = submerged ? submergedSortingOrder : airborneSortingOrder;
    }

    void OnEnable()
    {
        originalMask = sourceCamera.cullingMask;
        sourceCamera.cullingMask &= ~(1 << ArtLayer);
        bossCamera.cullingMask = 1 << ArtLayer;
        bossCamera.enabled = true;
        composite.enabled = true;
        properties = new MaterialPropertyBlock();
    }

    void LateUpdate()
    {
        float unitsHigh = 2f * sourceCamera.orthographicSize;
        int height = Mathf.Max(1, Mathf.CeilToInt(unitsHigh * pixelsPerUnit));
        int width = Mathf.Max(1, Mathf.CeilToInt(unitsHigh * sourceCamera.aspect * pixelsPerUnit));
        if (texture == null || texture.width != width || texture.height != height)
        {
            ReleaseTexture();
            texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                name = "Boss Pixel Buffer",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1
            };
            bossCamera.targetTexture = texture;
            properties.SetTexture("_MainTex", texture);
            composite.SetPropertyBlock(properties);
        }

        // Snap the lower-left edges of the buffer to the art-pixel grid.
        float halfWidth = width * 0.5f / pixelsPerUnit;
        float halfHeight = height * 0.5f / pixelsPerUnit;
        Vector3 position = sourceCamera.transform.position;
        position.x = Mathf.Round((position.x - halfWidth) * pixelsPerUnit) / pixelsPerUnit + halfWidth;
        position.y = Mathf.Round((position.y - halfHeight) * pixelsPerUnit) / pixelsPerUnit + halfHeight;
        bossCamera.transform.SetPositionAndRotation(position, sourceCamera.transform.rotation);
        bossCamera.orthographicSize = halfHeight;
        bossCamera.aspect = (float)width / height;
        composite.transform.SetPositionAndRotation(new Vector3(position.x, position.y, 2f),
            sourceCamera.transform.rotation);
        composite.transform.localScale = new Vector3(2f * halfWidth, 2f * halfHeight, 1f);
    }

    void OnDisable()
    {
        if (sourceCamera != null)
            sourceCamera.cullingMask = originalMask;
        if (bossCamera != null)
            bossCamera.enabled = false;
        if (composite != null)
            composite.enabled = false;
        ReleaseTexture();
    }

    void ReleaseTexture()
    {
        if (texture == null)
            return;

        if (bossCamera != null)
            bossCamera.targetTexture = null;
        texture.Release();
        Destroy(texture);
        texture = null;
    }
}
