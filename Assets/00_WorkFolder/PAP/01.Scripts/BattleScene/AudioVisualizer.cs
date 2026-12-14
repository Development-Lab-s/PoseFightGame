using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class AudioVisualizer : MonoBehaviour
    {
        private const int Bars = 96;
        private const int Repeats = 2;
        private const float Radius = 10.2f;
        private const float MinHeight = 0.3f;
        private const float MaxHeight = 4f;
        private const float BarFill = 0.6f;
        private const float TopGlow = 0.3f;
        private const float Gain = 60f;
        private const float RiseSpeed = 25f;
        private const float FallSpeed = 4f;

        private readonly float[] _spectrum = new float[512];
        private readonly float[] _levels = new float[Bars / Repeats / 2];
        private readonly Vector3[] _vertices = new Vector3[Bars * 4];
        private readonly Color[] _colors = new Color[Bars * 4];
        private Mesh _mesh;

        private void Awake()
        {
            var triangles = new int[Bars * 6];
            for (int i = 0; i < Bars; i++)
            {
                int v = i * 4, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            _mesh = new Mesh { name = "Audio Visualizer" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.triangles = triangles;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (Radius + MaxHeight) * 2f);
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void LateUpdate()
        {
            ReadSpectrum();
            BuildMesh();
        }

        private void ReadSpectrum()
        {
            AudioListener.GetSpectrumData(_spectrum, 0, FFTWindow.BlackmanHarris);
            int bands = _levels.Length;
            for (int b = 0; b < bands; b++)
            {
                int lo = Mathf.Max(1, (int)Mathf.Pow(200f, (float)b / bands));
                int hi = Mathf.Max(lo + 1, (int)Mathf.Pow(200f, (float)(b + 1) / bands));
                float peak = 0f;
                for (int k = lo; k < hi; k++) peak = Mathf.Max(peak, _spectrum[k]);

                float boost = 1f + 1.5f * b / bands;
                float target = Mathf.Clamp01(Mathf.Sqrt(peak * Gain * boost));
                float speed = target > _levels[b] ? RiseSpeed : FallSpeed;
                _levels[b] = Mathf.MoveTowards(_levels[b], target, speed * Time.deltaTime);
            }
        }

        private void BuildMesh()
        {
            int bands = _levels.Length;
            float halfWidth = 2f * Mathf.PI * Radius / Bars * BarFill * 0.5f;
            for (int i = 0; i < Bars; i++)
            {
                float angle = (float)i / Bars * 2f * Mathf.PI;
                int p = i % (bands * 2);
                float level = _levels[p < bands ? p : bands * 2 - 1 - p];
                float height = Mathf.Lerp(MinHeight, MaxHeight, level);

                Vector3 bottom = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * Radius;
                Vector3 side = new Vector3(Mathf.Cos(angle), 0f, -Mathf.Sin(angle)) * halfWidth;
                Vector3 top = bottom + Vector3.up * height;

                int v = i * 4;
                _vertices[v] = bottom - side;
                _vertices[v + 1] = bottom + side;
                _vertices[v + 2] = top - side;
                _vertices[v + 3] = top + side;

                float bright = 0.45f + 0.55f * level;
                _colors[v] = _colors[v + 1] = new Color(bright, bright, bright, 1f);
                _colors[v + 2] = _colors[v + 3] = new Color(bright, bright, bright, TopGlow);
            }
            _mesh.vertices = _vertices;
            _mesh.colors = _colors;
        }
    }
}
