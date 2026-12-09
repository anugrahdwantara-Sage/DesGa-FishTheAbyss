using UnityEngine;

public class BossChain : MonoBehaviour
{
    [SerializeField] Transform head;
    [SerializeField] Transform[] segments; // Neck to tail, in descending segment order.
    [SerializeField, Min(0f)] float swimAmplitude = 12f;
    [SerializeField, Min(0f)] float swimFrequency = 0.32f;
    [SerializeField] float swimSpeed = 3f;
    [SerializeField, Range(0f, 1f)] float tailDamping = 0.6f;
    [SerializeField, Min(0f)] float followRate = 16f;
    [SerializeField, Range(0f, 1f)] float movementLag = 0.55f;
    [SerializeField, Range(0f, 90f)] float maxLagAngle = 50f;
    [SerializeField, Min(0f)] float limpDamping = 4f;
    [SerializeField, Min(1)] int coilSegments = 8;
    [SerializeField] float coilAngle = 52f;
    [SerializeField, Min(2)] int slamSegments = 16;
    [SerializeField] float slamAngle = 115f;

    Vector2[] links;
    float[] angles;
    bool hasPose;

    public Transform Head => head;
    public Transform Tail => segments[segments.Length - 1];

    void Awake()
    {
        links = new Vector2[segments.Length];
        angles = new float[segments.Length];
        Vector2 previous = head.localPosition;
        for (int i = 0; i < segments.Length; i++)
        {
            Vector2 pivot = segments[i].localPosition;
            links[i] = pivot - previous;
            previous = pivot;
        }
    }

    public void Pose(Vector2 worldHead, float swim, float coil, float slam, bool limp)
    {
        head.position = worldHead;
        Vector2 pivot = head.localPosition;
        float blend = 1f - Mathf.Exp(-(limp ? limpDamping : followRate) * Time.deltaTime);
        int tailStart = Mathf.Max(0, segments.Length - slamSegments);

        for (int i = 0; i < segments.Length; i++)
        {
            float tailProgress = (float)i / (segments.Length - 1);
            float wave = Mathf.Sin(Time.time * swimSpeed - i * swimFrequency) *
                swimAmplitude * Mathf.Lerp(1f, tailDamping, tailProgress) * swim;
            float neck = Mathf.Sin(i * 2f * Mathf.PI / coilSegments) *
                Mathf.Clamp01(1f - (float)i / coilSegments) * coilAngle * coil;
            float tail = Mathf.Clamp01((float)(i - tailStart) / (segments.Length - 1 - tailStart));
            float target = limp ? 0f : wave + neck - tail * slamAngle * slam;
            if (hasPose && !limp && links[i].sqrMagnitude > 0f)
            {
                Vector2 desired = Quaternion.Euler(0f, 0f, target) * links[i];
                Vector2 trailing = (Vector2)segments[i].localPosition - pivot;
                float lag = Vector2.SignedAngle(desired, trailing);
                target += Mathf.Clamp(lag, -maxLagAngle, maxLagAngle) * movementLag;
            }

            angles[i] = Mathf.LerpAngle(angles[i], target, blend);
            Quaternion tangent = Quaternion.Euler(0f, 0f, angles[i]);
            pivot += (Vector2)(tangent * links[i]);
            segments[i].localPosition = pivot;
            // Each sprite already follows its rest tangent in the reference pose.
            segments[i].localRotation = tangent;
        }
        hasPose = true;
    }
}
