using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace _00_WorkFolder.SUH.Audience.Scripts
{
    public sealed class AudienceMember : MonoBehaviour
    {
        public enum Anim { Sit_Cheer, Sit_Boo, Sit_BossHit, Cheer, Boo, BossHit }

        private static readonly Anim[] Anims = (Anim[])Enum.GetValues(typeof(Anim));
        private static readonly int[] AnimHashes = Array.ConvertAll(Anims, anim => Animator.StringToHash(anim.ToString()));

        [SerializeField] private Anim startAnim = Anim.Sit_Cheer;
        [SerializeField] private Vector2 speedRange = new(.85f, 1.15f);
        [SerializeField] private float seatOffsetApplied;

        private Animator _animator;

        public Anim StartAnim { get => startAnim; set => startAnim = value; }
        public float SeatOffsetApplied { get => seatOffsetApplied; set => seatOffsetApplied = value; }
        public Anim Current { get; private set; }
        public Animator Animator => GetComponent<Animator>();

        private void Awake() => _animator = GetComponent<Animator>();

        private void Start()
        {
            _animator.speed = Random.Range(speedRange.x, speedRange.y);
            PlayOnly(startAnim);
            _animator.Play(AnimHashes[(int)startAnim], 0, Random.value);
        }

        public void PlayOnly(Anim anim)
        {
            for (int i = 0; i < Anims.Length; i++) _animator.SetBool(AnimHashes[i], Anims[i] == anim);
            Current = anim;
        }

        public void CrossFadeTo(Anim anim, float fadeSeconds, float offset)
        {
            PlayOnly(anim);
            _animator.CrossFadeInFixedTime(AnimHashes[(int)anim], fadeSeconds, 0, offset * .5f);
        }

        public static Anim ToSitting(Anim anim) => anim switch
        {
            Anim.Cheer => Anim.Sit_Cheer,
            Anim.Boo => Anim.Sit_Boo,
            Anim.BossHit => Anim.Sit_BossHit,
            _ => anim
        };
    }
}
