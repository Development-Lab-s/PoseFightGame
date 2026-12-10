using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace _00_WorkFolder.SUH.Toon.Scripts
{
    [Serializable, VolumeComponentMenu("PoseFight/Toon")]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    public sealed class ToonVolume : VolumeComponent, IPostProcessComponent
    {
        public ClampedFloatParameter intensity = new(0f, 0f, 1f);
        public ClampedFloatParameter outlineThickness = new(1.5f, 0f, 6f);
        public ColorParameter outlineColor = new(new Color(.06f, .05f, .09f, 1f), false, false, true);
        public ClampedFloatParameter outlineOpacity = new(1f, 0f, 1f);
        public ClampedFloatParameter depthThreshold = new(.06f, .001f, 1f);
        public ClampedFloatParameter normalThreshold = new(.5f, .01f, 2f);
        public MinFloatParameter outlineFadeDistance = new(40f, .01f);
        public ClampedIntParameter colorSteps = new(0, 0, 16);
        public ClampedFloatParameter posterizeBlend = new(.5f, 0f, 1f);
        public ClampedFloatParameter saturation = new(1f, 0f, 2f);
        public BoolParameter legacyPosterize = new(false);

        public bool IsActive() => intensity.value > 0f;
    }
}
