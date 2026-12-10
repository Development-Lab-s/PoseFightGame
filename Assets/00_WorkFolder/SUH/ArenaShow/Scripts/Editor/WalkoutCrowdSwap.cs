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
    /// <summary>
    /// 입장(워크아웃) 통로 양옆의 관중 카드(2D 이미지)를 실제 3D 관중으로 바꾼다.
    /// - 대상: 씬의 모든 입장 게이트(남쪽 선수 / 북쪽 보스) → 링으로 내려오는 계단 통로 중심에서 좌우 HalfWidth(m) 안의 카드 좌석.
    ///   게이트 정면 벽 안/뒤에 숨은 좌석은 그대로 둔다.
    /// - 카드 원본 메시(Stand_N_Cards.asset)는 건드리지 않고, 그 좌석 카드만 뺀 복사본
    ///   (Stand_N_Cards_WalkoutCut.asset)을 씬의 CrowdCards 에 연결한다.
    /// - 3D 관중(AudienceSeated)은 AudiencePlacement/RealSeats/WalkoutAisle 아래에 기존 RealSeats 와 같은 규칙으로 앉힌다.
    ///   (RealSeats 아래라서 Tools/Audience/Audience Optimizer 의 Populate Seats 로 같이 랜덤 변형이 됨)
    /// 다시 실행하면 먼저 되돌린 뒤 새로 만든다. 되돌리기: Walkout Crowd: Restore Cards.
    /// </summary>
    public static class WalkoutCrowdSwap
    {
        const string CardsDir = "Assets/00_WorkFolder/SUH/Audience/Cards/";
        const string SeatCsv = CardsDir + "SeatAnchors.csv";
        const string SeatedPrefab = "Assets/00_WorkFolder/SUH/Audience/Prefabs/AudienceSeated.prefab";
        const string CardsRoot = "AudiencePlacement/CrowdCards";
        const string RealSeatsRoot = "AudiencePlacement/RealSeats";
        const string GroupName = "WalkoutAisle";
        const string CutSuffix = "_WalkoutCut";

        /// <summary>통로 중심선에서 좌우 몇 m 안의 좌석을 3D 로 바꿀지.</summary>
        const float HalfWidth = 7.5f;

        /// <summary>통로 중심선에서 이 거리(m) 안은 걷는 길. 좌석이 있어도 3D 관중을 세우지 않는다 (카메라 코앞을 막음).</summary>
        const float AisleClear = 2f;

        // 통로 중심선 (xz): 입장 게이트 → 링 중심. 씬에 WalkoutGate 가 있으면 그 위치를 쓴다.
        static readonly Vector3 DefaultGatePos = new Vector3(0f, 14.9f, -84f);
        // 게이트 정면 구조물 (ArenaShowBuilder.BuildGate: 반폭 4.4, 앞면 로컬 z +1.3) + 여유
        const float GateFacadeHalfWidth = 4.4f + 0.6f;
        const float GateFacadeFront = 1.3f + 0.6f;

        // 좌석(SeatAnchors) → 3D 관중 배치 (기존 RealSeats 308명 실측과 동일)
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

            // 기존 3D 관중 하나를 견본으로 (합쳐진 메시/머티리얼, 숨긴 파츠를 그대로 따라함)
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

                // 카드 하나 = 정점 4개. 카드마다 가장 가까운 좌석을 찾아 통로 범위인지 본다.
                Vector3[] verts = src.vertices;
                var removed = new HashSet<int>();
                int cards = src.vertexCount / 4;
                for (int c = 0; c < cards; c++)
                {
                    Vector4 p = pivots[c * 4];
                    // 게이트 구조물 자리(정면 벽 속·바로 앞, 통로 안/옆)의 카드는 3D 로 바꾸지 않고 지우기만 한다.
                    // 카드는 폭 3m 남짓 + 카메라 쪽으로 돌아가서(빌보드) 벽 근처 카드가 입구 안에 겹쳐 보인다.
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

            // 통로 관중도 다른 좌석처럼 랜덤 관중 변형으로 (같은 Seed 라 다른 좌석 배치는 그대로)
            var audienceSettings = PoseFight.Audience.EditorTools.AudienceOptimizerSettings.Load();
            if (audienceSettings.audienceModels.Exists(m => PoseFight.Audience.EditorTools.AudienceOptimizerSettings.LoadVariantPrefab(m) != null))
                PoseFight.Audience.EditorTools.AudienceSeatPopulator.Populate(audienceSettings);

            EditorSceneManager.MarkSceneDirty(group.scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = group;
            Debug.Log($"[WalkoutCrowdSwap] 입장 통로 {aisles.Count}곳 양옆 카드 {spawn.Count}장을 3D 관중으로 교체 (카드 메시 {cutMeshes}개 수정, 통로 좌우 {HalfWidth}m).");
        }

        // ---------- 입장 통로 (게이트 → 링 중심) ----------

        struct Aisle
        {
            public Vector2 from;
            public Matrix4x4 toGateLocal;
        }

        /// <summary>씬의 모든 WalkoutGate (선수 게이트 + 반대편 보스 게이트). 없으면 남쪽 기본 위치.</summary>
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

        // ArenaShowBuilder.BuildGate 구조물 (게이트 로컬): 정면 벽 반폭 4.4 · 높이 -1.5~6.6 · 앞면 z +1.3,
        // 통로 끝 z -1.2 - 6.4.
        const float TunnelBack = -1.2f - 6.4f;
        const float GateTop = 6.6f;
        const float GateBottom = -3f;

        /// <summary>
        /// 카드 피벗이 게이트 구조물 자리인지: 정면 벽 속이나 바로 앞(GateFacadeFront 까지), 통로 안/옆벽 뒤.
        /// 이 자리 카드는 벽에 묻히거나, 빌보드로 돌면서 입구 안쪽에 겹쳐 보인다 (지워도 밖에서는 티 안 남).
        /// </summary>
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

        /// <summary>게이트 정면 벽 안/뒤 (게이트 로컬 +z 가 링 쪽).</summary>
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

        // ---------- 카드 메시 ----------

        /// <summary>원본은 그대로 두고, 지정한 카드의 삼각형만 뺀 복사본을 에셋으로 저장.</summary>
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
                // CopySerialized 는 GPU 버퍼를 다시 올리지 않아, 에디터를 다시 켤 때까지 예전 카드 모양으로 그려진다.
                // 삼각형을 다시 넣어 갱신 표시를 하고 바로 업로드.
                for (int s = 0; s < existing.subMeshCount; s++) existing.SetTriangles(existing.GetTriangles(s), s, false);
                existing.UploadMeshData(false);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(cut, path);
            return cut;
        }

        // ---------- 3D 관중 ----------

        /// <summary>견본 관중과 같은 모습으로: 합쳐진 Human 메시/머티리얼/바운드, 숨긴 파츠.</summary>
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

        // ---------- 좌석 ----------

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
