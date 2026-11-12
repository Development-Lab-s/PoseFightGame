using UnityEngine;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    public abstract class AbstractPattern
    {
        protected GameObject PatternObject;
        protected GameObject CurrentObject;
        public float Timing;
        
        public abstract void Apply();

        public void DestroyObject()
        {
            Object.Destroy(CurrentObject);
        }
    }
}