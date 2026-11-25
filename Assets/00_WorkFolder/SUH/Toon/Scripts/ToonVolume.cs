using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PoseFight.Toon
{
    /// <summary>
    /// Volume override for the toon full-screen pass (screen-space outline + posterize + saturation).
    /// Add it to a Volume Profile via "Add Override > PoseFight > Toon".
    /// Requires <see cref="ToonPostProcessFeature"/> on the active URP renderer.
    /// </summary>
    [Serializable, VolumeComponentMenu("PoseFight/Toon")]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    public sealed class ToonVolume : VolumeComponent, IPostProcessComponent
    {
        [Tooltip("Overall strength of the toon pass. 0 disables it.")]
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f, 0f, 1f);

        [Header("Outline")]
        [Tooltip("Line thickness in pixels at 1080p.")]
        public ClampedFloatParameter outlineThickness = new ClampedFloatParameter(1.5f, 0f, 6f);
        public ColorParameter outlineColor = new ColorParameter(new Color(0.06f, 0.05f, 0.09f, 1f), false, false, true);
        public ClampedFloatParameter outlineOpacity = new ClampedFloatParameter(1f, 0f, 1f);
        [Tooltip("Relative depth difference that counts as an edge. Lower = more lines.")]
        public ClampedFloatParameter depthThreshold = new ClampedFloatParameter(0.06f, 0.001f, 1f);
        [Tooltip("Normal difference that counts as an edge. Lower = more lines.")]
        public ClampedFloatParameter normalThreshold = new ClampedFloatParameter(0.5f, 0.01f, 2f);
        [Tooltip("Lines get thinner/fainter up to this camera distance.")]
        public MinFloatParameter outlineFadeDistance = new MinFloatParameter(40f, 0.01f);

        [Header("Color")]
        [Tooltip("Number of brightness bands. 0/1 = off.")]
        public ClampedIntParameter colorSteps = new ClampedIntParameter(0, 0, 16);
        public ClampedFloatParameter posterizeBlend = new ClampedFloatParameter(0.5f, 0f, 1f);
        public ClampedFloatParameter saturation = new ClampedFloatParameter(1f, 0f, 2f);
        [Tooltip("Old band-center posterize that lifts dark pixels (bright, flat look). Kept for the toon_2 comparison scene.")]
        public BoolParameter legacyPosterize = new BoolParameter(false);

        public bool IsActive() => intensity.value > 0f;
    }
}
