using UnityEngine;

public class BossLaser : MonoBehaviour
{
    [SerializeField] SpriteRenderer charge;
    [SerializeField] SpriteRenderer muzzle;
    [SerializeField] SpriteRenderer beam;
    [SerializeField] SpriteRenderer impact;
    [SerializeField] BossAttackTrigger beamTrigger;
    [SerializeField] Sprite[] chargeFrames;
    [SerializeField] Sprite[] muzzleFrames;
    [SerializeField] Sprite[] loopFrames;
    [SerializeField] Sprite[] fadeFrames;
    [SerializeField] Sprite[] impactFrames;
    [SerializeField] LayerMask terrainMask = 1;
    [SerializeField] LayerMask playerMask = 1 << 6;
    [SerializeField, Min(0.1f)] float maxLength = 32f;
    [SerializeField, Min(0.01f)] float beamThickness = 0.34f;
    [SerializeField, Min(1f)] float effectFramesPerSecond = 20f;

    readonly RaycastHit2D[] hits = new RaycastHit2D[1];

    public bool IsReady => impactFrames.Length == 6 && loopFrames.Length == 8 &&
        chargeFrames.Length == 6 && muzzleFrames.Length == 4 && fadeFrames.Length == 3;
    public float FadeDuration => fadeFrames.Length / effectFramesPerSecond;

    public void Charge(Vector2 origin, Vector2 direction, float progress)
    {
        transform.SetPositionAndRotation(origin, DirectionRotation(direction));
        Draw(charge, chargeFrames, Mathf.FloorToInt(progress * chargeFrames.Length));
    }

    public void DrawBeam(Vector2 origin, Vector2 direction, float elapsed, bool fading)
    {
        transform.SetPositionAndRotation(origin, DirectionRotation(direction));
        charge.enabled = false;
        int tick = Mathf.FloorToInt(elapsed * effectFramesPerSecond);

        RaycastHit2D wall = Cast(origin, direction, terrainMask, maxLength);
        float length = wall.collider != null ? wall.distance : maxLength;
        RaycastHit2D player = Cast(origin, direction, playerMask, length);
        bool showImpact = player.collider != null || wall.collider != null;
        impact.transform.localPosition = Vector2.right *
            (player.collider != null ? player.distance : length);

        Draw(beam, fading ? fadeFrames : loopFrames, fading ? tick : tick % loopFrames.Length);
        beam.size = new Vector2(Mathf.Max(0.01f, length), beam.sprite.rect.height / beam.sprite.pixelsPerUnit);
        beam.transform.localPosition = Vector2.right * (length * 0.5f);
        beam.enabled = length > 0.01f;
        Draw(muzzle, muzzleFrames, tick);
        muzzle.enabled = !fading && tick < muzzleFrames.Length;
        if (showImpact)
            Draw(impact, impactFrames, tick % impactFrames.Length);
        impact.enabled = showImpact && !fading;

        BoxCollider2D trigger = (BoxCollider2D)beamTrigger.Hitbox;
        trigger.transform.localPosition = Vector2.right * (length * 0.5f);
        trigger.size = new Vector2(Mathf.Max(0.01f, length), beamThickness);
        trigger.enabled = !fading && length > 0.01f;
    }

    public void Stop()
    {
        charge.enabled = muzzle.enabled = beam.enabled = impact.enabled = false;
        beamTrigger.Hitbox.enabled = false;
    }

    RaycastHit2D Cast(Vector2 origin, Vector2 direction, LayerMask mask, float range)
    {
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(mask);
        return Physics2D.Raycast(origin, direction, filter, hits, range) > 0 ? hits[0] : default;
    }

    static Quaternion DirectionRotation(Vector2 direction)
    {
        return Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    static void Draw(SpriteRenderer target, Sprite[] frames, int index)
    {
        target.sprite = frames[Mathf.Clamp(index, 0, frames.Length - 1)];
        target.enabled = true;
    }
}
