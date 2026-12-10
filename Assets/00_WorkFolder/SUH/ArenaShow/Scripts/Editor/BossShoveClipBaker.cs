using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PoseFight.ArenaShow.EditorTools
{
    /// <summary>
    /// 보스 입장 걷기 중 옆 관중을 밀치는 클립(Armature_Boss_Walk_Shove)을 굽는다.
    /// - 하체·몸통: 걷기 클립 2보(2.33초) 그대로.
    /// - 팔(쇄골 아래 + 장갑 + 손가락 보조 본): Cross 의 뻗은 팔을 "어깨 + 진행 방향" 기준으로 옮겨 붙인다.
    ///   (Cross 는 몸을 숙인 채 뻗어서, 척추 기준으로 옮기면 서 있는 몸에서는 팔이 아래로 처진다)
    /// - 상체 전체를 허리 기준으로 Yaw 만큼 옆으로 돌리고, 팔은 Pitch 만큼 아래로 눌러 관중 가슴 높이를 민다.
    /// 리그가 평평하게 풀려 있어서(장갑·손가락·머리 보조 본이 Armature 바로 아래) 본 이름으로 부위를 나눈다.
    /// </summary>
    public static class BossShoveClipBaker
    {
        const string ClipDir = "Assets/00_WorkFolder/SUH/_Animations/BossCharacter/Clips/";
        const string OutName = "Armature_Boss_Walk_Shove";
        const string BossName = "CharacterBoxer";

        /// <summary>상체를 옆으로 돌리는 각도 (+ = 보스 오른쪽).</summary>
        const float Yaw = 70f;
        /// <summary>뻗은 팔을 아래로 누르는 각도.</summary>
        const float Pitch = 35f;
        /// <summary>Cross 에서 팔이 다 뻗은 시점(초).</summary>
        const float CrossReach = 0.40f;

        // 클립 시간(초): 팔이 올라오기 시작 → 다 밀침 → 유지 → 원래 걷기로
        const float InStart = 0.40f, InEnd = 0.85f, OutStart = 1.35f, OutEnd = 1.90f;
        const float ReachStart = 0.50f, ReachEnd = 0.95f;

        static readonly string[] LowerKeys = { "Pelvis", "Knee", "Foot", "Calf", "Thigh", "Toe" };
        static readonly string[] ArmKeys = { "Clavicle", "glove", "Finger", "Hand", "Elbow", "arm" };

        enum Part { Root, Lower, Torso, Arm, Upper }

        [MenuItem("PoseFight/Arena Show/Bake Boss Shove Clip")]
        public static void Bake()
        {
            GameObject boss = GameObject.Find(BossName);
            if (boss == null) { Debug.LogError($"[BossShoveClipBaker] 씬에서 {BossName} 를 찾지 못했습니다."); return; }
            var walk = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipDir + "Armature_Boss_Walk.anim");
            var cross = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipDir + "Armature_MMA_Cross.anim");

            GameObject rig = Object.Instantiate(boss.GetComponentInChildren<Animator>(true).gameObject);
            rig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            rig.transform.localScale = Vector3.one;
            try
            {
                AnimationClip clip = BakeClip(rig, walk, cross);
                Save(clip);
            }
            finally
            {
                Object.DestroyImmediate(rig);
            }
        }

        static AnimationClip BakeClip(GameObject rig, AnimationClip walk, AnimationClip cross)
        {
            Transform armature = rig.transform.Find("Armature");
            Transform waist = armature.Find("CC_Base_Waist_06");
            Transform spine = waist.Find("CC_Base_Spine01_07/CC_Base_Spine02_08");
            Transform clavL = spine.Find("CC_Base_L_Clavicle_041");
            Transform clavR = spine.Find("CC_Base_R_Clavicle_09");

            Transform[] bones = armature.GetComponentsInChildren<Transform>(true);
            int n = bones.Length;
            var parts = new Part[n];
            for (int i = 0; i < n; i++) parts[i] = Classify(bones[i], armature, waist, spine);

            var curves = new Dictionary<(string, string), AnimationCurve>();
            var reachPos = new Vector3[n];
            var reachRot = new Quaternion[n];
            var pos = new Vector3[n];
            var rot = new Quaternion[n];
            var scale = new Vector3[n];

            float length = walk.length * 2f;
            int frames = Mathf.RoundToInt(length * 30f);
            for (int f = 0; f <= frames; f++)
            {
                float t = f / 30f;

                // 팔 뻗기 자세 (어깨 중심 + 진행 방향 기준 상대값)
                cross.SampleAnimation(rig, Mathf.Lerp(0.05f, CrossReach, Smooth(ReachStart, ReachEnd, t)));
                Frame(clavL, clavR, out Vector3 shoulderB, out Quaternion headingB);
                for (int i = 0; i < n; i++)
                {
                    reachPos[i] = Quaternion.Inverse(headingB) * (bones[i].position - shoulderB);
                    reachRot[i] = Quaternion.Inverse(headingB) * bones[i].rotation;
                }

                // 걷기 자세
                walk.SampleAnimation(rig, t % walk.length);
                for (int i = 0; i < n; i++)
                {
                    pos[i] = bones[i].position;
                    rot[i] = bones[i].rotation;
                    scale[i] = bones[i].localScale;
                }
                Frame(clavL, clavR, out Vector3 shoulderA, out Quaternion headingA);

                float w = Smooth(InStart, InEnd, t) * (1f - Smooth(OutStart, OutEnd, t));
                Vector3 pivot = waist.position;
                Quaternion turn = Quaternion.AngleAxis(Yaw * w, Vector3.up);
                Quaternion press = Quaternion.AngleAxis(-Pitch * w, Vector3.right);

                for (int i = 0; i < n; i++)
                {
                    if (parts[i] == Part.Root) continue;
                    Vector3 p = pos[i];
                    Quaternion r = rot[i];
                    if (parts[i] == Part.Arm)
                    {
                        Vector3 walkRel = Quaternion.Inverse(headingA) * (pos[i] - shoulderA);
                        Quaternion walkRot = Quaternion.Inverse(headingA) * rot[i];
                        Vector3 rel = press * Vector3.Lerp(walkRel, reachPos[i], w);
                        Quaternion relRot = press * Quaternion.Slerp(walkRot, reachRot[i], w);
                        p = shoulderA + headingA * rel;
                        r = headingA * relRot;
                    }
                    if (parts[i] != Part.Lower)
                    {
                        p = pivot + turn * (p - pivot);
                        r = turn * r;
                    }
                    bones[i].SetPositionAndRotation(p, r);
                    bones[i].localScale = scale[i];
                }

                for (int i = 0; i < n; i++) Record(curves, rig.transform, bones[i], t);
            }

            var clip = new AnimationClip { frameRate = 30f };
            foreach (var kv in curves) clip.SetCurve(kv.Key.Item1, typeof(Transform), kv.Key.Item2, kv.Value);
            clip.EnsureQuaternionContinuity();
            return clip;
        }

        static Part Classify(Transform t, Transform armature, Transform waist, Transform spine)
        {
            if (t == armature) return Part.Root;
            if (t == waist || t == spine || t == spine.parent) return Part.Torso;
            for (Transform p = t; p != armature; p = p.parent)
                foreach (string key in LowerKeys)
                    if (p.name.Contains(key)) return Part.Lower;
            for (Transform p = t; p != armature; p = p.parent)
                foreach (string key in ArmKeys)
                    if (p.name.Contains(key)) return Part.Arm;
            return Part.Upper;
        }

        /// <summary>양 어깨 가운데 + 수평 진행 방향(어깨선에 수직).</summary>
        static void Frame(Transform clavL, Transform clavR, out Vector3 center, out Quaternion heading)
        {
            center = (clavL.position + clavR.position) * 0.5f;
            Vector3 right = clavR.position - clavL.position;
            right.y = 0f;
            heading = Quaternion.LookRotation(Vector3.Cross(right.normalized, Vector3.up) * -1f, Vector3.up);
        }

        static readonly string[] Props =
        {
            "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z",
            "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w",
            "m_LocalScale.x", "m_LocalScale.y", "m_LocalScale.z"
        };

        static void Record(Dictionary<(string, string), AnimationCurve> curves, Transform root, Transform bone, float t)
        {
            string path = AnimationUtility.CalculateTransformPath(bone, root);
            Vector3 p = bone.localPosition;
            Quaternion r = bone.localRotation;
            Vector3 s = bone.localScale;
            float[] values = { p.x, p.y, p.z, r.x, r.y, r.z, r.w, s.x, s.y, s.z };
            for (int k = 0; k < Props.Length; k++)
            {
                if (!curves.TryGetValue((path, Props[k]), out AnimationCurve curve))
                    curves[(path, Props[k])] = curve = new AnimationCurve();
                curve.AddKey(new Keyframe(t, values[k]));
            }
        }

        static void Save(AnimationClip clip)
        {
            string path = ClipDir + OutName + ".anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing == null)
            {
                clip.name = OutName;
                AssetDatabase.CreateAsset(clip, path);
            }
            else
            {
                EditorUtility.CopySerialized(clip, existing);
                existing.name = OutName;
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(clip);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[BossShoveClipBaker] {path} 저장 (상체 {Yaw}°, 팔 아래 {Pitch}°)");
        }

        static float Smooth(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
    }
}
