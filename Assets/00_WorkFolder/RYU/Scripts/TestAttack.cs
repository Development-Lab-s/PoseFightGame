using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace _00_WorkFolder.RYU.Scripts
{
    public class TestAttack : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI text;
        private void Update()
        {
            if (Keyboard.current.pKey.wasPressedThisFrame)
            {
                Debug.Log("승리!");
                text.SetText("승리");
            }

            if (Keyboard.current.oKey.wasPressedThisFrame)
            {
                Debug.Log("패배");
                text.SetText("패배");
            }
        }
    }
}