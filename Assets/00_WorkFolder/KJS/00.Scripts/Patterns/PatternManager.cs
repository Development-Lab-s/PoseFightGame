using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    [DisallowMultipleComponent]
    public sealed class PatternManager : MonoBehaviour
    {
        public static PatternManager Instance;
        private AbstractPattern CurrentPattern{get ; set;}
        
        [field: Header("Events")]
        public event Action<int> OnMissed;
        public event Action<string> OnFitted;
        public event Action<int> OnScoreAdded;
    
        [Header("Timings")]
        [SerializeField]private float perfectTiming = 0.2f;
        [SerializeField]private float goodTiming = 1f;
        [SerializeField]private float badTiming = 2f;
        
        [Header("Objects")]
        [SerializeField]private RectTransform note;
        [SerializeField]private TextMeshProUGUI leftTimeText;
        [SerializeField]private RectTransform startPlace;
        [SerializeField]private RectTransform endPlace;
        [SerializeField] private RectTransform judgeScale;

        [Header("Punch UI")]
        [SerializeField] private RectTransform punchTarget;
        [SerializeField] private RectTransform punchApproach;
        
        private PatternViews _views;
        private bool _noteStarted;
        private Sequence _activeSequence;
        
        
        [SerializeReference] private List<AbstractPattern> patterns;
        
        #region LifeCycle
    
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;

            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            // Recover the bindings from the existing scene hierarchy if the Inspector references are missing.
            Transform movingNoteRoot = transform.Find("Canvas/PunchBar");
            if (movingNoteRoot != null)
            {
                if (note == null) note = movingNoteRoot.Find("Note") as RectTransform;
                if (startPlace == null) startPlace = movingNoteRoot.Find("StartPlace") as RectTransform;
                if (endPlace == null) endPlace = movingNoteRoot.Find("EndPlace") as RectTransform;
                if (judgeScale == null) judgeScale = movingNoteRoot.Find("JudgeScale") as RectTransform;
            }

            if (leftTimeText == null && note != null)
            {
                leftTimeText = note.GetComponentInChildren<TextMeshProUGUI>(true);
            }
            if (punchTarget == null) punchTarget = transform.Find("Canvas/Punch Target") as RectTransform;
            if (punchApproach == null && punchTarget != null)
            {
                punchApproach = punchTarget.Find("Punch Approach") as RectTransform;
            }

            var jumpWarning = transform.Find("Canvas/Jump Warning")?.GetComponent<JumpWarningGraphic>();
            var crunchWarning = transform.Find("Canvas/Crunch Warning")?.GetComponent<JumpWarningGraphic>();
            _views = new PatternViews(note, leftTimeText, startPlace, endPlace, judgeScale,
                punchTarget, punchApproach, jumpWarning, crunchWarning, movingNoteRoot);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                CheckTiming();
            }

            if (keyboard.eKey.wasPressedThisFrame && _activeSequence == null)
            {
                StartGame().Forget();
            }
        }

        private void OnDestroy()
        {
            _activeSequence?.Kill();
        }

        #endregion

        #region Methods

        private async UniTask StartGame()
        {
            foreach (var pattern in patterns)
            {
                if (pattern == null) continue;

                Sequence sequence = DOTween.Sequence().Pause().SetAutoKill(false);
                _activeSequence = sequence;

                try
                {
                    if (!pattern.Apply(sequence, _views))
                    {
                        Debug.LogError($"Configure the UI for {pattern.GetType().Name} on PatternManager.", this);
                        continue;
                    }

                    CurrentPattern = pattern;
                    _noteStarted = true;
                    sequence.OnComplete(() =>
                    {
                        if (!_noteStarted) return;

                        NoteStop();
                        if (pattern.MissOnTimeout) ReportMiss();
                    });
                    sequence.Play();

                    await UniTask.WaitUntil(() => !sequence.IsActive() || sequence.IsComplete(),
                        cancellationToken: destroyCancellationToken);
                }
                finally
                {
                    sequence.Kill();
                    if (this != null) NoteStop();
                    _activeSequence = null;
                    CurrentPattern = null;
                }
            }
        }

        private void CheckTiming()
        {
            if (!_noteStarted) return;
            if (CurrentPattern == null)
            {
                ReportMiss();
                return;
            }
            
            float difference = CurrentPattern.DurationSecond - _activeSequence.Elapsed();
            NoteStop();
            
            if (difference<= perfectTiming)
            {
                OnFitted?.Invoke("Perfect!!");
                OnScoreAdded?.Invoke(10);
            }
            else if (difference <= goodTiming)
            {
                OnFitted?.Invoke("Good!");
                OnScoreAdded?.Invoke(5);
            }
            else if (difference <= badTiming)
            {
                OnFitted?.Invoke("Bad");
                OnScoreAdded?.Invoke(2);
            }
            else
            {
                ReportMiss();
            }
        }

        private void ReportMiss()
        {
            OnFitted?.Invoke("Missed...");
            OnMissed?.Invoke(10);
            OnScoreAdded?.Invoke(-1);
        }

        private void NoteStop()
        {
            _noteStarted = false;
            _views.Hide();
        }

        #endregion
    }
}
