using System.Collections.Generic;
using _00_WorkFolder.SUH.Audience.Scripts;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PoseFight.Audience.EditorTools
{
    public static class AudienceSeatPopulator
    {
        public const string RealSeatsRoot = "AudiencePlacement/RealSeats";

        public struct Result { public int audience, jurors; public Dictionary<string, int> perVariant; }

        public static Result Populate(AudienceOptimizerSettings s)
        {
            var result = new Result { perVariant = new Dictionary<string, int>() };
            GameObject root = GameObject.Find(RealSeatsRoot);
            if (root == null) { Debug.LogError("[AudienceSeatPopulator] " + RealSeatsRoot + " not found in the open scene."); return result; }

            var audience = LoadPrefabs(s.audienceModels);
            var jurors = LoadPrefabs(s.jurorModels);
            if (audience.Count == 0) { Debug.LogError("[AudienceSeatPopulator] No audience variant prefabs. Run 'Build Variant Prefabs' first."); return result; }
            if (jurors.Count == 0) jurors = audience;

            var rng = new System.Random(s.seed);

            foreach (Transform group in root.transform)
            {
                bool isJuror = s.jurorGroups.Contains(group.name);
                var pool = isJuror ? jurors : audience;
                var members = new List<AudienceMember>();
                foreach (Transform c in group)
                {
                    var m = c.GetComponent<AudienceMember>();
                    if (m != null) members.Add(m);
                }

                int last = -1, index = 0;
                foreach (var old in members)
                {
                    int pick = rng.Next(pool.Count);
                    if (pool.Count > 1 && pick == last) pick = (pick + 1 + rng.Next(pool.Count - 1)) % pool.Count;
                    last = pick;

                    Transform t = old.transform;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(pool[pick], group);
                    go.transform.SetLocalPositionAndRotation(t.localPosition, t.localRotation);
                    go.transform.localScale = t.localScale;
                    go.transform.SetSiblingIndex(t.GetSiblingIndex());
                    go.name = isJuror ? $"Juror_{++index:00}" : old.name;
                    go.SetActive(old.gameObject.activeSelf);
                    var member = go.GetComponent<AudienceMember>();
                    if (member != null) { member.StartAnim = old.StartAnim; member.SeatOffsetApplied = old.SeatOffsetApplied; }
                    Object.DestroyImmediate(old.gameObject);

                    string key = pool[pick].name;
                    result.perVariant[key] = result.perVariant.TryGetValue(key, out int n) ? n + 1 : 1;
                    if (isJuror) result.jurors++; else result.audience++;
                }
            }
            ApplySeatOffset(s);
            EditorSceneManager.MarkSceneDirty(root.scene);

            var sb = new System.Text.StringBuilder();
            foreach (var kv in result.perVariant) sb.Append(kv.Key).Append(' ').Append(kv.Value).Append(", ");
            Debug.Log($"[AudienceSeatPopulator] Audience {result.audience}, jurors {result.jurors} placed (seed {s.seed}): {sb}");
            return result;
        }

        public static int ApplySeatOffset(AudienceOptimizerSettings s)
        {
            GameObject root = GameObject.Find(RealSeatsRoot);
            if (root == null) return 0;
            int moved = 0;
            foreach (var m in root.GetComponentsInChildren<AudienceMember>(true))
            {
                float delta = s.seatForwardOffset - m.SeatOffsetApplied;
                if (Mathf.Abs(delta) < 0.0001f) continue;
                m.transform.position += m.transform.forward * delta;
                m.SeatOffsetApplied = s.seatForwardOffset;
                EditorUtility.SetDirty(m);
                EditorUtility.SetDirty(m.transform);
                moved++;
            }
            if (moved > 0) EditorSceneManager.MarkSceneDirty(root.scene);
            Debug.Log($"[AudienceSeatPopulator] Seat forward offset {s.seatForwardOffset:F2} m applied to {moved} members.");
            return moved;
        }

        static List<GameObject> LoadPrefabs(List<GameObject> models)
        {
            var list = new List<GameObject>();
            foreach (var m in models)
            {
                var p = AudienceOptimizerSettings.LoadVariantPrefab(m);
                if (p != null) list.Add(p);
                else if (m != null) Debug.LogWarning("[AudienceSeatPopulator] No variant prefab for " + m.name + " yet (Build Variant Prefabs).");
            }
            return list;
        }

        public static Dictionary<string, int> Census()
        {
            var d = new Dictionary<string, int>();
            GameObject root = GameObject.Find(RealSeatsRoot);
            if (root == null) return d;
            foreach (var m in root.GetComponentsInChildren<AudienceMember>(true))
            {
                var src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(m.gameObject);
                var near = PrefabUtility.GetCorrespondingObjectFromSource(m.gameObject);
                string key = near != null ? near.name : src != null ? src.name : "(none)";
                d[key] = d.TryGetValue(key, out int n) ? n + 1 : 1;
            }
            return d;
        }
    }
}
