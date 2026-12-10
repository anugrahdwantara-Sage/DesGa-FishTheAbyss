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
    [SerializeField, Min(0f)] float tailTipLength = 0.7f;

    Vector2[] links;
    float[] linkLengths;
    float[] straightOffsets;
    float[] angles;
    bool hasPose;
    float totalChainLength;

    public Transform Head => head;
    public Transform Tail => segments[segments.Length - 1];
    public float BodyLength => totalChainLength + tailTipLength;

    void Awake()
    {
        links = new Vector2[segments.Length];
        linkLengths = new float[segments.Length];
        straightOffsets = new float[segments.Length];
        angles = new float[segments.Length];
        Vector2 previous = head.localPosition;
        totalChainLength = 0f;
        for (int i = 0; i < segments.Length; i++)
        {
            Vector2 pivot = segments[i].localPosition;
            Vector2 delta = pivot - previous;
            links[i] = delta;
            linkLengths[i] = delta.magnitude;
            if (linkLengths[i] > 0.0001f)
            {
                float restAngle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                straightOffsets[i] = Mathf.DeltaAngle(restAngle, 180f);
                totalChainLength += linkLengths[i];
            }
            previous = pivot;
        }
        if (segments.Length > 1)
            straightOffsets[0] = straightOffsets[1];
    }

    public void Pose(Vector2 worldHead, float swim, float coil, float slam, bool limp,
        float straight = 0f, float headTiltDegrees = 0f)
    {
        straight = Mathf.Clamp01(straight);
        head.position = worldHead;
        head.localRotation = Quaternion.Euler(0f, 0f, headTiltDegrees);
        Vector2 pivot = head.localPosition;
        float blend = 1f - Mathf.Exp(-(limp ? limpDamping : followRate) * Time.deltaTime);
        int tailStart = Mathf.Max(0, segments.Length - slamSegments);
        Vector2 straightDir = Quaternion.Euler(0f, 0f, headTiltDegrees) * Vector2.left;

        for (int i = 0; i < segments.Length; i++)
        {
            float tailProgress = (float)i / (segments.Length - 1);
            float wave = Mathf.Sin(Time.time * swimSpeed - i * swimFrequency) *
                swimAmplitude * Mathf.Lerp(1f, tailDamping, tailProgress) * swim * (1f - straight);
            float neck = Mathf.Sin(i * 2f * Mathf.PI / coilSegments) *
                Mathf.Clamp01(1f - (float)i / coilSegments) * coilAngle * coil * (1f - straight);
            float tail = Mathf.Clamp01((float)(i - tailStart) / (segments.Length - 1 - tailStart));
            float target = limp ? 0f : wave + neck - tail * slamAngle * slam * (1f - straight);
            if (hasPose && !limp && straight < 0.99f && links[i].sqrMagnitude > 0f)
            {
                Vector2 desired = Quaternion.Euler(0f, 0f, target) * links[i];
                Vector2 trailing = (Vector2)segments[i].localPosition - pivot;
                float lag = Vector2.SignedAngle(desired, trailing);
                target += Mathf.Clamp(lag, -maxLagAngle, maxLagAngle) * movementLag * (1f - straight);
            }

            angles[i] = Mathf.LerpAngle(angles[i], target, blend);
            Quaternion tangent = Quaternion.Euler(0f, 0f, angles[i]);
            Vector2 curvedLink = (Vector2)(tangent * links[i]);
            Vector2 straightLink = straightDir * linkLengths[i];
            pivot += Vector2.Lerp(curvedLink, straightLink, straight);
            segments[i].localPosition = pivot;

            float straightRotAngle = headTiltDegrees + straightOffsets[i];
            float finalRotAngle = straight > 0f
                ? Mathf.LerpAngle(angles[i], straightRotAngle, straight)
                : angles[i];
            // Each sprite already follows its rest tangent in the reference pose.
            segments[i].localRotation = Quaternion.Euler(0f, 0f, finalRotAngle);
        }
        hasPose = true;
    }

    public void SnapStraight(Vector2 worldHead, float headTiltDegrees = 0f)
    {
        head.position = worldHead;
        head.localRotation = Quaternion.Euler(0f, 0f, headTiltDegrees);
        Vector2 pivot = head.localPosition;
        Vector2 straightDir = Quaternion.Euler(0f, 0f, headTiltDegrees) * Vector2.left;

        for (int i = 0; i < segments.Length; i++)
        {
            angles[i] = 0f;
            pivot += straightDir * linkLengths[i];
            segments[i].localPosition = pivot;
            segments[i].localRotation = Quaternion.Euler(0f, 0f, headTiltDegrees + straightOffsets[i]);
        }
        hasPose = true;
    }
}
