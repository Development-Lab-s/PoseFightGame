using DefaultNamespace;
using UnityEngine;

public enum PoseRate : int
{
    fail = 0,
    bad = 1,
    good = 2,
    perfect = 3,
}

public class CheckPoseSystem : MonoBehaviour
{
    public int IsPosed(PoseDataSO poseData)
    {
        return (int)PoseRate.bad;
    }
}
