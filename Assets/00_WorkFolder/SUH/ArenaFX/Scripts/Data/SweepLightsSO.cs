using UnityEngine;

namespace _00_WorkFolder.SUH.ArenaFX.Scripts.Data
{
    [CreateAssetMenu(fileName = "New Sweep Lights SO", menuName = "SO/ArenaFX/Sweep Lights", order = 0)]
    public sealed class SweepLightsSO : ScriptableObject
    {
        [field: SerializeField] public Color color { get; private set; } = new(.12f, .38f, 1f);
        [field: SerializeField] public int accentEvery { get; private set; }
        [field: SerializeField] public Color accentColor { get; private set; } = new(.55f, .85f, 1f);
        [field: SerializeField] public float lightIntensity { get; private set; } = 12000f;
        [field: SerializeField] public float lightRange { get; private set; } = 140f;
        [field: SerializeField] public float spotAngle { get; private set; } = 6f;
        [field: SerializeField] public Material beamMaterial { get; private set; }
        [field: SerializeField] public float beamIntensity { get; private set; } = 3.2f;
        [field: SerializeField] public float beamLength { get; private set; } = 110f;
        [field: SerializeField] public Material starFlareMaterial { get; private set; }
        [field: SerializeField] public Material streakFlareMaterial { get; private set; }
        [field: SerializeField] public float starSize { get; private set; } = 4.5f;
        [field: SerializeField] public Vector2 streakSize { get; private set; } = new(18f, 4f);
        [field: SerializeField] public SweepPattern[] sequence { get; private set; } = { SweepPattern.Sweep, SweepPattern.Cross, SweepPattern.Scatter };
        [field: SerializeField] public float patternDuration { get; private set; } = 7f;
        [field: SerializeField] public float sweepSpeed { get; private set; } = .55f;
        [field: SerializeField] public float sweepArc { get; private set; } = 55f;
        [field: SerializeField] public float aimSharpness { get; private set; } = 3.5f;
        [field: SerializeField] public float shimmer { get; private set; } = .08f;
        [field: SerializeField] public float changeDip { get; private set; } = .7f;
        [field: SerializeField] public float ringTargetHeight { get; private set; } = 3f;
        [field: SerializeField] public float focusSeconds { get; private set; } = 6f;
        [field: SerializeField] public float focusIntensity { get; private set; } = .22f;
        [field: SerializeField] public float focusBeam { get; private set; } = .55f;
    }
}
