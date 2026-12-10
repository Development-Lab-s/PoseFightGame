using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using System;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    [DisallowMultipleComponent]
    public sealed class PatternManager : MonoBehaviour
    {
        public static PatternManager Instance;
        private AbstractPattern CurrentPattern{get ; set;}
        
        [field: Header("Events")]
        public event Action<int> OnMissed;
        public event Action<string> OnFitText;
        public event Action<int> OnScoreAdded;
    
        [Header("Timings")]
        [SerializeField]private float perfectTiming = 0.2f;
        [SerializeField]private float goodTiming = 1f;
        [SerializeField]private float badTiming = 2f;
        
        [Header("Pattern UI")]
        [SerializeField] private Transform patternImages;
        
        [SerializeField] private PatternViews _views;
        private bool _noteStarted;
        private Sequence _activeSequence;

        [Header("Combo")]
        public int goodCombo;
        public int perfectCombo;
        public int currentCombo;
        
        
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
                        continue;
                    
                    CurrentPattern = pattern;
                    _noteStarted = pattern.AcceptsTimingInput;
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
                OnFitText?.Invoke("Perfect!!");
                perfectCombo++;
                currentCombo++;
                OnScoreAdded?.Invoke(10);
            }
            else if (difference <= goodTiming)
            {
                goodCombo++;
                currentCombo++;
                OnFitText?.Invoke("Good!");
                OnScoreAdded?.Invoke(5);
            }
            else if (difference <= badTiming)
            {
                perfectCombo = 0;
                goodCombo = 0;
                OnFitText?.Invoke("Bad");
                OnScoreAdded?.Invoke(2);
            }
            else
            {
                ReportMiss();
            }
        }

        private void ReportMiss()
        {
            OnFitText?.Invoke("Missed...");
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
