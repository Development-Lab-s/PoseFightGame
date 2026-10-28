using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace _00_WorkFolder.RYU.Scripts
{
    public class UIManager : MonoBehaviour
    {
        [SerializeField] private string stageScene;
        
        public static UIManager Instance;
        public Button gameStartBtn;

        private void Awake()
        {
            if (Instance == null)
                Instance = this;
            else if (Instance != this)
                Destroy(gameObject);
        }

        public void Start()
        {
            gameStartBtn.onClick.AddListener(() => SceneManager.LoadScene(stageScene));
        }
        
    }
}
