using UnityEngine;

namespace PoseFight.ArenaFX
{
    /// <summary>
    /// Builds an open cone mesh along local +Z (source at the origin) for the "PoseFight/Light Beam" shader.
    /// Put it on a child of a spot light so the beam follows the light's aim.
    /// The mesh is generated at load time and not saved into the scene.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class ArenaLightBeam : MonoBehaviour
    {
        [Header("Shape")]
        [Min(0.1f)] public float length = 40f;
        [Min(0f)] public float startRadius = 0.4f;
        [Min(0f)] public float endRadius = 4.5f;
        [Range(6, 64)] public int radialSegments = 32;
        [Range(1, 16)] public int lengthSegments = 8;

        [Header("Look")]
        [ColorUsage(false, true)] public Color color = new Color(1f, 0.95f, 0.85f);
        [Min(0f)] public float intensity = 1f;

        /// <summary>Animated multiplier driven by ArenaTensionDirector (not serialized).</summary>
        [System.NonSerialized] public float runtimeMultiplier = 1f;

        static readonly int ColorId = Shader.PropertyToID("_Color");

        Mesh _mesh;
        MeshRenderer _renderer;
        MaterialPropertyBlock _block;
        bool _dirty = true;

        void OnEnable()
        {
            _dirty = true;
            Rebuild();
            ApplyColor();
        }

        void OnValidate() => _dirty = true;

        void LateUpdate()
        {
            if (_dirty || _mesh == null) Rebuild();
            ApplyColor();
        }

        void OnDestroy()
        {
            if (_mesh == null) return;
            if (Application.isPlaying) Destroy(_mesh);
            else DestroyImmediate(_mesh);
        }

        void ApplyColor()
        {
            if (_renderer == null) _renderer = GetComponent<MeshRenderer>();
            if (_block == null) _block = new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_block);
            _block.SetColor(ColorId, color * (intensity * runtimeMultiplier));
            _renderer.SetPropertyBlock(_block);
        }

        public void Rebuild()
        {
            _dirty = false;
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "ArenaLightBeamCone", hideFlags = HideFlags.HideAndDontSave };
            }

            int ring = radialSegments + 1;
            int rows = lengthSegments + 1;
            var vertices = new Vector3[ring * rows];
            var normals = new Vector3[ring * rows];
            var uvs = new Vector2[ring * rows];
            var triangles = new int[radialSegments * lengthSegments * 6];

            float slope = (endRadius - startRadius) / length;
            for (int j = 0; j < rows; j++)
            {
                float t = j / (float)lengthSegments;
                float r = Mathf.Lerp(startRadius, endRadius, t);
                float z = t * length;
                for (int i = 0; i < ring; i++)
                {
                    float u = i / (float)radialSegments;
                    float a = u * Mathf.PI * 2f;
                    float cx = Mathf.Cos(a), cy = Mathf.Sin(a);
                    int idx = j * ring + i;
                    vertices[idx] = new Vector3(cx * r, cy * r, z);
                    normals[idx] = new Vector3(cx, cy, -slope).normalized;
                    uvs[idx] = new Vector2(u, t);
                }
            }

            int k = 0;
            for (int j = 0; j < lengthSegments; j++)
            {
                for (int i = 0; i < radialSegments; i++)
                {
                    int a = j * ring + i;
                    int b = a + ring;
                    triangles[k++] = a; triangles[k++] = b; triangles[k++] = a + 1;
                    triangles[k++] = a + 1; triangles[k++] = b; triangles[k++] = b + 1;
                }
            }

            _mesh.Clear();
            _mesh.vertices = vertices;
            _mesh.normals = normals;
            _mesh.uv = uvs;
            _mesh.triangles = triangles;
            _mesh.RecalculateBounds();

            var filter = GetComponent<MeshFilter>();
            filter.sharedMesh = _mesh;
        }
    }
}
