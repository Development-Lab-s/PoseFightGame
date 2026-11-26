using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene.Stage
{
    public class MapStage : MonoBehaviour
    {
        [SerializeField] private GameObject selectedObject;
        [SerializeField] private GameObject unselectedObject;

        public void IsSelectObject(bool isSelected)
        {
            selectedObject.SetActive(isSelected);
            unselectedObject.SetActive(!isSelected);
            
        }
        
    }
}
