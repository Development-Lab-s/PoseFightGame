using UnityEngine;

/// <summary>
/// Controls the flipbook crowd cards that fill the back seats.
/// All cards share one material, so switching the clip changes every back-row seat at once.
/// The atlas holds every audience variant x every baked clip; "Tools/Audience/Audience Optimizer" bakes it
/// and writes the clip list/lengths here.
/// </summary>
public class CrowdCards : MonoBehaviour
{
    public enum Clip { Sit_Cheer = 0, Sit_Boo = 1, Sit_BossHit = 2 }

    static readonly int ClipId = Shader.PropertyToID("_Clip");
    static readonly int ClipLengthId = Shader.PropertyToID("_ClipLength");

    [SerializeField] Material cardMaterial;
    [Tooltip("Clips in atlas order (index = _Clip value). Written by the atlas baker.")]
    [SerializeField] Clip[] bakedClips = { Clip.Sit_Cheer, Clip.Sit_Boo };
    [Tooltip("Loop length in seconds per baked clip.")]
    [SerializeField] float[] clipLengths = { 3f, 2f };

    public Material CardMaterial => cardMaterial;

    void OnEnable() => SetClip(Clip.Sit_Cheer);

    public bool HasClip(Clip clip) => System.Array.IndexOf(bakedClips, clip) >= 0;

    /// <summary>Plays the clip on every card. Clips that weren't baked fall back to Sit_Cheer.</summary>
    public void SetClip(Clip clip)
    {
        if (cardMaterial == null || bakedClips == null || bakedClips.Length == 0) return;
        int index = System.Array.IndexOf(bakedClips, clip);
        if (index < 0) index = 0;
        cardMaterial.SetFloat(ClipId, index);
        cardMaterial.SetFloat(ClipLengthId, index < clipLengths.Length ? clipLengths[index] : 2f);
    }

    /// <summary>Same as SetClip, from an audience animation (standing clips map to their sitting version).</summary>
    public void SetClip(AudienceMember.Anim anim)
    {
        var sit = AudienceMember.ToSitting(anim);
        if (System.Enum.TryParse(sit.ToString(), out Clip clip)) SetClip(clip);
    }

    public void SetBakedClips(Clip[] clips, float[] lengths)
    {
        bakedClips = clips;
        clipLengths = lengths;
    }

    void OnDisable() => SetClip(Clip.Sit_Cheer);
}
