using UnityEngine;

/// <summary>
/// Audience member (also used for jurors). Starts in <see cref="StartAnim"/> with a random offset/speed so a
/// full arena doesn't move in lockstep. Each clip has a Bool parameter of the same name:
/// set it true to play that clip, false to return to Sit_Cheer.
/// Tools > Character Animator Controller changes these in bulk (edit mode: start state, play mode: live).
/// </summary>
[RequireComponent(typeof(Animator))]
public class AudienceMember : MonoBehaviour
{
    public enum Anim { Sit_Cheer, Sit_Boo, Sit_BossHit, Cheer, Boo, BossHit }

    [SerializeField] Anim startAnim = Anim.Sit_Cheer;
    [SerializeField] Vector2 speedRange = new Vector2(0.85f, 1.15f);

    Animator animator;

    public Anim StartAnim { get => startAnim; set => startAnim = value; }

    // Forward push (world metres) already applied by Audience Optimizer > Seat Forward Offset,
    // so re-applying a new value only moves by the difference.
    [SerializeField, HideInInspector] float seatOffsetApplied;
    public float SeatOffsetApplied { get => seatOffsetApplied; set => seatOffsetApplied = value; }
    public Anim Current { get; private set; }
    public Animator Animator => animator != null ? animator : animator = GetComponent<Animator>();

    void Awake()
    {
        animator = GetComponent<Animator>();
    }

    void Start()
    {
        animator.speed = Random.Range(speedRange.x, speedRange.y);
        PlayOnly(startAnim);
        animator.Play(startAnim.ToString(), 0, Random.value);
    }

    public void SetAnim(Anim anim, bool value)
    {
        Animator.SetBool(anim.ToString(), value);
        if (value) Current = anim;
    }

    /// <summary>Turns every bool off, then turns on only the given one.</summary>
    public void PlayOnly(Anim anim)
    {
        foreach (Anim a in System.Enum.GetValues(typeof(Anim)))
            Animator.SetBool(a.ToString(), a == anim);
        Current = anim;
    }

    /// <summary>
    /// Like <see cref="PlayOnly"/> but blends over <paramref name="fadeSeconds"/> (e.g. a slower stand-up / sit-down
    /// than the controller's 0.2 s transitions). The bools are set too, so the state machine stays consistent.
    /// </summary>
    public void CrossFadeTo(Anim anim, float fadeSeconds, float normalizedOffset = 0f)
    {
        PlayOnly(anim);
        Animator.CrossFadeInFixedTime(anim.ToString(), fadeSeconds, 0, normalizedOffset * 0.5f);
    }

    public bool IsStanding => Current == Anim.Cheer || Current == Anim.Boo || Current == Anim.BossHit;

    /// <summary>Sitting clip that matches a (possibly standing) clip, e.g. Boo -> Sit_Boo. Used by the crowd cards.</summary>
    public static Anim ToSitting(Anim anim)
    {
        switch (anim)
        {
            case Anim.Cheer: return Anim.Sit_Cheer;
            case Anim.Boo: return Anim.Sit_Boo;
            case Anim.BossHit: return Anim.Sit_BossHit;
            default: return anim;
        }
    }
}
