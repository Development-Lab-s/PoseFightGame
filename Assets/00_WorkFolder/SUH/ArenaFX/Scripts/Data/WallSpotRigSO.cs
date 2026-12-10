using UnityEngine;

namespace _00_WorkFolder.SUH.ArenaFX.Scripts.Data
{
    [CreateAssetMenu(fileName = "New Wall Spot Rig SO", menuName = "SO/ArenaFX/Wall Spot Rig", order = 0)]
    public sealed class WallSpotRigSO : ScriptableObject
    {
        [field: SerializeField] public Color color { get; private set; } = new(1f, .96f, .9f);
        [field: SerializeField] public float lightIntensity { get; private set; } = 5000f;
        [field: SerializeField] public float spotAngle { get; private set; } = 5.5f;
        [field: SerializeField] public LightShadows shadows { get; private set; } = LightShadows.None;
        [field: SerializeField] public Material beamMaterial { get; private set; }
        [field: SerializeField] public float beamIntensity { get; private set; } = .8f;
        [field: SerializeField] public float beamStartRadius { get; private set; } = .5f;
        [field: SerializeField] public float beamLengthRatio { get; private set; } = .97f;
        [field: SerializeField] public Material starFlareMaterial { get; private set; }
        [field: SerializeField] public Material streakFlareMaterial { get; private set; }
        [field: SerializeField] public float starSize { get; private set; } = 9f;
        [field: SerializeField] public Vector2 streakSize { get; private set; } = new(44f, 11f);
        [field: SerializeField] public float targetScatter { get; private set; } = 6f;
        [field: SerializeField] public int seed { get; private set; } = 7;
    }
}
