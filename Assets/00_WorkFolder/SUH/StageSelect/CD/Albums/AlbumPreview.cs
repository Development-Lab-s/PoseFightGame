using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _00_WorkFolder.SUH.StageSelect.Scripts
{
    // Standalone model review. No stage selection, scoring or scene transitions.
    public sealed class AlbumPreview : MonoBehaviour
    {
        [System.Serializable]
        private struct Track
        {
            public CDCaseReveal album;
            public AudioClip audio;
        }

        [SerializeField] private Track[] tracks;
        [SerializeField] private Camera view;
        [SerializeField] private CanvasGroup hud;
        [SerializeField] private AudioSource music;

        private int _index;
        private CDCaseReveal _current;
        private Vector3 _position;
        private Quaternion _rotation;
        private float _fov, _near, _far;
        private Color _background;

        private void Start()
        {
            _position = view.transform.position;
            _rotation = view.transform.rotation;
            _fov = view.fieldOfView;
            _near = view.nearClipPlane;
            _far = view.farClipPlane;
            _background = view.backgroundColor;
            Show(0);
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.rightArrowKey.wasPressedThisFrame) Show(_index + 1);
            else if (keys.leftArrowKey.wasPressedThisFrame) Show(_index - 1);
            else if (keys.spaceKey.wasPressedThisFrame) Show(_index);
        }

        private void Show(int index)
        {
            StopAllCoroutines();
            if (_current != null) Destroy(_current.gameObject);
            _index = (index + tracks.Length) % tracks.Length;
            var track = tracks[_index];
            _current = Instantiate(track.album);
            view.transform.SetPositionAndRotation(_position, _rotation);
            view.fieldOfView = _fov;
            view.nearClipPlane = _near;
            view.farClipPlane = _far;
            view.backgroundColor = _background;
            hud.alpha = 1f;
            music.Stop();
            music.clip = track.audio;
            if (music.clip != null) music.Play();
            StartCoroutine(Review());
        }

        private IEnumerator Review()
        {
            yield return new WaitForSecondsRealtime(0.8f);
            yield return _current.Play(view, hud);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return _current.DiveThroughDisc(view);
            yield return null;
            Show(_index + 1);
        }
    }
}
