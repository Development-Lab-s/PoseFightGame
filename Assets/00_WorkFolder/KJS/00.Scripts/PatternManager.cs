using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _00_WorkFolder.KJS._00.Scripts
{
    public sealed class PatternManager : MonoBehaviour
    {
        public static PatternManager Instance;
        public List<Pattern> Patterns;
        [SerializeField]private Pattern _currentPattern;
        [SerializeField]private GameObject prefab;
        public event Action<int> OnMissed;
        public event Action<string> OnFitted;
        public event Action<int> OnScoreAdded;
    
        [Header("Timings")]
        [SerializeField]private float perfectTiming = 0.2f;
        [SerializeField]private float goodTiming = 0.4f;
        [SerializeField]private float badTiming = 0.6f;
        private float _inputTiming;
        
        public int Score { get; private set; }
    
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
            Patterns = new List<Pattern>();
            Patterns.Add(new Pattern(prefab));
            Patterns.Add(new Pattern(prefab));
        }

        private void Update()
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                CheckTiming();
            }
            
            if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                StartGame().Forget();
            }
        }

        #endregion
    
        #region Methods
        public async UniTask StartGame()
        {
            foreach (var pattern in Patterns.ToList())
            {
                await UniTask.Delay(1000);
                _currentPattern = pattern;
                pattern.Apply();
                await UniTask.Delay(1000);
                pattern.DestroyObject();
                _currentPattern = null;
            }
        }

        public void CheckTiming()
        {
            if (_currentPattern == null)
            {
                int missedDamage = 10;
                OnMissed?.Invoke(missedDamage);
                OnScoreAdded?.Invoke(-1);
                return;
            }
            
            _inputTiming = Time.time;
            
            float difference = _inputTiming - _currentPattern.Timing;
                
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
