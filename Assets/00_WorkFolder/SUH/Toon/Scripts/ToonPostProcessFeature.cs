using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace _00_WorkFolder.SUH.Toon.Scripts
{
    [DisallowMultipleRendererFeature("PoseFight Toon Post Process")]
    public sealed class ToonPostProcessFeature : ScriptableRendererFeature
    {
        [SerializeField] private Shader shader;
        [SerializeField] private RenderPassEvent passEvent = RenderPassEvent.BeforeRenderingPostProcessing;

        private Material _material;
        private ToonPass _pass;

        public Shader ToonShader
        {
            get => shader;
            set => shader = value;
        }

        public override void Create()
        {
            if (shader == null)
                shader = Shader.Find("Hidden/PoseFight/ToonPostProcess");

            _pass = new ToonPass { renderPassEvent = passEvent };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (shader == null) return;
            if (renderingData.cameraData.cameraType == CameraType.Preview ||
                renderingData.cameraData.cameraType == CameraType.Reflection)
                return;

            ToonVolume volume = VolumeManager.instance.stack.GetComponent<ToonVolume>();
            if (volume == null || !volume.IsActive()) return;

            if (_material == null)
                _material = CoreUtils.CreateEngineMaterial(shader);

            _pass.Setup(_material, volume);
            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(_material);
            _material = null;
        }

        private sealed class ToonPass : ScriptableRenderPass
        {
            private static readonly int OutlineParamsId = Shader.PropertyToID("_ToonOutlineParams");
            private static readonly int OutlineColorId = Shader.PropertyToID("_ToonOutlineColor");
            private static readonly int ColorParamsId = Shader.PropertyToID("_ToonColorParams");
            private static readonly int TexelId = Shader.PropertyToID("_ToonTexel");
            private static readonly int PosterizeModeId = Shader.PropertyToID("_ToonPosterizeMode");

            private Material _material;
            private ToonVolume _volume;

            private sealed class PassData
            {
                public TextureHandle source;
                public Material material;
            }

            public ToonPass()
            {
                profilingSampler = new ProfilingSampler("PoseFight Toon");
                requiresIntermediateTexture = true;
            }

            public void Setup(Material material, ToonVolume volume)
            {
                _material = material;
                _volume = volume;
                ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
                if (resourceData.isActiveTargetBackBuffer) return;

                TextureHandle source = resourceData.activeColorTexture;
                TextureDesc desc = renderGraph.GetTextureDesc(source);
                desc.name = "_PoseFightToonColor";
                desc.clearBuffer = false;
                TextureHandle destination = renderGraph.CreateTexture(desc);

                Color outline = _volume.outlineColor.value;
                outline.a = _volume.outlineOpacity.value;
                _material.SetVector(OutlineParamsId, new Vector4(
                    _volume.outlineThickness.value,
                    _volume.depthThreshold.value,
                    _volume.normalThreshold.value,
                    _volume.outlineFadeDistance.value));
                _material.SetColor(OutlineColorId, outline);
                _material.SetVector(ColorParamsId, new Vector4(
                    _volume.colorSteps.value,
                    _volume.posterizeBlend.value,
                    _volume.saturation.value,
                    _volume.intensity.value));
                _material.SetFloat(PosterizeModeId, _volume.legacyPosterize.value ? 1f : 0f);
                _material.SetVector(TexelId, new Vector4(
                    1f / Mathf.Max(1, desc.width), 1f / Mathf.Max(1, desc.height),
                    desc.width, desc.height));

                using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("PoseFight Toon", out PassData passData, profilingSampler))
                {
                    passData.source = source;
                    passData.material = _material;

                    builder.UseTexture(source);
                    if (resourceData.cameraDepthTexture.IsValid())
                        builder.UseTexture(resourceData.cameraDepthTexture);
                    if (resourceData.cameraNormalsTexture.IsValid())
                        builder.UseTexture(resourceData.cameraNormalsTexture);
                    builder.SetRenderAttachment(destination, 0);

                    builder.SetRenderFunc(static (PassData pass, RasterGraphContext context) =>
                        Blitter.BlitTexture(context.cmd, pass.source, new Vector4(1f, 1f, 0f, 0f), pass.material, 0));
                }

                resourceData.cameraColor = destination;
            }
        }
    }
}
