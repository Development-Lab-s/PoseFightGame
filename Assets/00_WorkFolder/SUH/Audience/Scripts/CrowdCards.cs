using System;
using UnityEngine;

namespace _00_WorkFolder.SUH.Audience.Scripts
{
    public sealed class CrowdCards : MonoBehaviour
    {
        public enum Clip { Sit_Cheer = 0, Sit_Boo = 1, Sit_BossHit = 2 }

        private const float FallbackLength = 2f;

        private static readonly int ClipId = Shader.PropertyToID("_Clip");
        private static readonly int ClipLengthId = Shader.PropertyToID("_ClipLength");

        [SerializeField] private Material cardMaterial;
        [SerializeField] private Clip[] bakedClips = { Clip.Sit_Cheer, Clip.Sit_Boo };
        [SerializeField] private float[] clipLengths = { 3f, 2f };

        private void OnEnable() => SetClip(Clip.Sit_Cheer);

        private void OnDisable() => SetClip(Clip.Sit_Cheer);

        public void SetClip(Clip clip)
        {
            int index = Mathf.Max(0, Array.IndexOf(bakedClips, clip));
            cardMaterial.SetFloat(ClipId, index);
            cardMaterial.SetFloat(ClipLengthId, index < clipLengths.Length ? clipLengths[index] : FallbackLength);
        }

        public void SetClip(AudienceMember.Anim anim) => SetClip((Clip)AudienceMember.ToSitting(anim));

        public void SetBakedClips(Clip[] clips, float[] lengths)
        {
            bakedClips = clips;
            clipLengths = lengths;
        }
    }
}
