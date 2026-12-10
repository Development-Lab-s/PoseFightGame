using System.Collections.Generic;
using System.Globalization;
using _00_WorkFolder.SUH.ArenaShow.Scripts.Data;
using UnityEngine;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts
{
    public sealed class CrowdCameraFlashes : MonoBehaviour
    {
        private const float SeatLean = .3f;
        private const float BurstSpread = .45f;
        private const float RefocusDistance = 3f;
        private const float EchoMinDelay = .07f;
        private const float EchoMaxDelay = .12f;
        private const float EchoScale = .8f;

        [SerializeField] private CrowdFlashSO data;
        [SerializeField] private TextAsset seatAnchors;
        [SerializeField] private Camera viewCamera;

        private readonly List<Vector3> _seats = new();
        private readonly List<int> _nearSeats = new();
        private readonly List<Flash> _queue = new();
        private ParticleSystem _particles;
        private Transform _view;
        private Vector3 _focus;
        private Vector3 _builtAt = Vector3.positiveInfinity;
        private float _builtRadius;
        private float _focusRadius;
        private float _focusBias;
        private float _rate;
        private float _accum;
        private bool _hasFocus;

        private struct Flash
        {
            public float time;
            public Vector3 position;
            public float size;
            public bool warm;
            public bool echo;
        }

        private void Awake()
        {
            _particles = GetComponentInChildren<ParticleSystem>();
            _view = (viewCamera ? viewCamera : Camera.main).transform;
            _rate = data.rate;
            ApplyLook();
            ReadSeats();
        }

        private void OnEnable() => _particles.Play();

        private void Update()
        {
            float now = Time.time;
            _accum += _rate * Time.deltaTime;
            while (_accum >= 1f)
            {
                _accum -= 1f;
                Enqueue(now + Random.value * Time.deltaTime);
            }

            for (int i = _queue.Count - 1; i >= 0; i--)
                if (_queue[i].time <= now) Fire(i, now);
        }

        public void SetRate(float rate) => _rate = Mathf.Max(0f, rate);

        public void SetFocus(Vector3 point, float radius, float bias)
        {
            _hasFocus = true;
            _focus = point;
            _focusRadius = radius;
            _focusBias = bias;
        }

        public void ClearFocus() => _hasFocus = false;

        public void Burst(int count)
        {
            for (int i = 0; i < count; i++)
                Enqueue(Time.time + Random.value * Random.value * BurstSpread);
        }

        private void ApplyLook()
        {
            ParticleSystemRenderer look = _particles.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = data.flashMaterial;
            look.minParticleSize = data.minScreenSize;
            look.maxParticleSize = data.maxScreenSize;
        }

        private void ReadSeats()
        {
            string[] lines = seatAnchors.text.Split('\n');
            for (int i = 1; i < lines.Length; i++)
                if (TryParseSeat(lines[i], out Vector3 seat)) _seats.Add(seat);
        }

        private bool TryParseSeat(string line, out Vector3 seat)
        {
            seat = default;
            string[] cells = line.Trim().Split(',');
            if (cells.Length < 6) return false;
            if (!TryFloat(cells[1], out float padTop) || !TryFloat(cells[2], out float backX) || !TryFloat(cells[3], out float backZ)) return false;
            if (!TryFloat(cells[4], out float faceX) || !TryFloat(cells[5], out float faceZ)) return false;
            seat = new Vector3(backX + faceX * SeatLean, padTop + data.headHeight, backZ + faceZ * SeatLean);
            return true;
        }

        private void Enqueue(float time)
        {
            _queue.Add(new Flash
            {
                time = time,
                position = PickSeat(),
                size = Random.Range(data.sizeRange.x, data.sizeRange.y),
                warm = Random.value < data.warmChance
            });
        }

        private void Fire(int index, float now)
        {
            Flash flash = _queue[index];
            _queue.RemoveAt(index);
            Emit(flash);
            if (flash.echo || Random.value >= data.doubleFlashChance) return;

            flash.time = now + Random.Range(EchoMinDelay, EchoMaxDelay);
            flash.size *= EchoScale;
            flash.echo = true;
            _queue.Add(flash);
        }

        private void Emit(Flash flash)
        {
            float distance = Vector3.Distance(_view.position, flash.position);
            ParticleSystem.EmitParams emit = new()
            {
                position = flash.position,
                startSize = flash.size * Mathf.Pow(Mathf.Max(1f, distance / data.distanceScaleStart), data.distanceScalePower),
                startLifetime = Random.Range(data.lifetimeRange.x, data.lifetimeRange.y),
                startColor = flash.warm ? data.warmColor : data.coolColor,
                applyShapeToPosition = false
            };
            _particles.Emit(emit, 1);
        }

        private Vector3 PickSeat()
        {
            if (!_hasFocus || Random.value >= _focusBias) return RandomSeat();
            RefreshNearSeats();
            return _nearSeats.Count > 0 ? _seats[_nearSeats[Random.Range(0, _nearSeats.Count)]] : RandomSeat();
        }

        private Vector3 RandomSeat() => _seats[Random.Range(0, _seats.Count)];

        private void RefreshNearSeats()
        {
            bool moved = (_focus - _builtAt).sqrMagnitude >= RefocusDistance * RefocusDistance;
            if (!moved && Mathf.Approximately(_builtRadius, _focusRadius)) return;

            _builtAt = _focus;
            _builtRadius = _focusRadius;
            _nearSeats.Clear();
            float radiusSq = _focusRadius * _focusRadius;
            for (int i = 0; i < _seats.Count; i++)
                if ((_seats[i] - _focus).sqrMagnitude <= radiusSq) _nearSeats.Add(i);
        }

        private static bool TryFloat(string text, out float number) =>
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number);

        private void OnDrawGizmosSelected()
        {
            if (!_hasFocus) return;
            Gizmos.color = new Color(1f, 1f, 1f, .4f);
            Gizmos.DrawWireSphere(_focus, _focusRadius);
        }
    }
}
