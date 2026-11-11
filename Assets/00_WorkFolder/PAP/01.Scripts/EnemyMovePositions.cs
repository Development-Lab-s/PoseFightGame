using System;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts
{
    public class EnemyMovePositions : MonoBehaviour
    {
        [SerializeField] private Transform[] enemyPositionPoint;
        private int currentPoint;
        
        public Transform GetNextPoint()
        {
            return enemyPositionPoint[++currentPoint % enemyPositionPoint.Length];
        }

        public void Reset()
        {
            currentPoint = 0;
        }
    }
}