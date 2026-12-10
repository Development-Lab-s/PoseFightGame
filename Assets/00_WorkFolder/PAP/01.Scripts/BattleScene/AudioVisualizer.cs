using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    // 링 가장자리를 한 바퀴 두르는 막대들. 이 오브젝트 위치 = 링 중심 + 링 바닥 높이 (씬에서 놓는다).
    // 막대는 링 바닥에서 위로 솟고, 안쪽(링 중심)을 바라본다. 월드에 고정이라 카메라와 상관없이 링에 붙어 있다.
    // 막대 높이 = 지금 들리는 소리 (AudioListener 전체). 저음 → 고음 → 저음 ... 이 링을 따라 반복된다.
    // 빛은 AudioVisualizerGlow 머티리얼의 HDR 색 + 씬의 Bloom 이 만든다.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class AudioVisualizer : MonoBehaviour
    {
        private const int Bars = 96;                 // 한 바퀴 막대 수
        private const int Repeats = 2;               // 저음~고음~저음 묶음이 한 바퀴에 몇 번 반복될지
        private const float Radius = 10.2f;          // 링 중심 ~ 막대 거리 (= 링 받침 가장자리)
        private const float MinHeight = 0.3f;        // 조용할 때 막대 높이
        private const float MaxHeight = 4f;          // 링 펜스(로프·코너 기둥) 꼭대기 높이 ≈ 링 바닥 + 4m
        private const float BarFill = 0.6f;          // 막대 굵기 (칸 대비)
        private const float TopGlow = 0.3f;          // 막대 꼭대기 밝기 (바닥이 제일 밝음)
        private const float Gain = 60f;              // 소리 대비 막대가 얼마나 크게 반응할지
        private const float RiseSpeed = 25f;
        private const float FallSpeed = 4f;

        private readonly float[] _spectrum = new float[512];
        private readonly float[] _levels = new float[Bars / Repeats / 2];
        private readonly Vector3[] _vertices = new Vector3[Bars * 4];
        private readonly Color[] _colors = new Color[Bars * 4];
        private Mesh _mesh;

        private void Awake()
        {
            // 막대 하나 = 사각형 하나 (아래 2점 + 위 2점)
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

        // 주파수를 _levels 칸 수만큼 나눠 크기를 잰다 (낮은 음 → 높은 음, 로그 간격).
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

                float boost = 1f + 1.5f * b / bands;  // 높은 음일수록 작게 잡혀서 키워준다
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
                int p = i % (bands * 2);                              // 저음 → 고음 → 저음
                float level = _levels[p < bands ? p : bands * 2 - 1 - p];
                float height = Mathf.Lerp(MinHeight, MaxHeight, level);

                // 링 가장자리의 자리 (바닥), 막대 면은 링 중심을 바라본다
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
