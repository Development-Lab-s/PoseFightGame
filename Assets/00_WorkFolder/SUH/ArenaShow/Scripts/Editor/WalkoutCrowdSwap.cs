using System.Collections.Generic;
using System.Globalization;
using _00_WorkFolder.SUH.ArenaShow.Scripts;
using _00_WorkFolder.SUH.Audience.Scripts;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PoseFight.ArenaShow.EditorTools
{
    public static class WalkoutCrowdSwap
    {
        const string CardsDir = "Assets/00_WorkFolder/SUH/Audience/Cards/";
        const string SeatCsv = CardsDir + "SeatAnchors.csv";
        const string SeatedPrefab = "Assets/00_WorkFolder/SUH/Audience/Prefabs/AudienceSeated.prefab";
        const string CardsRoot = "AudiencePlacement/CrowdCards";
        const string RealSeatsRoot = "AudiencePlacement/RealSeats";
        const string GroupName = "WalkoutAisle";
        const string CutSuffix = "_WalkoutCut";

        const float HalfWidth = 7.5f;

        const float AisleClear = 2f;

        static readonly Vector3 DefaultGatePos = new Vector3(0f, 14.9f, -84f);
        const float GateFacadeHalfWidth = 4.4f + 0.6f;
        const float GateFacadeFront = 1.3f + 0.6f;

        const float MemberForward = 0.275f;
        const float MemberDrop = 0.700f;

        struct Seat
        {
            public string stand;
            public int row;
            public float padTop, backX, backZ, fx, fz;

            public Vector3 MemberPos => new Vector3(backX + fx * MemberForward, padTop - MemberDrop, backZ + fz * MemberForward);
            public Quaternion MemberRot => Quaternion.LookRotation(new Vector3(fx, 0f, fz), Vector3.up);
        }

        [MenuItem("PoseFight/Arena Show/Walkout Crowd: Cards -> 3D Audience")]
        public static void Apply()
        {
            GameObject cardsRoot = GameObject.Find(CardsRoot);
            GameObject realRoot = GameObject.Find(RealSeatsRoot);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SeatedPrefab);
            var csv = AssetDatabase.LoadAssetAtPath<TextAsset>(SeatCsv);
            if (cardsRoot == null || realRoot == null || prefab == null || csv == null)
            {
                Debug.LogError($"[WalkoutCrowdSwap] 필요한 것을 찾지 못했습니다: {CardsRoot}={cardsRoot != null}, {RealSeatsRoot}={realRoot != null}, prefab={prefab != null}, csv={csv != null}");
                return;
            }

            Restore(false);

            AudienceMember template = realRoot.GetComponentInChildren<AudienceMember>(true);

            List<Aisle> aisles = FindAisles();

            Dictionary<string, List<Seat>> seatsByStand = LoadSeats(csv.text);

            var spawn = new List<Seat>();
            int cutMeshes = 0;
            foreach (MeshFilter mf in cardsRoot.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh src = mf.sharedMesh;
                if (src == null) continue;
                string stand = src.name.Replace("_Cards", "");
                if (!seatsByStand.TryGetValue(stand, out List<Seat> seats)) continue;

                var pivots = new List<Vector4>();
                src.GetUVs(2, pivots);
                if (pivots.Count != src.vertexCount || src.vertexCount % 4 != 0)
                {
                    Debug.LogWarning($"[WalkoutCrowdSwap] {src.name}: 카드 피벗(UV2)이 없어 건너뜀. Tools/Audience/Bake Crowd Card Pivots 를 먼저 실행하세요.");
                    continue;
                }

                Vector3[] verts = src.vertices;
                var removed = new HashSet<int>();
                int cards = src.vertexCount / 4;
                for (int c = 0; c < cards; c++)
                {
                    Vector4 p = pivots[c * 4];
                    float cardHalfW = 0.5f * Vector3.Distance(verts[c * 4], verts[c * 4 + 1]);
                    if (InsideGateStructure(mf.transform.TransformPoint(new Vector3(p.x, p.y, p.z)), cardHalfW, aisles))
                    {
                        removed.Add(c);
                        continue;
                    }
                    var pivotXZ = new Vector2(p.x, p.z);
                    if (DistanceToAisles(pivotXZ, aisles) > HalfWidth + 2f) continue;

                    Seat seat = Nearest(seats, pivotXZ);
                    Vector3 mp = seat.MemberPos;
                    var mpXZ = new Vector2(mp.x, mp.z);
                    if (DistanceToAisles(mpXZ, aisles) > HalfWidth) continue;
                    if (InsideGateFacade(mp, aisles)) continue;
                    if (DistanceToAisles(mpXZ, aisles) < AisleClear)
                    {
                        removed.Add(c);
                        continue;
                    }

                    removed.Add(c);
                    spawn.Add(seat);
                }
                if (removed.Count == 0) continue;

                Mesh cut = BuildCutMesh(src, removed);
                Undo.RecordObject(mf, "Walkout crowd swap");
                mf.sharedMesh = cut;
                cutMeshes++;
            }

            var group = new GameObject(GroupName);
            Undo.RegisterCreatedObjectUndo(group, "Walkout crowd swap");
            group.transform.SetParent(realRoot.transform, false);

            spawn.Sort((a, b) => a.stand != b.stand ? string.CompareOrdinal(a.stand, b.stand)
                : a.row != b.row ? a.row.CompareTo(b.row) : a.backX.CompareTo(b.backX));
            for (int i = 0; i < spawn.Count; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group.transform);
                go.name = $"Audience_W{i + 1:000}";
                go.transform.SetPositionAndRotation(spawn[i].MemberPos, spawn[i].MemberRot);
                if (template != null) MatchLook(go, template.gameObject);
            }

            var audienceSettings = PoseFight.Audience.EditorTools.AudienceOptimizerSettings.Load();
            if (audienceSettings.audienceModels.Exists(m => PoseFight.Audience.EditorTools.AudienceOptimizerSettings.LoadVariantPrefab(m) != null))
                PoseFight.Audience.EditorTools.AudienceSeatPopulator.Populate(audienceSettings);

            EditorSceneManager.MarkSceneDirty(group.scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = group;
            Debug.Log($"[WalkoutCrowdSwap] 입장 통로 {aisles.Count}곳 양옆 카드 {spawn.Count}장을 3D 관중으로 교체 (카드 메시 {cutMeshes}개 수정, 통로 좌우 {HalfWidth}m).");
        }

        struct Aisle
        {
            public Vector2 from;
            public Matrix4x4 toGateLocal;
        }

        static List<Aisle> FindAisles()
        {
            var list = new List<Aisle>();
            foreach (WalkoutGate g in Object.FindObjectsByType<WalkoutGate>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                Transform t = g.transform;
                list.Add(new Aisle { from = new Vector2(t.position.x, t.position.z), toGateLocal = t.worldToLocalMatrix });
            }
            if (list.Count == 0)
                list.Add(new Aisle
                {
                    from = new Vector2(DefaultGatePos.x, DefaultGatePos.z),
                    toGateLocal = Matrix4x4.Translate(-DefaultGatePos)
                });
            return list;
        }

        static float DistanceToAisles(Vector2 p, List<Aisle> aisles)
        {
            float best = float.MaxValue;
            foreach (Aisle a in aisles) best = Mathf.Min(best, DistanceToSegment(p, a.from, Vector2.zero));
            return best;
        }

        const float TunnelBack = -1.2f - 6.4f;
        const float GateTop = 6.6f;
        const float GateBottom = -3f;

        static bool InsideGateStructure(Vector3 pivotWorld, float halfW, List<Aisle> aisles)
        {
            foreach (Aisle a in aisles)
            {
                Vector3 l = a.toGateLocal.MultiplyPoint3x4(pivotWorld);
                if (l.z >= GateFacadeFront || l.z < TunnelBack - halfW) continue;
                if (Mathf.Abs(l.x) >= GateFacadeHalfWidth) continue;
                if (l.y >= GateTop || l.y < GateBottom) continue;
                return true;
            }
            return false;
        }

        static bool InsideGateFacade(Vector3 worldPos, List<Aisle> aisles)
        {
            foreach (Aisle a in aisles)
            {
                Vector3 l = a.toGateLocal.MultiplyPoint3x4(worldPos);
                if (Mathf.Abs(l.x) < GateFacadeHalfWidth && l.z < GateFacadeFront) return true;
            }
            return false;
        }

        [MenuItem("PoseFight/Arena Show/Walkout Crowd: Restore Cards")]
        public static void RestoreMenu() => Restore(true);

        static void Restore(bool log)
        {
            int members = 0, meshes = 0;
            GameObject realRoot = GameObject.Find(RealSeatsRoot);
            Transform group = realRoot != null ? realRoot.transform.Find(GroupName) : null;
            if (group != null)
            {
                members = group.childCount;
                Undo.DestroyObjectImmediate(group.gameObject);
            }

            GameObject cardsRoot = GameObject.Find(CardsRoot);
            if (cardsRoot != null)
            {
                foreach (MeshFilter mf in cardsRoot.GetComponentsInChildren<MeshFilter>(true))
                {
                    Mesh m = mf.sharedMesh;
                    if (m == null || !m.name.EndsWith(CutSuffix)) continue;
                    var original = AssetDatabase.LoadAssetAtPath<Mesh>(CardsDir + m.name.Substring(0, m.name.Length - CutSuffix.Length) + ".asset");
                    if (original == null) { Debug.LogWarning($"[WalkoutCrowdSwap] {m.name} 의 원본 카드 메시를 찾지 못했습니다."); continue; }
                    Undo.RecordObject(mf, "Restore walkout crowd cards");
                    mf.sharedMesh = original;
                    meshes++;
                }
                EditorSceneManager.MarkSceneDirty(cardsRoot.scene);
            }

            if (log) Debug.Log($"[WalkoutCrowdSwap] 되돌림: 3D 관중 {members}명 삭제, 카드 메시 {meshes}개 원본으로.");
        }

        static Mesh BuildCutMesh(Mesh src, HashSet<int> removedCards)
        {
            Mesh cut = Object.Instantiate(src);
            cut.name = src.name + CutSuffix;
            for (int s = 0; s < src.subMeshCount; s++)
            {
                int[] tris = src.GetTriangles(s);
                var keep = new List<int>(tris.Length);
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    if (removedCards.Contains(tris[i] / 4)) continue;
                    keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]);
                }
                cut.SetTriangles(keep, s, false);
            }

            string path = CardsDir + cut.name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(cut, existing);
                existing.name = cut.name;
                Object.DestroyImmediate(cut);
                for (int s = 0; s < existing.subMeshCount; s++) existing.SetTriangles(existing.GetTriangles(s), s, false);
                existing.UploadMeshData(false);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(cut, path);
            return cut;
        }

        static void MatchLook(GameObject go, GameObject template)
        {
            var parts = new Dictionary<string, SkinnedMeshRenderer>();
            foreach (var smr in template.GetComponentsInChildren<SkinnedMeshRenderer>(true)) parts[smr.name] = smr;

            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!parts.TryGetValue(smr.name, out SkinnedMeshRenderer t)) continue;
                smr.gameObject.SetActive(t.gameObject.activeSelf);
                if (!t.gameObject.activeSelf) continue;
                smr.sharedMesh = t.sharedMesh;
                smr.sharedMaterials = t.sharedMaterials;
                smr.localBounds = t.localBounds;
                smr.shadowCastingMode = ShadowCastingMode.Off;
                smr.receiveShadows = false;
                smr.skinnedMotionVectors = false;
                smr.updateWhenOffscreen = false;
            }
        }

        static Dictionary<string, List<Seat>> LoadSeats(string text)
        {
            var result = new Dictionary<string, List<Seat>>();
            string[] lines = text.Split('\n');
            CultureInfo inv = CultureInfo.InvariantCulture;
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;
                string[] p = line.Split(',');
                if (p.Length < 7) continue;
                var s = new Seat
                {
                    stand = p[0],
                    padTop = float.Parse(p[1], inv),
                    backX = float.Parse(p[2], inv),
                    backZ = float.Parse(p[3], inv),
                    fx = float.Parse(p[4], inv),
                    fz = float.Parse(p[5], inv),
                    row = int.Parse(p[6], inv),
                };
                if (!result.TryGetValue(s.stand, out List<Seat> list)) result[s.stand] = list = new List<Seat>();
                list.Add(s);
            }
            return result;
        }

        static Seat Nearest(List<Seat> seats, Vector2 xz)
        {
            Seat best = seats[0];
            float bestD = float.MaxValue;
            foreach (Seat s in seats)
            {
                float d = (new Vector2(s.backX, s.backZ) - xz).sqrMagnitude;
                if (d < bestD) { bestD = d; best = s; }
            }
            return best;
        }

        static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
