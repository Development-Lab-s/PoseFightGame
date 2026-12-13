using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts.Data
{
    public enum MoveCategory
    {
        Attack,
        Defense
    }

    public enum MoveCue
    {
        Ring,
        Arrow,
        Region
    }

    [CreateAssetMenu(fileName = "New Tutorial Move SO", menuName = "SO/TutorialUI/Move", order = 0)]
    public sealed class TutorialMoveSO : ScriptableObject
    {
        [field: SerializeField] public PoseAction pose { get; private set; }
        [field: SerializeField] public MoveCategory category { get; private set; }
        [field: SerializeField] public string title { get; private set; }
        [field: SerializeField] public string koreanName { get; private set; }
        [field: SerializeField] public string howTo { get; private set; }
        [field: SerializeField] public string tip { get; private set; }
        [field: SerializeField] public MoveCue cue { get; private set; }
        [field: SerializeField] public Color cueColor { get; private set; } = Color.white;
        [field: SerializeField] public Vector2 cueFrom { get; private set; }
        [field: SerializeField] public Vector2 cueTo { get; private set; }
    }
}
