using UnityEngine;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts.Data
{
    [CreateAssetMenu(fileName = "New Crowd Flash SO", menuName = "SO/ArenaShow/Crowd Flash", order = 0)]
    public sealed class CrowdFlashSO : ScriptableObject
    {
        [field: SerializeField] public Material flashMaterial { get; private set; }
        [field: SerializeField] public float rate { get; private set; } = 2f;
        [field: SerializeField] public float headHeight { get; private set; } = .95f;
        [field: SerializeField] public Vector2 sizeRange { get; private set; } = new(1.1f, 2f);
        [field: SerializeField] public Vector2 lifetimeRange { get; private set; } = new(.09f, .17f);
        [field: SerializeField] public float doubleFlashChance { get; private set; } = .3f;
        [field: SerializeField] public float warmChance { get; private set; } = .15f;
        [field: SerializeField] public Color coolColor { get; private set; } = new(.9f, .95f, 1f, 1f);
        [field: SerializeField] public Color warmColor { get; private set; } = new(1f, .86f, .7f, 1f);
        [field: SerializeField] public float minScreenSize { get; private set; } = .0045f;
        [field: SerializeField] public float maxScreenSize { get; private set; } = .35f;
        [field: SerializeField] public float distanceScaleStart { get; private set; } = 12f;
        [field: SerializeField] public float distanceScalePower { get; private set; } = .9f;
    }
}
