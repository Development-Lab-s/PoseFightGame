using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.ComicFX
{
    // One textured piece of a comic burst (smoke puff, fire, shard...).
    // Flies, grows and spins, then fades. Under the ComicDissolve material the fade erodes the shape
    // with hard edges; with the default UI material it is a plain alpha fade.
    [RequireComponent(typeof(RawImage))]
    public sealed class ComicFxPiece : MonoBehaviour
    {
        private RawImage _image;
        private RectTransform _rect;
        private Vector2 _from, _travel;
        private float _startScale, _endScale, _rotation, _spin;
        private float _start, _delay, _life, _hold, _jitter;
        private Color _tint;
        private bool _playing;

        private void Awake()
        {
            _image = GetComponent<RawImage>();
            _rect = (RectTransform)transform;
            _image.enabled = false;
        }

        // hold: share of the life spent fully visible before the fade starts.
        // jitter: pixels of random shaking that calms down over the life (makes words vibrate).
        public void Play(Vector2 from, Vector2 travel, float startScale, float endScale,
            float rotation, float spin, float life, float hold, Color tint, float delay = 0f, float jitter = 0f)
        {
            _jitter = jitter;
            _from = from;
            _travel = travel;
            _startScale = startScale;
            _endScale = endScale;
            _rotation = rotation;
            _spin = spin;
            _life = life;
            _hold = hold;
            _tint = tint;
            _delay = delay;
            _start = Time.unscaledTime;
            _playing = true;
            Apply(0f);
            _image.enabled = delay <= 0f;
        }

        private void Update()
        {
            if (!_playing) return;

            float elapsed = Time.unscaledTime - _start - _delay;
            if (elapsed < 0f) return;

            float t = elapsed / _life;
            if (t >= 1f)
            {
                _playing = false;
                _image.enabled = false;
                return;
            }
            _image.enabled = true;
            Apply(t);
        }

        private void Apply(float t)
        {
            float fast = 1f - Mathf.Pow(1f - t, 4f);
            Vector2 shake = _jitter > 0f ? Random.insideUnitCircle * (_jitter * (1f - t) * (1f - t)) : Vector2.zero;
            _rect.anchoredPosition = _from + _travel * (1f - Mathf.Pow(1f - t, 3f)) + shake;
            _rect.localScale = Vector3.one * Mathf.Lerp(_startScale, _endScale, fast);
            _rect.localRotation = Quaternion.Euler(0f, 0f, _rotation + _spin * t);
            Color c = _tint;
            c.a = t <= _hold ? 1f : 1f - (t - _hold) / (1f - _hold);
            _image.color = c;
        }

        private void OnDisable()
        {
            _playing = false;
            if (_image != null) _image.enabled = false;
        }
    }
}
