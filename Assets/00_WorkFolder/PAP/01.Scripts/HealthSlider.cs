using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts
{
    public class HealthSlider : MonoBehaviour
    {
        [SerializeField] private Slider slider;

        public void ChangeHealthPoint(int health, int maxHealth)
        {
            slider.value = (float)health / maxHealth;
        }
    }
}