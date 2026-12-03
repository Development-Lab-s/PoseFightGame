using UnityEngine;
using UnityEngine.EventSystems;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene.Stage
{
    public class ClickEventZone : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private MapStage thisMapStage;
        public void OnPointerClick(PointerEventData eventData)
        {
            SelectStageHandler.Instance.MoveStage(thisMapStage);
        }
    }
}
