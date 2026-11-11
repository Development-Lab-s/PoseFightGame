using UnityEngine;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    public class JumpPattern : AbstractPattern
    {
        public JumpPattern(GameObject patternObject)
        {
            PatternObject = patternObject;
        }

        public override void Apply()
        {
            Vector3 pos = new Vector3(0, 0, 0);
            CurrentObject = Object.Instantiate(PatternObject, pos, Quaternion.identity);
            Timing = Time.time;
        }
    }
}