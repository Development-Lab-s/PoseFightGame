using _00_WorkFolder.KJS._00.Scripts.Patterns;
using UnityEngine;

namespace _00_WorkFolder.KJS._00.Scripts
{
    public class PunchPattern : AbstractPattern
    {
        public PunchPattern(GameObject patternObject)
        {
            this.PatternObject = patternObject;
        }

        public override void Apply()
        {
            Vector3 pos = new Vector3(0, 0, 0);
            CurrentObject = Object.Instantiate(PatternObject, pos, Quaternion.identity);
            Timing = Time.time;
        }
        
    }
}