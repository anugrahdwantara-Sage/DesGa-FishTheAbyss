using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Single health vessel view. Supports optional Animator (triggers: Lose, Refill, Appear;
/// looping Idle state) or procedural placeholder animations using unscaled time.
/// </summary>
public class HealthDropView : MonoBehaviour
{
    [SerializeField] Image iconImage;
    [SerializeField] Sprite fullSprite;
    [SerializeField] Sprite emptySprite;
    [SerializeField] Animator optionalAnimator;

    static readonly int LoseTrigger = Animator.StringToHash("Lose");
    static readonly int RefillTrigger = Animator.StringToHash("Refill");
    static readonly int AppearTrigger = Animator.StringToHash("Appear");

    Coroutine activeAnim;
    bool isFull;

    void Awake()
    {
        if (iconImage == null)
            iconImage = GetComponent<Image>();
        if (optionalAnimator == null)
            optionalAnimator = GetComponent<Animator>();
    }

    public void ConfigureSprites(Sprite full, Sprite empty)
    {
        fullSprite = full;
        emptySprite = empty;
    }

    public void SetStateImmediate(bool full)
    {
        StopActiveAnimation();
        isFull = full;
        ApplySpriteAndDefaultVisual();
    }

    public void PlayAppear(bool full)
    {
        StopActiveAnimation();
        isFull = full;
        ApplySpriteAndDefaultVisual();

        if (HasAnimatorController())
        {
            optionalAnimator.SetTrigger(AppearTrigger);
            return;
        }

        activeAnim = StartCoroutine(AnimateAppear());
    }

    public void PlayLose()
    {
        StopActiveAnimation();
        isFull = false;

        if (HasAnimatorController())
        {
            if (iconImage != null)
                iconImage.sprite = emptySprite;
            optionalAnimator.SetTrigger(LoseTrigger);
            return;
        }

        activeAnim = StartCoroutine(AnimateLose());
    }

    public void PlayRefill()
    {
        StopActiveAnimation();
        isFull = true;

        if (HasAnimatorController())
        {
            if (iconImage != null)
                iconImage.sprite = fullSprite;
            optionalAnimator.SetTrigger(RefillTrigger);
            return;
        }

        activeAnim = StartCoroutine(AnimateRefill());
    }

    bool HasAnimatorController()
    {
        return optionalAnimator != null && optionalAnimator.runtimeAnimatorController != null;
    }

    void ApplySpriteAndDefaultVisual()
    {
        if (iconImage != null)
        {
            iconImage.sprite = isFull ? fullSprite : emptySprite;
            iconImage.color = Color.white;
        }
        transform.localScale = Vector3.one;
    }

    void StopActiveAnimation()
    {
        if (activeAnim != null)
        {
            StopCoroutine(activeAnim);
            activeAnim = null;
        }
    }

    IEnumerator AnimateAppear()
    {
        transform.localScale = Vector3.zero;
        yield return ScaleOverTime(Vector3.zero, Vector3.one * 1.15f, 0.18f);
        yield return ScaleOverTime(Vector3.one * 1.15f, Vector3.one, 0.12f);
        activeAnim = null;
    }

    IEnumerator AnimateLose()
    {
        if (iconImage != null)
        {
            iconImage.sprite = fullSprite;
            iconImage.color = new Color(1.35f, 1.35f, 1.35f, 1f);
        }

        yield return ScaleOverTime(Vector3.one, Vector3.one * 1.25f, 0.08f);

        if (iconImage != null)
        {
            iconImage.sprite = emptySprite;
            iconImage.color = Color.white;
        }

        yield return ScaleOverTime(Vector3.one * 1.25f, Vector3.one, 0.12f);
        activeAnim = null;
    }

    IEnumerator AnimateRefill()
    {
        if (iconImage != null)
        {
            iconImage.sprite = fullSprite;
            iconImage.color = Color.white;
        }

        transform.localScale = Vector3.one * 0.8f;
        yield return ScaleOverTime(Vector3.one * 0.8f, Vector3.one * 1.1f, 0.14f);
        yield return ScaleOverTime(Vector3.one * 1.1f, Vector3.one, 0.11f);
        activeAnim = null;
    }

    IEnumerator ScaleOverTime(Vector3 from, Vector3 to, float duration)
    {
        if (duration <= 0f)
        {
            transform.localScale = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.localScale = Vector3.LerpUnclamped(from, to, t);
            yield return null;
        }

        transform.localScale = to;
    }

    void OnDisable()
    {
        StopActiveAnimation();
        transform.localScale = Vector3.one;
        if (iconImage != null)
            iconImage.color = Color.white;
    }
}
