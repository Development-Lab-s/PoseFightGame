using System;
using UnityEngine;

namespace PoseFightGame.Rendering
{
    [DisallowMultipleComponent]
    public sealed class SolidToonOverride : MonoBehaviour
    {
        [Serializable]
        private sealed class OriginalRenderer
        {
            public Renderer renderer;
            public Material[] materials;
        }

        [SerializeField] private Material solidToonMaterial;
        [SerializeField] private bool applyOnStart = true;
        [SerializeField, HideInInspector] private OriginalRenderer[] originals = Array.Empty<OriginalRenderer>();

        public Material SolidMaterial => solidToonMaterial;
        public int RendererCount => originals.Length;

        public void Configure(Material material, Renderer[] renderers)
        {
            solidToonMaterial = material;
            // Retain the first material assignments, even after applying the look multiple times.
            if (originals.Length != 0) return;
            originals = new OriginalRenderer[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                originals[i] = new OriginalRenderer { renderer = renderers[i], materials = renderers[i].sharedMaterials };
        }

        private void Start()
        {
            if (applyOnStart) ApplySolidToon();
        }

        [ContextMenu("Apply Solid Two Tone")]
        public void ApplySolidToon()
        {
            if (solidToonMaterial == null) return;
            applyOnStart = true;
            foreach (var original in originals)
            {
                if (original.renderer == null) continue;
                var replacement = new Material[original.materials.Length];
                for (int i = 0; i < replacement.Length; i++) replacement[i] = solidToonMaterial;
                original.renderer.sharedMaterials = replacement;
            }
        }

        [ContextMenu("Restore Original Materials")]
        public void RestoreOriginalMaterials()
        {
            applyOnStart = false;
            foreach (var original in originals)
                if (original.renderer != null) original.renderer.sharedMaterials = original.materials;
        }
    }
}
