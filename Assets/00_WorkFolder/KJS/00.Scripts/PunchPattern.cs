using UnityEngine;

namespace _00_WorkFolder.KJS._00.Scripts
{
    public class Pattern
    {
        public GameObject patternObject;
        private GameObject _currentObject;
        public float Timing;

        public Pattern(GameObject patternObject)
        {
            this.patternObject = patternObject;
        }
        public void Apply()
        {
            Vector3 pos = new Vector3(0, 0, 0);
            _currentObject = Object.Instantiate(patternObject, pos, Quaternion.identity);
            Timing = Time.time;
        }

        public void DestroyObject()
        {
            _currentObject.SetActive(false);
        }
    }
}