using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts.Editor
{
    // CC_Base clips have independently animated twist tracks and joint positions.
    // Transfer their directions onto Jin's A-pose, retaining Jin's limb lengths.
    internal sealed class JinMotionBaker
    {
        private const string Suh = "Assets/00_WorkFolder/SUH/";
        private const string Folder = Suh + "TutorialUI/Jin/";
        private const string Clips = Suh + "_Animations/BossCharacter/Clips/Armature_";
        private const int Rate = 30;
        private readonly Dictionary<string, Transform> _source, _bones;
        private readonly Dictionary<Transform, Quaternion> _bind;
        private readonly GameObject _boxer, _jin;
        private readonly Transform _hips;
        private readonly Vector3 _rest;

        [MenuItem("PoseFight/Tutorial UI/Bake Jin Motions")]
        public static void Bake()
        {
            var source = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Suh + "_Models/CharacterBoxer.fbx"));
            var target = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Jin_Trainer.fbx"));
            try
            {
                var rig = new JinMotionBaker(source, target);
                rig.Record("Sit", "Boss_Walk", 2.4f);
                rig.Record("Rise", "Boss_Walk", 1.15f);
                rig.Record("Walk", "Boss_Walk");
                rig.Record("Idle", "Boxing_Idle");
                rig.Record("Jab", "Boxing_Jab");
                rig.Record("Hook", "MMA_Hook_R");
                rig.Record("Uppercut", "MMA_Uppercut_L");
                rig.Record("Cross", "MMA_Cross");
                rig.Record("Duck", "Boxing_Idle", 1.1f);
                rig.Record("SlipLeft", "Boxing_Idle", 1.1f);
                rig.Record("SlipRight", "Boxing_Idle", 1.1f);
            }
            finally
            {
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(source);
            }
        }

        private JinMotionBaker(GameObject boxer, GameObject jin)
        {
            _boxer = boxer;
            _jin = jin;
            _source = boxer.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("CC_Base_"))
                .ToDictionary(t => t.name);
            _bones = jin.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("mixamorig:"))
                .ToDictionary(t => t.name.Substring("mixamorig:".Length));
            _bind = _bones.Values.ToDictionary(t => t, t => t.localRotation);
            _hips = _bones["Hips"];
            _rest = _hips.localPosition;
        }

        private void Record(string name, string original, float duration = 0)
        {
            var source = AssetDatabase.LoadAssetAtPath<AnimationClip>(Clips + original + ".anim");
            if (duration == 0) duration = source.length;
            int frames = Mathf.RoundToInt(duration * Rate);
            var samples = new Dictionary<Transform, Quaternion[]>();
            foreach (var bone in _bind.Keys) samples.Add(bone, new Quaternion[frames + 1]);
            var positions = new Vector3[frames + 1];
            for (int i = 0; i <= frames; ++i)
            {
                float phase = (float)i / frames;
                _hips.localPosition = _rest;
                foreach (var pair in _bind) pair.Key.localRotation = pair.Value;
                if (name == "Sit" || name == "Rise") Bench(phase, name == "Rise");
                else
                {
                    bool dodge = name == "Duck" || name.StartsWith("Slip");
                    source.SampleAnimation(_boxer, dodge ? 0 : phase * source.length);
                    Match(name, phase);
                }
                positions[i] = _hips.localPosition;
                foreach (var pair in samples) pair.Value[i] = pair.Key.localRotation;
            }
            var clip = new AnimationClip { name = "Jin_" + name, frameRate = Rate };
            void Track(Transform bone, string property, int count, System.Func<int, int, float> get)
            {
                string path = AnimationUtility.CalculateTransformPath(bone, _jin.transform);
                for (int c = 0; c < count; ++c)
                {
                    var curve = new AnimationCurve();
                    bool constant = Enumerable.Range(1, frames).All(i => Mathf.Abs(get(i, c) - get(0, c)) < .00001f);
                    for (int i = 0; i <= frames; i += constant ? frames : 1)
                        curve.AddKey(new Keyframe(i * duration / frames, get(i, c)));
                    for (int i = 0; i < curve.length; ++i) curve.SmoothTangents(i, 0);
                    clip.SetCurve(path, typeof(Transform), property + "." + "xyzw"[c], curve);
                }
            }
            Track(_hips, "localPosition", 3, (i, c) => positions[i][c]);
            foreach (var pair in samples)
            {
                if (pair.Value.All(q => Quaternion.Angle(q, _bind[pair.Key]) < .05f)) continue;
                Track(pair.Key, "localRotation", 4, (i, c) => pair.Value[i][c]);
            }
            clip.EnsureQuaternionContinuity();
            string file = Folder + clip.name + ".anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(file);
            if (existing)
            {
                EditorUtility.CopySerialized(clip, existing);
                AssetDatabase.SaveAssetIfDirty(existing);
                Object.DestroyImmediate(clip);
            }
            else AssetDatabase.CreateAsset(clip, file);
        }

        private Vector3 Source(string joint) => _source["CC_Base_" + joint].position;

        private void Match(string name, float phase)
        {
            Vector3 hip = Source("Pelvis_03");
            Vector3 left = Source("L_UpperarmTwist01_043");
            Vector3 right = Source("R_UpperarmTwist01_011");
            bool walk = name == "Walk";
            float avoid = Mathf.SmoothStep(0, 1, phase / .4f) * (1 - Mathf.SmoothStep(0, 1, (phase - .55f) / .45f));
            // The demonstration faces the viewer, so screen left is Jin's positive X.
            float side = name == "SlipLeft" ? avoid : name == "SlipRight" ? -avoid : 0;
            float duck = name == "Duck" ? avoid : 0;
            float lean = Mathf.Atan2(-(right.z - left.z), right.x - left.x) * Mathf.Rad2Deg;
            Vector3 up = (left + right) * .5f - hip;
            float pitch = Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg;
            float bend = -Mathf.Atan2(up.x, up.y) * Mathf.Rad2Deg;
            Quaternion dodge = Quaternion.Euler(duck * 22, 0, -side * 24);
            _hips.position = new Vector3((hip.x - 3) * .003f + side * .095f,
                (walk ? .91f : .848f) + (hip.y - (walk ? 111 : 104)) * .005f - .265f * duck - Mathf.Abs(side) * .062f,
                (hip.z - 5) * .005f - duck * .11f);
            _bones["Spine1"].rotation = dodge * Quaternion.Euler(pitch * .8f, lean * .86f, bend * .65f) * _bones["Spine1"].rotation;
            _bones["Neck"].rotation = Quaternion.Euler(duck * 6, lean * .23f, -side * 10) *
                Quaternion.Euler(22, 0, 0);
            foreach (var sign in new[] { -1, 1 })
            {
                bool l = sign < 0;
                string s = l ? "Left" : "Right";
                Vector3 elbow = Source(l ? "L_Elbow_046" : "R_Elbow_014");
                Vector3 wrist = Source(l ? "L_Hand_049" : "R_Hand_017");
                Arm(s, dodge * (elbow - (l ? left : right)), dodge * (wrist - elbow), walk ? .25f : 1);
                Vector3 foot = Source(l ? "L_Foot_0132" : "R_Foot_0109");
                Vector3 goal = walk ? new Vector3(sign * .125f, .087f + Mathf.Max(0, foot.y - 18) * .008f, foot.z * .0085f)
                    : new Vector3(sign * .267f, .087f, sign * -.108f);
                Leg(s, goal, sign * (walk ? .1f : .45f));
            }
        }

        private void Bench(float t, bool rising)
        {
            float k = rising ? Mathf.SmoothStep(0, 1, t) : 0;
            float bow = rising ? Mathf.Sin(t * Mathf.PI) : 0;
            float breath = rising ? 0 : Mathf.Sin(t * 2 * Mathf.PI);
            _hips.position = new Vector3(0, .493f + .416f * k + .004f * breath, .055f * bow);
            _bones["Spine1"].rotation = Quaternion.Euler(6 * (1 - k) + 21 * bow, 0, 0) * _bones["Spine1"].rotation;
            _bones["Neck"].rotation = Quaternion.Euler(19 + 3 * breath + 7 * bow, 0, 0);
            foreach (int sign in new[] { -1, 1 })
            {
                string s = sign < 0 ? "Left" : "Right";
                Leg(s, new Vector3(sign * .194f, .087f, .407f - .44f * k), sign * .22f);
                Vector3 upper = new(sign * .22f, -1, .44f - .36f * k);
                Vector3 lower = Vector3.Lerp(new Vector3(-sign * .26f, -.43f, 1), new Vector3(0, -1, .5f), k);
                if (sign > 0 && !rising)
                {
                    float wave = Mathf.SmoothStep(0, 1, t * 5) * (1 - Mathf.SmoothStep(0, 1, (t - .56f) * 4));
                    upper = Vector3.Lerp(upper, new Vector3(.7f, -.55f, .52f), wave);
                    lower = Vector3.Lerp(lower, new Vector3(.22f + .23f * Mathf.Sin(t * 32), 1, .24f), wave);
                }
                Arm(s, upper, lower, .1f);
            }
        }

        private void Leg(string side, Vector3 ankle, float outward)
        {
            var thigh = _bones[side + "UpLeg"];
            var knee = _bones[side + "Leg"];
            var foot = _bones[side + "Foot"];
            Quaternion flat = foot.rotation;
            Vector3 a = knee.position - thigh.position, b = foot.position - knee.position;
            Vector3 axis = ankle - thigh.position;
            float d = Mathf.Min(axis.magnitude, a.magnitude + b.magnitude - .0001f);
            float x = (d * d + a.sqrMagnitude - b.sqrMagnitude) / (2 * d);
            Vector3 pole = Vector3.ProjectOnPlane(new Vector3(outward, 0, 1), axis).normalized;
            Vector3 upper = axis.normalized * x + pole * Mathf.Sqrt(Mathf.Max(0, a.sqrMagnitude - x * x));
            Aim(thigh, knee, upper);
            Aim(knee, foot, ankle - knee.position);
            foot.rotation = Quaternion.Euler(0, outward * 22, 0) * flat;
        }

        private void Arm(string side, Vector3 upper, Vector3 lower, float grip)
        {
            var arm = _bones[side + "Arm"];
            var elbow = _bones[side + "ForeArm"];
            var wrist = _bones[side + "Hand"];
            Aim(arm, elbow, upper);
            Aim(elbow, wrist, lower);
            Aim(wrist, _bones[side + "HandMiddle1"], lower);
            Vector3 across = (_bones[side + "HandIndex1"].position - _bones[side + "HandPinky1"].position).normalized;
            foreach (var finger in new[] { "Index", "Middle", "Ring", "Pinky" })
                for (int i = 1; i <= 3; ++i)
                {
                    var joint = _bones[side + "Hand" + finger + i];
                    joint.rotation = Quaternion.AngleAxis((side == "Left" ? 1 : -1) * grip * (i == 3 ? 48 : 64), across) * joint.rotation;
                }
        }

        private static void Aim(Transform joint, Transform end, Vector3 direction) =>
            joint.rotation = Quaternion.FromToRotation(end.position - joint.position, direction) * joint.rotation;
    }
}
