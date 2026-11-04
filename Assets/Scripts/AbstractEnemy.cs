using System.Collections.Generic;
using UnityEngine;

namespace DefaultNamespace
{
    public abstract class AbstractEnemy : MonoBehaviour
    {
         private List<PatternDataSO> _patternData;

         public void Initialize(List<PatternDataSO> patternData)
         {
             _patternData = patternData;
         }

         public void ActPattern()
         {
             
         }
    }
}