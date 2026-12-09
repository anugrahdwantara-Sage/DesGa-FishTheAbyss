using UnityEngine;

public class BossHead : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] SpriteRenderer head;
    [SerializeField] SpriteRenderer jaw;
    [SerializeField] SpriteRenderer clipRenderer;
    [SerializeField] int biteFrames;
    [SerializeField] int spitFrames;
    [SerializeField] int deathFrames = 12;

    static readonly int BiteState = Animator.StringToHash("Base Layer.Bite");
    static readonly int SpitState = Animator.StringToHash("Base Layer.Spit");
    static readonly int DeathState = Animator.StringToHash("Base Layer.Death");
    int previousState;
    int previousFrame = -1;

    public int BiteFrames => biteFrames;
    public int SpitFrames => spitFrames;
    public int DeathFrames => deathFrames;

    void Awake()
    {
        animator.speed = 0f;
    }

    public void ShowStatic()
    {
        head.enabled = jaw.enabled = true;
        clipRenderer.enabled = false;
        previousFrame = -1;
    }

    public void ShowBite(int frame) => Sample(BiteState, frame, biteFrames);
    public void ShowSpit(int frame) => Sample(SpitState, frame, spitFrames);
    public void ShowDeath(int frame) => Sample(DeathState, frame, deathFrames);

    void Sample(int state, int frame, int count)
    {
        if (count == 0)
            return;

        frame = Mathf.Clamp(frame, 0, count - 1);
        if (previousState == state && previousFrame == frame)
            return;

        head.enabled = jaw.enabled = false;
        clipRenderer.enabled = true;
        previousState = state;
        previousFrame = frame;
        animator.Play(state, 0, (frame + 0.5f) / count);
        animator.Update(0f);
    }
}
