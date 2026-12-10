using UnityEngine;

namespace _00_WorkFolder.SUH.ArenaFX.Scripts
{
    [ExecuteAlways]
    public sealed class ArenaLightBeam : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Color Unset = new(-1f, -1f, -1f, -1f);

        [SerializeField] private float length = 40f;
        [SerializeField] private float startRadius = .4f;
        [SerializeField] private float endRadius = 4.5f;
        [SerializeField] private int radialSegments = 32;
        [SerializeField] private int lengthSegments = 8;
        [SerializeField] private Color color = new(1f, .95f, .85f);
        [SerializeField] private float intensity = 1f;

        private Mesh _mesh;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;
        private Color _applied = Unset;
        private bool _dirty = true;

        public float Multiplier { get; set; } = 1f;

        private void OnEnable()
        {
            _renderer = GetComponent<MeshRenderer>();
            _block = new MaterialPropertyBlock();
            _mesh = new Mesh { name = "ArenaLightBeamCone", hideFlags = HideFlags.HideAndDontSave };
            GetComponent<MeshFilter>().sharedMesh = _mesh;
            _applied = Unset;
            Rebuild();
            ApplyColor();
        }

        private void OnDisable() => DestroyImmediate(_mesh);

        private void OnValidate()
        {
            _dirty = true;
            _applied = Unset;
        }

        private void LateUpdate()
        {
            if (_dirty) Rebuild();
            ApplyColor();
        }

        public void Shape(float beamLength, float radiusStart, float radiusEnd, int radial, int rows)
        {
            length = beamLength;
            startRadius = radiusStart;
            endRadius = radiusEnd;
            radialSegments = radial;
            lengthSegments = rows;
            _dirty = true;
        }

        public void Tint(Color tint, float strength)
        {
            color = tint;
            intensity = strength;
        }

        private void ApplyColor()
        {
            Color tint = color * (intensity * Multiplier);
            if (tint == _applied) return;
            _applied = tint;
            _block.SetColor(ColorId, tint);
            _renderer.SetPropertyBlock(_block);
        }

        private void Rebuild()
        {
            _dirty = false;
            int ring = radialSegments + 1;
            int count = ring * (lengthSegments + 1);
            Vector3[] vertices = new Vector3[count];
            Vector3[] normals = new Vector3[count];
            Vector2[] uvs = new Vector2[count];
            float slope = (endRadius - startRadius) / length;
            for (int i = 0; i < count; i++)
            {
                float along = i / ring / (float)lengthSegments;
                float around = i % ring / (float)radialSegments;
                float angle = around * Mathf.PI * 2f;
                float radius = Mathf.Lerp(startRadius, endRadius, along);
                Vector2 spoke = new(Mathf.Cos(angle), Mathf.Sin(angle));
                vertices[i] = new Vector3(spoke.x * radius, spoke.y * radius, along * length);
                normals[i] = new Vector3(spoke.x, spoke.y, -slope).normalized;
                uvs[i] = new Vector2(around, along);
            }

            _mesh.Clear();
            _mesh.vertices = vertices;
            _mesh.normals = normals;
            _mesh.uv = uvs;
            _mesh.triangles = Triangles(ring);
            _mesh.RecalculateBounds();
        }

        private int[] Triangles(int ring)
        {
            int quads = radialSegments * lengthSegments;
            int[] triangles = new int[quads * 6];
            for (int quad = 0; quad < quads; quad++)
            {
                int a = quad / radialSegments * ring + quad % radialSegments;
                int b = a + ring;
                int k = quad * 6;
                triangles[k] = a;
                triangles[k + 1] = b;
                triangles[k + 2] = a + 1;
                triangles[k + 3] = a + 1;
                triangles[k + 4] = b;
                triangles[k + 5] = b + 1;
            }

            return triangles;
        }
    }
}
