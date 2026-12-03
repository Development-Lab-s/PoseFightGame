using _00_WorkFolder.SUH.Audience.Scripts;
using UnityEngine;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts.Data
{
    [CreateAssetMenu(fileName = "New Walkout Reaction SO", menuName = "SO/ArenaShow/Walkout Reaction", order = 0)]
    public sealed class WalkoutReactionSO : ScriptableObject
    {
        [field: SerializeField] public AudienceMember.Anim playerReaction { get; private set; } = AudienceMember.Anim.Cheer;
        [field: SerializeField] public AudienceMember.Anim bossReaction { get; private set; } = AudienceMember.Anim.Cheer;
        [field: SerializeField] public float bossBooChance { get; private set; }
        [field: SerializeField] public float radius { get; private set; } = 9f;
        [field: SerializeField] public float sitRadiusScale { get; private set; } = 1.35f;
        [field: SerializeField] public float standDelayMax { get; private set; } = .6f;
        [field: SerializeField] public float minStandTime { get; private set; } = 2.5f;
        [field: SerializeField] public float sitDelayMax { get; private set; } = 1.2f;
        [field: SerializeField] public float fadeTime { get; private set; } = .45f;
        [field: SerializeField] public float standForwardOffset { get; private set; } = .68f;
        [field: SerializeField] public bool snapToFloor { get; private set; } = true;
        [field: SerializeField] public float stepTimeScale { get; private set; } = 1.3f;
        [field: SerializeField] public bool faceSubject { get; private set; } = true;
        [field: SerializeField] public float maxTurnAngle { get; private set; } = 150f;
        [field: SerializeField] public float turnSpeed { get; private set; } = 220f;
    }
}
