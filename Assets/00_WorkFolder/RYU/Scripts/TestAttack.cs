using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace _00_WorkFolder.RYU.Scripts
{
    public class TestAttack : MonoBehaviour
    {
        [Header("Scenes name")]
        [SerializeField] private string mainSceneName;
        
        [Header("UI Elements")]
        [SerializeField] private TextMeshProUGUI text;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Button goMainBtn;

        private void Start()
        {
            resultPanel.SetActive(false);
            goMainBtn.onClick.AddListener(() => SceneManager.LoadScene(mainSceneName));
        }

        private void Update()
        {
            if (Keyboard.current.pKey.wasPressedThisFrame)
            {
                Debug.Log("승리!");
                resultPanel.SetActive(true);
                text.SetText("Winner");
            }

            if (Keyboard.current.oKey.wasPressedThisFrame)
            {
                Debug.Log("패배");
                resultPanel.SetActive(true);
                text.SetText("Lose");
            }
        }
    }
}