using UnityEngine;

/// <summary>Generates lightweight hit sounds at runtime so no imported audio asset is required.</summary>
public sealed class HitSound : MonoBehaviour
{
    static HitSound instance;
    AudioSource source;
    AudioClip attackClip;
    AudioClip hurtClip;
    const int SampleRate = 22050;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    public static void PlayAttack(Vector3 position) => EnsureInstance().Play(EnsureInstance().attackClip, position);
    public static void PlayHurt(Vector3 position) => EnsureInstance().Play(EnsureInstance().hurtClip, position);

    static HitSound EnsureInstance()
    {
        if (instance != null)
            return instance;

        GameObject go = new GameObject("HitSound");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<HitSound>();
        return instance;
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        attackClip = MakeClip("Attack Hit", 0.095f, 720f, 145f, 0.42f);
        hurtClip = MakeClip("Damage Hit", 0.14f, 210f, 72f, 0.58f);
    }

    void Play(AudioClip clip, Vector3 position)
    {
        if (clip == null)
            return;
        transform.position = position;
        source.PlayOneShot(clip);
    }

    static AudioClip MakeClip(string clipName, float duration, float startFrequency, float endFrequency, float volume)
    {
        int count = Mathf.CeilToInt(SampleRate * duration);
        float[] samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)SampleRate;
            float normalized = i / (float)count;
            float frequency = Mathf.Lerp(startFrequency, endFrequency, normalized);
            float envelope = Mathf.Pow(1f - normalized, 2.4f);
            float grit = Mathf.Sin(2f * Mathf.PI * frequency * t);
            float transient = (i < 90 ? Random.Range(-0.35f, 0.35f) : 0f);
            samples[i] = (grit + transient) * envelope * volume;
        }

        AudioClip clip = AudioClip.Create(clipName, count, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
