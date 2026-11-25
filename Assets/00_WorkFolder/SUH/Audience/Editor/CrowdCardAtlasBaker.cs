using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PoseFight.Audience.EditorTools
{
    /// <summary>
    /// Bakes the crowd-card flipbook: each audience variant is rendered through a fixed orthographic
    /// "viewport frame" (settings.frameCenter / frameSide, character space) for every chosen sitting clip,
    /// into Audience/Cards/CrowdAtlas.png. Layout: variant-major, then clip, then frame.
    /// Every card in the Stand_N_Cards meshes gets a variant index (UV1.z) so the back rows show the same
    /// mix of characters as the 3D rows. The card quads are sized from the same frame, so a frame change
    /// must go through FitFrame (which also resizes the quads).
    /// </summary>
    public static class CrowdCardAtlasBaker
    {
        const string AtlasPath = AudienceOptimizerSettings.CardsDir + "CrowdAtlas.png";
        const string MaterialPath = AudienceOptimizerSettings.CardsDir + "CrowdCard.mat";
        const string CardsRoot = "AudiencePlacement/CrowdCards";
        const int BakeLayer = 31;
        static readonly Vector3 BakeOrigin = new Vector3(0f, -500f, 0f);

        // ------------------------------------------------------------------ bake

        public static bool Bake(AudienceOptimizerSettings s)
        {
            var variants = LoadVariants(s);
            var clips = s.BakeClips();
            if (variants.Count == 0) { Debug.LogError("[CrowdCardAtlasBaker] No audience variant prefabs. Run 'Build Variant Prefabs' first."); return false; }
            if (clips.Count == 0) { Debug.LogError("[CrowdCardAtlasBaker] Pick at least one clip to bake."); return false; }

            int fpc = s.framesPerClip, cell = s.cellSize;
            int total = variants.Count * clips.Count * fpc;
            int cols = Mathf.Max(1, Mathf.Min(total, s.maxAtlasWidth / cell));
            int rows = Mathf.CeilToInt(total / (float)cols);
            int W = cols * cell, H = rows * cell;
            var px = new Color32[W * H];
            var lengths = new float[clips.Count];

            using (var rig = new BakeRig(s))
            {
                rig.SetFrame(s.frameCenter, s.frameSide, cell * 2);
                for (int v = 0; v < variants.Count; v++)
                {
                    var actor = rig.Spawn(variants[v]);
                    try
                    {
                        for (int c = 0; c < clips.Count; c++)
                        {
                            AnimationClip clip = actor.Clip(clips[c].ToString());
                            if (clip == null) { Debug.LogWarning("[CrowdCardAtlasBaker] " + variants[v].name + " has no " + clips[c]); continue; }
                            if (v == 0) lengths[c] = clip.length;
                            actor.Pose(clip, 0f); // warm-up: the first sample after de-optimizing can come out unskinned
                            for (int f = 0; f < fpc; f++)
                            {
                                if (EditorUtility.DisplayCancelableProgressBar("Crowd Card Atlas", variants[v].name + " " + clips[c] + " " + f,
                                        (float)((v * clips.Count + c) * fpc + f) / total))
                                    return false;
                                actor.Pose(clip, clip.length * f / fpc);
                                int idx = (v * clips.Count + c) * fpc + f;
                                rig.RenderInto(px, W, (idx % cols) * cell, (rows - 1 - idx / cols) * cell, cell);
                            }
                        }
                    }
                    finally { actor.Dispose(); }
                }
            }
            EditorUtility.ClearProgressBar();

            Dilate(px, W, H, 4);
            var atlas = new Texture2D(W, H, TextureFormat.RGBA32, false);
            atlas.SetPixels32(px); atlas.Apply();
            File.WriteAllBytes(AtlasPath, atlas.EncodeToPNG());
            Object.DestroyImmediate(atlas);
            AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(AtlasPath);
            ti.textureType = TextureImporterType.Default; ti.alphaIsTransparency = true; ti.mipmapEnabled = true;
            ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.5f; ti.anisoLevel = 4;
            ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = Mathf.NextPowerOfTwo(Mathf.Max(W, H)); ti.sRGBTexture = true;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();

            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat != null)
            {
                mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath));
                mat.SetFloat("_Cols", cols); mat.SetFloat("_Rows", rows);
                mat.SetFloat("_FramesPerClip", fpc); mat.SetFloat("_ClipCount", clips.Count);
                mat.SetFloat("_Variants", variants.Count); mat.SetFloat("_Clip", 0);
                if (lengths.Length > 0) mat.SetFloat("_ClipLength", lengths[0]);
                EditorUtility.SetDirty(mat);
            }
            var cards = GameObject.Find(CardsRoot);
            var cc = cards != null ? cards.GetComponent<CrowdCards>() : null;
            if (cc != null)
            {
                Undo.RecordObject(cc, "Bake crowd atlas");
                cc.SetBakedClips(clips.ToArray(), lengths);
                EditorSceneManager.MarkSceneDirty(cc.gameObject.scene);
            }

            int cardCount = AssignVariants(variants.Count, s.seed);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CrowdCardAtlasBaker] Atlas {W}x{H} ({variants.Count} variants x {clips.Count} clips x {fpc} frames, {cell}px). " +
                      $"{cardCount} cards got a random variant.");
            return true;
        }

        static List<GameObject> LoadVariants(AudienceOptimizerSettings s)
        {
            var list = new List<GameObject>();
            foreach (var m in s.audienceModels) { var p = AudienceOptimizerSettings.LoadVariantPrefab(m); if (p != null) list.Add(p); }
            return list;
        }

        /// <summary>UV1.z = variant per card, from a hash of (stand, card index, seed) so the walkout-cut copies match.</summary>
        static int AssignVariants(int variantCount, int seed)
        {
            int cards = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { AudienceOptimizerSettings.CardsDir.TrimEnd('/') }))
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid));
                if (mesh == null || mesh.vertexCount % 4 != 0) continue;
                string stand = mesh.name.Replace("_WalkoutCut", "");
                var uv1 = new List<Vector3>();
                mesh.GetUVs(1, uv1);
                if (uv1.Count != mesh.vertexCount) continue;
                for (int c = 0; c < uv1.Count / 4; c++)
                {
                    uint h = Hash(Fnv(stand) ^ (uint)(c * 7919) ^ (uint)seed);
                    float variant = h % (uint)variantCount;
                    for (int k = 0; k < 4; k++) { var u = uv1[c * 4 + k]; u.z = variant; uv1[c * 4 + k] = u; }
                    cards++;
                }
                mesh.SetUVs(1, uv1);
                EditorUtility.SetDirty(mesh);
            }
            return cards;
        }

        static uint Fnv(string s)
        {
            uint h = 2166136261;
            foreach (char ch in s) { h ^= ch; h *= 16777619; }
            return h;
        }

        static uint Hash(uint x)
        {
            x ^= x >> 16; x *= 0x7feb352d; x ^= x >> 15; x *= 0x846ca68b; x ^= x >> 16;
            return x;
        }

        // ------------------------------------------------------------------ frame fit

        /// <summary>
        /// Recomputes the viewport frame from every variant x clip, resizes all card quads to it
        /// (Stand_N_Cards and walkout-cut copies), re-bakes card pivots and writes CrowdAtlasFrame.txt.
        /// Bake the atlas afterwards.
        /// </summary>
        public static bool FitFrame(AudienceOptimizerSettings s, float padding = 1.08f)
        {
            var variants = LoadVariants(s);
            var clips = s.BakeClips();
            if (variants.Count == 0 || clips.Count == 0) return false;

            Bounds b = default; bool init = false;
            using (var rig = new BakeRig(s, lights: false))
            {
                foreach (var pf in variants)
                {
                    var actor = rig.Spawn(pf);
                    try
                    {
                        foreach (var cl in clips)
                        {
                            var clip = actor.Clip(cl.ToString());
                            if (clip == null) continue;
                            for (int f = 0; f < s.framesPerClip; f++)
                            {
                                actor.Pose(clip, clip.length * f / s.framesPerClip);
                                foreach (var p in actor.WorldVertices())
                                {
                                    var q = p - BakeOrigin;
                                    if (!init) { b = new Bounds(q, Vector3.zero); init = true; } else b.Encapsulate(q);
                                }
                            }
                        }
                    }
                    finally { actor.Dispose(); }
                }
            }
            if (!init) return false;

            Vector3 oldC = s.frameCenter; float oldSide = s.frameSide;
            Vector3 newC = b.center; float newSide = Mathf.Max(b.size.x, b.size.y) * padding;
            int quads = RefitCards(oldC, oldSide, newC, newSide, s.seatScale);

            Undo.RecordObject(s, "Fit crowd frame");
            s.frameCenter = newC; s.frameSide = newSide;
            EditorUtility.SetDirty(s);
            s.WriteFrameFile();
            CrowdCardPivotBaker.Bake();
            Debug.Log($"[CrowdCardAtlasBaker] Frame center {newC:F3} side {newSide:F3} (was {oldC:F3} / {oldSide:F3}); {quads} card quads resized. Bake the atlas next.");
            return true;
        }

        // Card corner c (0,0),(1,0),(1,1),(0,1): vertex = pos + rot * (cX - (c.x-.5)side, cY + (c.y-.5)side, cZ) * S
        static readonly Vector2[] Corner = { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };

        static Vector3 Local(Vector3 c, float side, Vector2 k, float S) =>
            new Vector3(c.x - (k.x - 0.5f) * side, c.y + (k.y - 0.5f) * side, c.z) * S;

        static int RefitCards(Vector3 oldC, float oldSide, Vector3 newC, float newSide, float S)
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { AudienceOptimizerSettings.CardsDir.TrimEnd('/') }))
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid));
                if (mesh == null || mesh.vertexCount % 4 != 0) continue;
                var v = mesh.vertices;
                for (int i = 0; i < v.Length; i += 4)
                {
                    Vector3 rx = -(v[i + 1] - v[i]) / (oldSide * S);
                    Vector3 ry = (v[i + 3] - v[i]) / (oldSide * S);
                    Vector3 rz = Vector3.Cross(rx, ry).normalized * rx.magnitude;
                    Vector3 l0 = Local(oldC, oldSide, Corner[0], S);
                    Vector3 pos = v[i] - (rx * l0.x + ry * l0.y + rz * l0.z);
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 l = Local(newC, newSide, Corner[k], S);
                        v[i + k] = pos + rx * l.x + ry * l.y + rz * l.z;
                    }
                    n++;
                }
                mesh.vertices = v;
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
            }
            return n;
        }

        // ------------------------------------------------------------------ helpers

        static void Dilate(Color32[] px, int W, int H, int passes)
        {
            // Spread colour into transparent pixels so mips don't get dark halos (alpha stays 0).
            var filled = new bool[px.Length];
            for (int i = 0; i < px.Length; i++) filled[i] = px[i].a > 0;
            var next = new List<int>();
            for (int pass = 0; pass < passes; pass++)
            {
                next.Clear();
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (filled[i]) continue;
                    int r = 0, g = 0, b = 0, n = 0;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int yy = y + dy; if (yy < 0 || yy >= H) continue;
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int xx = x + dx; if (xx < 0 || xx >= W) continue;
                            int j = yy * W + xx;
                            if (!filled[j]) continue;
                            r += px[j].r; g += px[j].g; b += px[j].b; n++;
                        }
                    }
                    if (n == 0) continue;
                    px[i] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 0);
                    next.Add(i);
                }
                foreach (int i in next) filled[i] = true;
            }
        }

        /// <summary>Temporary bake camera + light, restoring scene lighting when disposed.</summary>
        class BakeRig : System.IDisposable
        {
            readonly GameObject camGo, lightGo;
            readonly Camera cam;
            readonly Light sceneKey;
            readonly bool keyWasOn;
            readonly Light oldSun;
            readonly Color oldAmb;
            readonly AmbientMode oldMode;
            readonly bool lights;
            RenderTexture rt;
            Texture2D read;
            int renderSize;

            public BakeRig(AudienceOptimizerSettings s, bool lights = true)
            {
                this.lights = lights;
                oldSun = RenderSettings.sun; oldAmb = RenderSettings.ambientLight; oldMode = RenderSettings.ambientMode;
                if (lights)
                {
                    var key = GameObject.Find("Toon Key Light");
                    sceneKey = key != null ? key.GetComponent<Light>() : null;
                    if (sceneKey != null) { keyWasOn = sceneKey.enabled; sceneKey.enabled = false; }
                    lightGo = new GameObject("__BakeLight") { hideFlags = HideFlags.HideAndDontSave };
                    var L = lightGo.AddComponent<Light>();
                    L.type = LightType.Directional; L.intensity = s.bakeLightIntensity; L.color = s.bakeLightColor; L.shadows = LightShadows.None;
                    lightGo.transform.rotation = Quaternion.Euler(s.bakeLightEuler);
                    RenderSettings.sun = L; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = s.bakeAmbient;
                }
                camGo = new GameObject("__BakeCam") { hideFlags = HideFlags.HideAndDontSave };
                cam = camGo.AddComponent<Camera>();
                cam.enabled = false;
                cam.orthographic = true; cam.aspect = 1f;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
                cam.cullingMask = 1 << BakeLayer; cam.allowHDR = false; cam.allowMSAA = false;
                cam.nearClipPlane = 0.1f; cam.farClipPlane = 20f;
            }

            public void SetFrame(Vector3 center, float side, int size)
            {
                cam.orthographicSize = side * 0.5f;
                cam.transform.position = BakeOrigin + new Vector3(center.x, center.y, 6f);
                cam.transform.rotation = Quaternion.LookRotation(Vector3.back);
                renderSize = size;
                rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                cam.targetTexture = rt;
                read = new Texture2D(size, size, TextureFormat.RGBA32, false);
            }

            public Actor Spawn(GameObject prefab) => new Actor(prefab);

            /// <summary>Renders, then 2x2 box-downsamples into the atlas cell (colour averaged over covered pixels only).</summary>
            public void RenderInto(Color32[] atlas, int W, int ox, int oy, int cell)
            {
                cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt; read.ReadPixels(new Rect(0, 0, renderSize, renderSize), 0, 0); read.Apply(); RenderTexture.active = prev;
                var src = read.GetPixels32();
                int f = renderSize / cell;
                for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                {
                    int r = 0, g = 0, b = 0, a = 0, w = 0;
                    for (int dy = 0; dy < f; dy++)
                    for (int dx = 0; dx < f; dx++)
                    {
                        var q = src[(y * f + dy) * renderSize + x * f + dx];
                        a += q.a;
                        if (q.a > 0) { r += q.r; g += q.g; b += q.b; w++; }
                    }
                    var o = new Color32(0, 0, 0, (byte)(a / (f * f)));
                    if (w > 0) { o.r = (byte)(r / w); o.g = (byte)(g / w); o.b = (byte)(b / w); }
                    atlas[(oy + y) * W + ox + x] = o;
                }
            }

            public void Dispose()
            {
                if (cam != null) cam.targetTexture = null;
                if (camGo != null) Object.DestroyImmediate(camGo);
                if (lightGo != null) Object.DestroyImmediate(lightGo);
                if (rt != null) Object.DestroyImmediate(rt);
                if (read != null) Object.DestroyImmediate(read);
                if (sceneKey != null) sceneKey.enabled = keyWasOn;
                if (lights) { RenderSettings.sun = oldSun; RenderSettings.ambientMode = oldMode; RenderSettings.ambientLight = oldAmb; }
                EditorUtility.ClearProgressBar();
            }
        }

        /// <summary>A variant posed off-screen. Skinned parts are drawn through baked proxy meshes (cam.Render doesn't skin in edit mode).</summary>
        class Actor : System.IDisposable
        {
            readonly GameObject go;
            readonly List<SkinnedMeshRenderer> smrs = new List<SkinnedMeshRenderer>();
            readonly List<GameObject> proxies = new List<GameObject>();
            readonly List<Mesh> meshes = new List<Mesh>();
            readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();

            public Actor(GameObject prefab)
            {
                go = (GameObject)Object.Instantiate(prefab);
                go.hideFlags = HideFlags.HideAndDontSave;
                go.SetActive(true);
                go.transform.SetPositionAndRotation(BakeOrigin, Quaternion.identity);
                go.transform.localScale = Vector3.one;
                var animator = go.GetComponent<Animator>();
                if (animator != null)
                {
                    if (!animator.hasTransformHierarchy) AnimatorUtility.DeoptimizeTransformHierarchy(go);
                    var ctrl = animator.runtimeAnimatorController;
                    if (ctrl != null)
                    {
                        var ov = ctrl as AnimatorOverrideController;
                        var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                        if (ov != null) ov.GetOverrides(pairs);
                        foreach (var c in ctrl.animationClips) clips[AudienceOptimizerSettings.NormalizeClipName(c.name)] = c;
                        foreach (var kv in pairs)
                            if (kv.Value != null) clips[AudienceOptimizerSettings.NormalizeClipName(kv.Key.name)] = kv.Value;
                    }
                    animator.enabled = false;
                }
                foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(false))
                {
                    if (!smr.enabled || smr.sharedMesh == null) continue;
                    smr.enabled = false;
                    var p = new GameObject("__BakeProxy") { hideFlags = HideFlags.HideAndDontSave, layer = BakeLayer };
                    var m = new Mesh();
                    p.AddComponent<MeshFilter>().sharedMesh = m;
                    var mr = p.AddComponent<MeshRenderer>();
                    mr.sharedMaterials = smr.sharedMaterials; mr.shadowCastingMode = ShadowCastingMode.Off;
                    smrs.Add(smr); proxies.Add(p); meshes.Add(m);
                }
            }

            public AnimationClip Clip(string name) => clips.TryGetValue(name, out var c) ? c : null;

            public void Pose(AnimationClip clip, float time)
            {
                clip.SampleAnimation(go, time);
                for (int i = 0; i < smrs.Count; i++)
                {
                    // useScale false = baked in world units without the renderer's own scale (Blender exports put it at 100),
                    // so the proxy only takes position + rotation.
                    smrs[i].BakeMesh(meshes[i], false);
                    var t = smrs[i].transform;
                    proxies[i].transform.SetPositionAndRotation(t.position, t.rotation);
                    proxies[i].transform.localScale = Vector3.one;
                }
            }

            public IEnumerable<Vector3> WorldVertices()
            {
                for (int i = 0; i < meshes.Count; i++)
                {
                    var M = proxies[i].transform.localToWorldMatrix;
                    foreach (var v in meshes[i].vertices) yield return M.MultiplyPoint3x4(v);
                }
            }

            public void Dispose()
            {
                foreach (var p in proxies) if (p != null) Object.DestroyImmediate(p);
                foreach (var m in meshes) if (m != null) Object.DestroyImmediate(m);
                if (go != null) Object.DestroyImmediate(go);
            }
        }
    }
}
