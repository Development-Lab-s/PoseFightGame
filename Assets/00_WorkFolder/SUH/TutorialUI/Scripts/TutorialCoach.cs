using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts
{
    public sealed class TutorialCoach : MonoBehaviour
    {
        [SerializeField] private GameObject _model;
        [SerializeField] private AnimationClip _sit, _rise, _walk, _idle;
        [SerializeField] private AnimationClip _jab, _hook, _uppercut, _cross, _duck, _slipLeft, _slipRight;
        private GameObject _body, _example;
        private Transform _head;
        private AnimationClip _action, _counter;
        private Camera _demoCamera;
        private RenderTexture _texture;
        private float _started;
        private bool _inRing, _walking;

        public Vector3 Crown => _head.position + Vector3.up * .205f;

        public void Seat(Bounds bench)
        {
            transform.SetPositionAndRotation(new Vector3(bench.center.x + .07f, bench.min.y, bench.center.z),
                Quaternion.LookRotation(Vector3.right));
            _body = CreateJin(transform);
            _head = _body.transform.Find("Jin_Rig/mixamorig:Root/mixamorig:Hips/mixamorig:Spine/mixamorig:Spine1/mixamorig:Spine2/mixamorig:Neck/mixamorig:Head");
            _started = Time.unscaledTime;
            _sit.SampleAnimation(_body, 0);
        }

        private GameObject CreateJin(Transform parent)
        {
            var jin = Instantiate(_model, parent, false);
            if (jin.TryGetComponent<Animator>(out var animator)) animator.enabled = false;
            foreach (var mesh in jin.GetComponentsInChildren<SkinnedMeshRenderer>()) mesh.updateWhenOffscreen = true;
            return jin;
        }

        public void Rise(float progress)
        {
            _walking = true;
            _rise.SampleAnimation(_body, progress * _rise.length);
        }

        public void Walk(float elapsed) => _walk.SampleAnimation(_body, elapsed % _walk.length);

        public void FacePlayer(Transform partner)
        {
            transform.SetPositionAndRotation(partner.position, partner.rotation);
            _inRing = true;
            _idle.SampleAnimation(_body, 0);
        }

        // A separate camera shows the player's move even when the opponent is attacking.
        public void PrepareDemo(TutorialUIPreview ui)
        {
            _texture = new RenderTexture(480, 560, 24) { name = "Jin demonstration", antiAliasing = 2 };
            _example = CreateJin(transform.parent);
            _example.transform.position = Vector3.up * 100;
            _demoCamera = new GameObject("Jin motion camera", typeof(Camera)).GetComponent<Camera>();
            _demoCamera.transform.SetParent(transform.parent, false);
            _demoCamera.clearFlags = CameraClearFlags.SolidColor;
            _demoCamera.backgroundColor = new Color(.88f, .91f, .94f);
            _demoCamera.targetTexture = _texture;
            _demoCamera.fieldOfView = 34;
            _demoCamera.farClipPlane = 6;
            _demoCamera.enabled = false;
            _example.SetActive(false);
            foreach (var figure in ui.GetComponentsInChildren<PoseDemoFigure>(true))
            {
                figure.enabled = false;
                var view = new GameObject("Jin motion", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                view.transform.SetParent(figure.transform.parent, false);
                view.rectTransform.anchorMin = Vector2.zero;
                view.rectTransform.anchorMax = Vector2.one;
                view.rectTransform.sizeDelta = Vector2.zero;
                view.raycastTarget = false;
                view.texture = _texture;
            }
        }

        public void Demonstrate(PoseAction pose)
        {
            _action = pose switch
            {
                PoseAction.LeftHook => _hook,
                PoseAction.LeftUppercut => _uppercut,
                PoseAction.Duck => _duck,
                PoseAction.LeftSlip => _slipLeft,
                PoseAction.RightSlip => _slipRight,
                _ => _jab
            };
            _counter = pose switch
            {
                PoseAction.Duck => _hook,
                PoseAction.LeftSlip => _cross,
                PoseAction.RightSlip => _jab,
                _ => _action
            };
            Vector3 focus = _example.transform.position + Vector3.up * .91f;
            float yaw = pose == PoseAction.LeftPunch ? -48 : pose == PoseAction.LeftUppercut ? -36 : 0;
            var angle = Quaternion.Euler(0, yaw, 0);
            _demoCamera.transform.SetPositionAndRotation(focus + angle * Vector3.forward * 3.32f, angle * Quaternion.Euler(0, 180, 0));
            _example.SetActive(true);
            _demoCamera.enabled = true;
            _started = Time.unscaledTime;
        }

        public void Rest()
        {
            _action = null;
            _example.SetActive(false);
            _demoCamera.enabled = false;
        }

        private void LateUpdate()
        {
            float elapsed = Time.unscaledTime - _started;
            if (!_inRing)
            {
                if (!_walking) _sit.SampleAnimation(_body, Mathf.Min(elapsed, _sit.length));
                return;
            }
            if (!_action)
            {
                _idle.SampleAnimation(_body, Time.unscaledTime % _idle.length);
                return;
            }
            // Peak extension in the source clips is at about 40%. Align it with NOW.
            float normalized = Mathf.Clamp01((PoseDemoFigure.Phase(elapsed) - PoseDemoFigure.Beat) * 1.45f + .4f);
            _action.SampleAnimation(_example, normalized * _action.length);
            _counter.SampleAnimation(_body, normalized * _counter.length);
        }

        private void OnDestroy()
        {
            if (_demoCamera) _demoCamera.targetTexture = null;
            if (_texture) _texture.Release();
            Destroy(_texture);
        }
    }
}
