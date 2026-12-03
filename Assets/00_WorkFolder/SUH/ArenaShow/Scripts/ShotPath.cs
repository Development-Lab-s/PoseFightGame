using System.Collections.Generic;
using UnityEngine;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts
{
    public sealed class ShotPath
    {
        private const int Samples = 24;

        private readonly List<Vector3> _points = new();
        private readonly List<Vector3> _forwards = new();
        private readonly List<Vector3> _ups = new();
        private float[] _lengths = new float[1];
        private float _total;

        public void Build(Transform[] markers)
        {
            _points.Clear();
            _forwards.Clear();
            _ups.Clear();
            foreach (Transform marker in markers)
            {
                _points.Add(marker.position);
                _forwards.Add(marker.forward);
                _ups.Add(marker.up);
            }

            _lengths = new float[(_points.Count - 1) * Samples + 1];
            _total = 0f;
            Vector3 prev = _points[0];
            for (int i = 1; i < _lengths.Length; i++)
            {
                int segment = (i - 1) / Samples;
                Vector3 point = Position(segment, (i - segment * Samples) / (float)Samples);
                _total += Vector3.Distance(prev, point);
                _lengths[i] = _total;
                prev = point;
            }
        }

        public void Evaluate(float progress, out Vector3 position, out Quaternion rotation)
        {
            if (_points.Count == 1)
            {
                position = _points[0];
                rotation = Look(_forwards[0], _ups[0]);
                return;
            }

            Locate(Mathf.Clamp01(progress), out int segment, out float t);
            position = Position(segment, t);
            Vector3 forward = Spline(_forwards, segment, t);
            Vector3 up = Spline(_ups, segment, t);
            rotation = forward.sqrMagnitude < .09f || up.sqrMagnitude < .09f
                ? Quaternion.Slerp(Look(_forwards[segment], _ups[segment]), Look(_forwards[segment + 1], _ups[segment + 1]), t)
                : Look(forward, up);
        }

        private void Locate(float progress, out int segment, out float t)
        {
            int segments = _points.Count - 1;
            if (_total < 1e-3f)
            {
                float x = progress * segments;
                segment = Mathf.Min((int)x, segments - 1);
                t = x - segment;
                return;
            }

            float distance = progress * _total;
            int lo = 0;
            int hi = _lengths.Length - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (_lengths[mid] <= distance) lo = mid;
                else hi = mid;
            }

            float span = _lengths[hi] - _lengths[lo];
            float rest = span > 1e-6f ? (distance - _lengths[lo]) / span : 0f;
            segment = Mathf.Min(lo / Samples, segments - 1);
            t = (lo - segment * Samples + rest) / Samples;
        }

        private Vector3 Position(int segment, float t)
        {
            Vector3 p1 = _points[segment];
            Vector3 p2 = _points[segment + 1];
            Vector3 p0 = segment > 0 ? _points[segment - 1] : p1 + (p1 - p2);
            Vector3 p3 = segment + 2 < _points.Count ? _points[segment + 2] : p2 + (p2 - p1);
            return Centripetal(p0, p1, p2, p3, t);
        }

        private static Quaternion Look(Vector3 forward, Vector3 up)
        {
            if (forward.sqrMagnitude < 1e-6f) return Quaternion.identity;
            return Quaternion.LookRotation(forward.normalized, up.sqrMagnitude > 1e-6f ? up.normalized : Vector3.up);
        }

        private static Vector3 Spline(List<Vector3> values, int segment, float t)
        {
            Vector3 p1 = values[segment];
            Vector3 p2 = values[segment + 1];
            Vector3 p0 = segment > 0 ? values[segment - 1] : p1;
            Vector3 p3 = segment + 2 < values.Count ? values[segment + 2] : p2;
            float t2 = t * t;
            float t3 = t2 * t;
            return .5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        private static Vector3 Centripetal(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float k0 = 0f;
            float k1 = k0 + Knot(p0, p1);
            float k2 = k1 + Knot(p1, p2);
            float k3 = k2 + Knot(p2, p3);
            float k = Mathf.Lerp(k1, k2, t);

            Vector3 a1 = (k1 - k) / (k1 - k0) * p0 + (k - k0) / (k1 - k0) * p1;
            Vector3 a2 = (k2 - k) / (k2 - k1) * p1 + (k - k1) / (k2 - k1) * p2;
            Vector3 a3 = (k3 - k) / (k3 - k2) * p2 + (k - k2) / (k3 - k2) * p3;
            Vector3 b1 = (k2 - k) / (k2 - k0) * a1 + (k - k0) / (k2 - k0) * a2;
            Vector3 b2 = (k3 - k) / (k3 - k1) * a2 + (k - k1) / (k3 - k1) * a3;
            return (k2 - k) / (k2 - k1) * b1 + (k - k1) / (k2 - k1) * b2;
        }

        private static float Knot(Vector3 a, Vector3 b) => Mathf.Max(1e-3f, Mathf.Sqrt(Vector3.Distance(a, b)));
    }
}
