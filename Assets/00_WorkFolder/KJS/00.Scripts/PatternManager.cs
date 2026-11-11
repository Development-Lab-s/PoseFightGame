using System;
using System.Collections.Generic;
using System.Linq;
using _00_WorkFolder.KJS._00.Scripts.Patterns;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _00_WorkFolder.KJS._00.Scripts
{
    
    
    [DisallowMultipleComponent]
    public sealed class PatternManager : MonoBehaviour
    {
        public static PatternManager Instance;
        public int Score { get; private set; }
        
        [SerializeField]private List<PatternEnum> _patternEnums;
        
        private AbstractPattern CurrentPattern{get ; set;}
        
        [field: Header("Events")]
        public event Action<int> OnMissed;
        public event Action<string> OnFitted;
        public event Action<int> OnScoreAdded;
    
        [Header("Timings")]
        [SerializeField]private float perfectTiming = 0.2f;
        [SerializeField]private float goodTiming = 0.4f;
        [SerializeField]private float badTiming = 0.6f;
        private float _inputTiming;
        
        [Header("Prefabs")]
        [SerializeField]private GameObject prefab;
        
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
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                CheckTiming();
            }
            
            if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                _ = StartGame();
            }
        }

        #endregion
    
        #region Methods

        private async UniTask StartGame()
        {
            foreach (PatternEnum patternEnum in _patternEnums.ToList())
            {
                await UniTask.Delay(1000);
                switch (patternEnum)
                {
                    case PatternEnum.CRUNCH:
                        CurrentPattern = new CrunchPattern(prefab);
                        break;
                    case PatternEnum.JUMP:
                        CurrentPattern = new JumpPattern(prefab);
                        break;
                    case PatternEnum.PUNCH:
                        CurrentPattern = new PunchPattern(prefab);
                        break;
                }
                if (CurrentPattern != null)
                {
                    CurrentPattern.Apply();
                    await UniTask.Delay(1000);
                    CurrentPattern.DestroyObject();
                    CurrentPattern = null;
                }
            }
        }

        private void CheckTiming()
        {
            if (CurrentPattern == null)
            {
                int missedDamage = 10;
                OnMissed?.Invoke(missedDamage);
                OnScoreAdded?.Invoke(-1);
                return;
            }
            
            _inputTiming = Time.time;
            
            float difference = _inputTiming - CurrentPattern.Timing;
                
            if (difference <= perfectTiming)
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
        }
        #endregion
    }
}
