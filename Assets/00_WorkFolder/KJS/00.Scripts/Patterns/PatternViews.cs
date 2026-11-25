using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    public sealed class PatternViews
    {
        private readonly RectTransform _note;
        private readonly TextMeshProUGUI _leftTimeText;
        private readonly RectTransform _startPlace;
        private readonly RectTransform _endPlace;
        private readonly RectTransform _judgeScale;
        private readonly RectTransform _punchTarget;
        private readonly RectTransform _punchApproach;
        private readonly JumpWarningGraphic _jumpWarning;
        private readonly TextMeshProUGUI _jumpTimeText;
        private readonly JumpWarningGraphic _crunchWarning;
        private readonly TextMeshProUGUI _crunchTimeText;
        private readonly Transform _movingNoteRoot;
        private readonly Vector3 _noteStartScale;
        private readonly Vector3 _approachStartScale;
        private Action _hideCurrent;

        public PatternViews(RectTransform note, TextMeshProUGUI leftTimeText,
            RectTransform startPlace, RectTransform endPlace, RectTransform judgeScale,
            RectTransform punchTarget, RectTransform punchApproach, JumpWarningGraphic jumpWarning,
            JumpWarningGraphic crunchWarning, Transform movingNoteRoot)
        {
            _note = note;
            _leftTimeText = leftTimeText;
            _startPlace = startPlace;
            _endPlace = endPlace;
            _judgeScale = judgeScale;
            _punchTarget = punchTarget;
            _punchApproach = punchApproach;
            _jumpWarning = jumpWarning;
            _crunchWarning = crunchWarning;
            _jumpTimeText = SetUpWarning(_jumpWarning);
            _crunchTimeText = SetUpWarning(_crunchWarning);
            _movingNoteRoot = movingNoteRoot;

            if (_note != null)
            {
                _noteStartScale = _note.localScale;
                _note.gameObject.SetActive(false);
            }
            if (_leftTimeText != null) _leftTimeText.gameObject.SetActive(false);
            if (_punchApproach != null) _approachStartScale = _punchApproach.localScale;
            if (_punchTarget != null) _punchTarget.gameObject.SetActive(false);
        }

        public bool ShowJumpWarning(Sequence sequence, float duration, float declineStart)
        {
            return ShowWarning(_jumpWarning, _jumpTimeText, sequence, duration, declineStart);
        }

        public bool ShowCrunchWarning(Sequence sequence, float duration, float declineStart)
        {
            return ShowWarning(_crunchWarning, _crunchTimeText, sequence, duration, declineStart);
        }

        private bool ShowWarning(JumpWarningGraphic warning, TextMeshProUGUI timer,
            Sequence sequence, float duration, float declineStart)
        {
            if (warning == null) return false;

            float pulseStart = Mathf.Clamp(declineStart, 0f, duration);
            bool restoreNoteBar = _movingNoteRoot != null && _movingNoteRoot.gameObject.activeSelf;
            if (restoreNoteBar) _movingNoteRoot.gameObject.SetActive(false);

            warning.canvasRenderer.SetAlpha(0.55f);
            UpdateWarningTime(timer, duration);
            timer.gameObject.SetActive(true);
            warning.gameObject.SetActive(true);
            _hideCurrent = () =>
            {
                warning.gameObject.SetActive(false);
                if (restoreNoteBar) _movingNoteRoot.gameObject.SetActive(true);
            };

            sequence.AppendInterval(duration);
            sequence.OnUpdate(() =>
            {
                if (!warning.gameObject.activeSelf) return;

                float elapsed = sequence.Elapsed();
                UpdateWarningTime(timer, duration - elapsed);
                float pulse = elapsed < pulseStart
                    ? 0.55f
                    : Mathf.Lerp(0.55f, 0.95f, Mathf.PingPong((elapsed - pulseStart) * 3f, 1f));
                warning.canvasRenderer.SetAlpha(pulse);
            });
            return true;
        }

        private static void UpdateWarningTime(TextMeshProUGUI timer, float remaining)
        {
            timer.text = Mathf.CeilToInt(Mathf.Max(0f, remaining)).ToString();
        }

        private TextMeshProUGUI SetUpWarning(JumpWarningGraphic warning)
        {
            if (warning == null) return null;

            warning.gameObject.SetActive(false);
            var timer = warning.GetComponentInChildren<TextMeshProUGUI>(true);
            return timer != null ? timer : CreateWarningTimeText(warning.rectTransform);
        }

        private TextMeshProUGUI CreateWarningTimeText(RectTransform warning)
        {
            var timerObject = new GameObject("Warning Time", typeof(RectTransform), typeof(CanvasRenderer));
            var rect = (RectTransform)timerObject.transform;
            rect.SetParent(warning, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(180f, 88f);

            var timer = timerObject.AddComponent<TextMeshProUGUI>();
            if (_leftTimeText != null && _leftTimeText.font != null)
            {
                timer.font = _leftTimeText.font;
                timer.fontSharedMaterial = _leftTimeText.fontSharedMaterial;
            }
            timer.alignment = TextAlignmentOptions.Center;
            timer.fontSize = 64f;
            timer.fontStyle = FontStyles.Bold;
            timer.raycastTarget = false;
            return timer;
        }

        public bool ShowPunch(Sequence sequence, float duration)
        {
            if (_punchTarget == null || _punchApproach == null) return false;

            _punchApproach.localScale = _approachStartScale;
            _punchTarget.gameObject.SetActive(true);
            _hideCurrent = () => _punchTarget.gameObject.SetActive(false);
            sequence.Append(_punchApproach.DOScale(Vector3.one, duration).SetEase(Ease.Linear));
            return true;
        }

        public bool ShowMovingNote(Sequence sequence, float duration, float declineStart)
        {
            if (_note == null || _leftTimeText == null || _startPlace == null ||
                _endPlace == null || _judgeScale == null) return false;

            declineStart = Mathf.Clamp(declineStart, 0f, duration);
            _note.anchoredPosition = _startPlace.anchoredPosition;
            _note.localScale = _noteStartScale;
            _note.gameObject.SetActive(true);
            _hideCurrent = () =>
            {
                _leftTimeText.gameObject.SetActive(false);
                _note.gameObject.SetActive(false);
            };

            sequence.Append(_note.DOAnchorPos(_endPlace.anchoredPosition, duration).SetEase(Ease.Linear));
            sequence.Insert(declineStart, _note.DOScale(_judgeScale.localScale, duration - declineStart));
            sequence.InsertCallback(declineStart, () =>
            {
                if (_note.gameObject.activeSelf) _leftTimeText.gameObject.SetActive(true);
            });
            sequence.OnUpdate(() =>
            {
                if (!_leftTimeText.gameObject.activeSelf) return;
                float remaining = Mathf.Max(0f, duration - sequence.Elapsed());
                _leftTimeText.text = Mathf.CeilToInt(remaining).ToString();
            });
            return true;
        }

        public void Hide()
        {
            Action hide = _hideCurrent;
            _hideCurrent = null;
            hide?.Invoke();
        }
    }
}
