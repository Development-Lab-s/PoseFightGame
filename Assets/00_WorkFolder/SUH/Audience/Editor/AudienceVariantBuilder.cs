using System.Collections.Generic;
using System.IO;
using _00_WorkFolder.SUH.Audience.Scripts;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace PoseFight.Audience.EditorTools
{
    /// <summary>
    /// Builds one ready-to-place prefab per character model (Audience_N / Juror):
    /// every visible skinned part (body, suit, hair, shoes, eyes) is merged into one skinned mesh with one
    /// atlased material (1 draw call instead of 5-6), teeth and the Blender seat preview are hidden,
    /// and the Animator gets an override of AudienceSeated.controller pointing at this model's own clips.
    /// Output: Audience/Variants/&lt;Model&gt;/&lt;Model&gt;.prefab (+ mesh, atlas, material, override controller).
    /// </summary>
    public static class AudienceVariantBuilder
    {
        const string MainPart = "Human";
        static readonly string[] SkippedParts = { "teeth" };
        static readonly string[] HiddenObjects = { "Area", "Audience_SeatPreview" };

        class Part
        {
            public SkinnedMeshRenderer smr;
            public Material mat;
            public Texture baseTex, normalTex;
            public Color tint = Color.white;
            public int size;
            public RectInt rect;
        }

        /// <summary>
        /// Blender FBX clips import with Loop Time OFF (Unity default), so the crowd freezes after one cycle.
        /// Turns Loop Time on for every clip of the model, like the original Audience.fbx. Returns true if reimported.
        /// </summary>
        public static bool EnsureLoopingClips(GameObject model)
        {
            var imp = model != null ? AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(model)) as ModelImporter : null;
            if (imp == null) return false;
            var clips = imp.clipAnimations.Length > 0 ? imp.clipAnimations : imp.defaultClipAnimations;
            bool changed = imp.clipAnimations.Length == 0 && clips.Length > 0;
            foreach (var c in clips)
                if (!c.loopTime) { c.loopTime = true; changed = true; }
            if (!changed) return false;
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
            Debug.Log("[AudienceVariantBuilder] Loop Time ON: " + model.name);
            return true;
        }

        public static int BuildAll(AudienceOptimizerSettings s)
        {
            int n = 0;
            try
            {
                if (s.optimizeAudienceRig)
                    foreach (var m in s.audienceModels)
                    {
                        var imp = m != null ? AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(m)) as ModelImporter : null;
                        // Optimize needs an avatar; the Blender exports come in as "No Avatar".
                        if (imp == null || (imp.optimizeGameObjects && imp.avatarSetup != ModelImporterAvatarSetup.NoAvatar)) continue;
                        if (imp.avatarSetup == ModelImporterAvatarSetup.NoAvatar) imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                        imp.optimizeGameObjects = true;
                        imp.SaveAndReimport();
                        Debug.Log("[AudienceVariantBuilder] Optimize Game Objects ON: " + m.name);
                    }

                foreach (var m in s.audienceModels) EnsureLoopingClips(m);
                foreach (var m in s.jurorModels) EnsureLoopingClips(m);

                var all = new List<(GameObject, bool)>();
                foreach (var m in s.audienceModels) if (m != null) all.Add((m, false));
                foreach (var m in s.jurorModels) if (m != null) all.Add((m, true));
                for (int i = 0; i < all.Count; i++)
                {
                    EditorUtility.DisplayProgressBar("Audience Optimizer", "Combining " + all[i].Item1.name, (float)i / all.Count);
                    if (Build(all[i].Item1, all[i].Item2, s) != null) n++;
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            AssetDatabase.SaveAssets();
            return n;
        }

        public static GameObject Build(GameObject model, bool juror, AudienceOptimizerSettings s)
        {
            string name = model.name;
            string dir = AudienceOptimizerSettings.VariantsDir + name + "/";
            Directory.CreateDirectory(dir);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                SkinnedMeshRenderer main = System.Array.Find(smrs, r => r.name == MainPart);
                if (main == null)
                {
                    foreach (var r in smrs)
                    {
                        if (r.sharedMesh == null) continue;
                        if (main == null || r.sharedMesh.vertexCount > main.sharedMesh.vertexCount) main = r;
                    }
                }
                if (main == null) { Debug.LogError("[AudienceVariantBuilder] " + name + " has no skinned mesh."); return null; }

                var parts = new List<Part>();
                foreach (var r in smrs)
                {
                    if (r.sharedMesh == null || IsSkipped(r.name)) continue;
                    var p = new Part { smr = r, mat = r.sharedMaterial };
                    if (p.mat != null)
                    {
                        p.baseTex = GetTex(p.mat, "_BaseMap", "_MainTex");
                        p.normalTex = GetTex(p.mat, "_BumpMap");
                        if (p.mat.HasProperty("_BaseColor")) p.tint = p.mat.GetColor("_BaseColor");
                        else if (p.mat.HasProperty("_Color")) p.tint = p.mat.GetColor("_Color");
                    }
                    int maxTex = juror ? s.jurorPartTexture : s.audiencePartTexture;
                    p.size = p.baseTex != null ? Mathf.Min(Mathf.NextPowerOfTwo(Mathf.Max(p.baseTex.width, p.baseTex.height)), maxTex) : 64;
                    parts.Add(p);
                }
                if (parts.Count == 0) { Debug.LogError("[AudienceVariantBuilder] " + name + " has no parts to merge."); return null; }
                // Main part first so its bones/bindposes are the base of the merged mesh.
                parts.Sort((a, b) => a == b ? 0 : a.smr == main ? -1 : b.smr == main ? 1 : b.size.CompareTo(a.size));

                Vector2Int atlasSize = Pack(parts);
                string basePath = dir + name + "_Atlas_Base.png";
                string normalPath = dir + name + "_Atlas_Normal.png";
                BuildAtlas(parts, atlasSize, basePath, false);
                bool hasNormal = parts.Exists(p => p.normalTex != null);
                if (hasNormal) BuildAtlas(parts, atlasSize, normalPath, true);

                var mesh = BuildMesh(parts, main, atlasSize, dir + name + "_Combined.asset", s.meshLods, out Transform[] bones);
                var mat = BuildMaterial(parts[0].mat, dir + name + "_Combined.mat", basePath, hasNormal ? normalPath : null);
                var ctrl = BuildOverride(model, dir + name + "_Animator.overrideController");

                // ---- Apply to the instance ----
                Bounds union = default; bool hasB = false;
                foreach (var p in parts) { if (!hasB) { union = p.smr.localBounds; hasB = true; } else union.Encapsulate(p.smr.localBounds); }

                main.sharedMesh = mesh;
                main.sharedMaterials = new[] { mat };
                if (bones != null) main.bones = bones;
                if (hasB) main.localBounds = union;
                main.shadowCastingMode = ShadowCastingMode.Off;
                main.receiveShadows = false;
                main.skinnedMotionVectors = false;
                main.updateWhenOffscreen = false;
                main.lightProbeUsage = LightProbeUsage.BlendProbes;
                main.reflectionProbeUsage = ReflectionProbeUsage.Off;
                main.quality = juror ? SkinQuality.Auto : s.audienceSkinQuality;
                main.gameObject.SetActive(true);
                foreach (var r in smrs) if (r != main) r.gameObject.SetActive(false);
                foreach (Transform t in go.transform)
                    if (System.Array.IndexOf(HiddenObjects, t.name) >= 0 || (t.GetComponent<MeshRenderer>() != null && t.GetComponent<SkinnedMeshRenderer>() == null))
                        t.gameObject.SetActive(false);

                var animator = go.GetComponent<Animator>();
                if (animator == null) animator = go.AddComponent<Animator>();
                animator.runtimeAnimatorController = ctrl;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullCompletely;
                if (go.GetComponent<AudienceMember>() == null) go.AddComponent<AudienceMember>();

                string prefabPath = AudienceOptimizerSettings.VariantPrefabPath(model);
                var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
                Debug.Log("[AudienceVariantBuilder] " + name + ": " + parts.Count + " parts -> 1 mesh (" + mesh.vertexCount + " verts, " +
                          mesh.lodCount + " LODs), atlas " + atlasSize.x + "x" + atlasSize.y + " -> " + prefabPath);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        static bool IsSkipped(string n)
        {
            n = n.ToLowerInvariant();
            foreach (var k in SkippedParts) if (n.Contains(k)) return true;
            return false;
        }

        static Texture GetTex(Material m, params string[] props)
        {
            foreach (var p in props) if (m.HasProperty(p) && m.GetTexture(p) != null) return m.GetTexture(p);
            return null;
        }

        // ---------- Atlas ----------

        /// <summary>Shelf packing of power-of-two squares (biggest first) into the narrowest width that fits.</summary>
        static Vector2Int Pack(List<Part> parts)
        {
            var order = new List<Part>(parts);
            order.Sort((a, b) => b.size.CompareTo(a.size));
            int largest = order[0].size;
            int bestW = largest; long bestArea = long.MaxValue; int bestH = 0;
            for (int w = largest; w <= 8192; w *= 2)
            {
                int h = Layout(order, w, false);
                long area = (long)w * h;
                if (h > 8192 || (h > 2 * w && w < 8192) || area >= bestArea) continue; // ties keep the narrower (squarer) layout
                bestArea = area; bestW = w; bestH = h;
            }
            Layout(order, bestW, true);
            return new Vector2Int(bestW, bestH);
        }

        static int Layout(List<Part> order, int w, bool write)
        {
            int x = 0, y = 0, shelf = 0;
            foreach (var p in order)
            {
                if (x + p.size > w) { y += shelf; x = 0; shelf = 0; }
                if (write) p.rect = new RectInt(x, y, p.size, p.size);
                x += p.size; shelf = Mathf.Max(shelf, p.size);
            }
            return y + shelf;
        }

        static void BuildAtlas(List<Part> parts, Vector2Int size, string path, bool normal)
        {
            var atlas = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false, normal);
            var fill = normal ? new Color32(128, 128, 255, 255) : new Color32(128, 128, 128, 255);
            var px = new Color32[size.x * size.y];
            for (int i = 0; i < px.Length; i++) px[i] = fill;
            atlas.SetPixels32(px);

            var prev = RenderTexture.active;
            foreach (var p in parts)
            {
                var r = p.rect;
                Texture src = normal ? LoadRaw(p.normalTex, true) : p.baseTex;
                if (src == null)
                {
                    if (normal) continue;
                    var c = p.tint; // untextured part: flat colour
                    var block = new Color[r.width * r.height];
                    for (int i = 0; i < block.Length; i++) block[i] = c;
                    atlas.SetPixels(r.x, r.y, r.width, r.height, block);
                    continue;
                }
                var rt = RenderTexture.GetTemporary(r.width, r.height, 0, RenderTextureFormat.ARGB32,
                    normal ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                atlas.ReadPixels(new Rect(0, 0, r.width, r.height), r.x, r.y, false);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                if (normal) Object.DestroyImmediate(src);
                else if (p.tint != Color.white)
                {
                    var block = atlas.GetPixels(r.x, r.y, r.width, r.height);
                    for (int i = 0; i < block.Length; i++) block[i] *= p.tint;
                    atlas.SetPixels(r.x, r.y, r.width, r.height, block);
                }
            }
            atlas.Apply(false);
            File.WriteAllBytes(path, atlas.EncodeToPNG());
            Object.DestroyImmediate(atlas);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = !normal;
            imp.maxTextureSize = Mathf.NextPowerOfTwo(Mathf.Max(size.x, size.y));
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }

        /// <summary>Normal maps are read from the source file so the importer's normal packing doesn't matter.</summary>
        static Texture2D LoadRaw(Texture tex, bool linear)
        {
            if (tex == null) return null;
            string path = AssetDatabase.GetAssetPath(tex);
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext != ".png" && ext != ".jpg" && ext != ".jpeg") return null;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, linear);
            if (!t.LoadImage(File.ReadAllBytes(path))) { Object.DestroyImmediate(t); return null; }
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        // ---------- Mesh ----------

        static Mesh BuildMesh(List<Part> parts, SkinnedMeshRenderer main, Vector2Int atlas, string path, int lods, out Transform[] outBones)
        {
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var tans = new List<Vector4>(); var uvs = new List<Vector2>();
            var bonesPerVertex = new List<byte>(); var weights = new List<BoneWeight1>(); var tris = new List<int>();

            Mesh mainMesh = main.sharedMesh;
            var bindposes = new List<Matrix4x4>(mainMesh.bindposes);
            var bones = new List<Transform>(main.bones);
            bool haveTransforms = bones.Count == bindposes.Count && bones.Count > 0;
            bool appended = false;

            foreach (var p in parts)
            {
                Mesh m = p.smr.sharedMesh;
                int baseIndex = verts.Count;
                Matrix4x4[] pb = m.bindposes;
                Transform[] partBones = p.smr.bones;

                // Bone index remap (part -> merged). Identical skeletons map 1:1.
                var map = new int[pb.Length];
                Matrix4x4 toMain = Matrix4x4.identity; bool needXform = false, gotXform = false;
                for (int j = 0; j < pb.Length; j++)
                {
                    int k;
                    if (haveTransforms && partBones.Length == pb.Length)
                    {
                        k = bones.IndexOf(partBones[j]);
                        if (k < 0) { bones.Add(partBones[j]); bindposes.Add(pb[j]); k = bones.Count - 1; appended = true; }
                    }
                    else
                    {
                        if (pb.Length != bindposes.Count) { Debug.LogError("[AudienceVariantBuilder] " + p.smr.name + " uses a different skeleton and the rig is optimized; skipped."); map = null; break; }
                        k = j;
                    }
                    map[j] = k;
                    if (!gotXform && k < bindposes.Count)
                    {
                        // Same bone, different bindpose = the part's vertices live in another space: move them into main's.
                        toMain = bindposes[k].inverse * pb[j];
                        needXform = !Approximately(toMain, Matrix4x4.identity);
                        gotXform = true;
                    }
                }
                if (map == null) continue;

                var v = m.vertices; var n = m.normals; var t = m.tangents;
                for (int i = 0; i < v.Length; i++)
                {
                    verts.Add(needXform ? toMain.MultiplyPoint3x4(v[i]) : v[i]);
                    norms.Add(i < n.Length ? (needXform ? toMain.MultiplyVector(n[i]).normalized : n[i]) : Vector3.up);
                    if (i < t.Length)
                    {
                        Vector3 tv = needXform ? toMain.MultiplyVector(t[i]).normalized : (Vector3)t[i];
                        tans.Add(new Vector4(tv.x, tv.y, tv.z, t[i].w));
                    }
                    else tans.Add(new Vector4(1, 0, 0, 1));
                }
                var off = new Vector2((float)p.rect.x / atlas.x, (float)p.rect.y / atlas.y);
                var scale = new Vector2((float)p.rect.width / atlas.x, (float)p.rect.height / atlas.y);
                var uv = m.uv;
                bool tiled = false;
                for (int i = 0; i < v.Length; i++)
                {
                    Vector2 u = i < uv.Length ? uv[i] : Vector2.zero;
                    tiled |= u.x < -0.001f || u.x > 1.001f || u.y < -0.001f || u.y > 1.001f;
                    uvs.Add(new Vector2(Mathf.Clamp01(u.x) * scale.x + off.x, Mathf.Clamp01(u.y) * scale.y + off.y));
                }
                if (tiled) Debug.LogWarning($"[AudienceVariantBuilder] {p.smr.name}: UV가 0~1 밖이라 아틀라스에서 잘려 보일 수 있습니다 (타일링 텍스처).");
                bonesPerVertex.AddRange(m.GetBonesPerVertex());
                foreach (var w in m.GetAllBoneWeights())
                    weights.Add(new BoneWeight1 { boneIndex = w.boneIndex < map.Length ? map[w.boneIndex] : 0, weight = w.weight });
                for (int sub = 0; sub < m.subMeshCount; sub++)
                    foreach (var i in ReadLod0(m, sub)) tris.Add(i + baseIndex);
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh(); else mesh.Clear();
            mesh.name = Path.GetFileNameWithoutExtension(path);
            mesh.indexFormat = verts.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetTangents(tans); mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            var bpv = new Unity.Collections.NativeArray<byte>(bonesPerVertex.ToArray(), Unity.Collections.Allocator.Temp);
            var bw = new Unity.Collections.NativeArray<BoneWeight1>(weights.ToArray(), Unity.Collections.Allocator.Temp);
            mesh.SetBoneWeights(bpv, bw);
            bpv.Dispose(); bw.Dispose();
            mesh.bindposes = bindposes.ToArray();
            mesh.RecalculateBounds();
            if (lods > 0) MeshLodUtility.GenerateMeshLods(mesh, lods);

            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            if (!appended) CopyBoneNameHashes(mainMesh, mesh);
            EditorUtility.SetDirty(mesh);
            outBones = appended ? bones.ToArray() : null;
            return mesh;
        }

        static bool Approximately(Matrix4x4 a, Matrix4x4 b)
        {
            for (int i = 0; i < 16; i++) if (Mathf.Abs(a[i] - b[i]) > 1e-4f) return false;
            return true;
        }

        // Source meshes may carry generated Mesh LODs; only take the full-detail triangles.
        static int[] ReadLod0(Mesh m, int submesh)
        {
            var all = m.GetIndices(submesh, true);
            if (m.lodCount <= 1) return all;
            var lod0 = m.GetLod(submesh, 0);
            if (all.Length == lod0.indexCount) return all;
            var sub = m.GetSubMesh(submesh);
            int start = (int)lod0.indexStart - sub.indexStart;
            if (start < 0 || start + (int)lod0.indexCount > all.Length) start = 0;
            var r = new int[lod0.indexCount];
            System.Array.Copy(all, start, r, 0, r.Length);
            return r;
        }

        // An optimized (bone-less) hierarchy binds bones through these hashes, so the merged mesh needs them too.
        static void CopyBoneNameHashes(Mesh from, Mesh to)
        {
            var a = new SerializedObject(from); var b = new SerializedObject(to);
            var ha = a.FindProperty("m_BoneNameHashes"); var hb = b.FindProperty("m_BoneNameHashes");
            if (ha == null || hb == null) return;
            hb.arraySize = ha.arraySize;
            for (int i = 0; i < ha.arraySize; i++) hb.GetArrayElementAtIndex(i).longValue = ha.GetArrayElementAtIndex(i).longValue;
            b.FindProperty("m_RootBoneNameHash").longValue = a.FindProperty("m_RootBoneNameHash").longValue;
            b.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- Material / animator ----------

        static Material BuildMaterial(Material template, string path, string basePath, string normalPath)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (template != null) mat.CopyPropertiesFromMaterial(template);
            mat.name = Path.GetFileNameWithoutExtension(path);
            var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseTex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", baseTex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (normalPath != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
                mat.SetFloat("_BumpScale", 1f);
                mat.EnableKeyword("_NORMALMAP");
            }
            else
            {
                if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
            }
            mat.enableInstancing = false;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static RuntimeAnimatorController BuildOverride(GameObject model, string path)
        {
            var baseCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(AudienceOptimizerSettings.BaseController);
            if (baseCtrl == null) { Debug.LogError("[AudienceVariantBuilder] Missing " + AudienceOptimizerSettings.BaseController); return null; }
            var clips = AudienceOptimizerSettings.ModelClips(model);

            var ov = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            if (ov == null) { ov = new AnimatorOverrideController(baseCtrl); AssetDatabase.CreateAsset(ov, path); }
            ov.runtimeAnimatorController = baseCtrl;
            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            ov.GetOverrides(pairs);
            var missing = new List<string>();
            for (int i = 0; i < pairs.Count; i++)
            {
                string key = AudienceOptimizerSettings.NormalizeClipName(pairs[i].Key.name);
                clips.TryGetValue(key, out AnimationClip c);
                if (c == null) missing.Add(key);
                pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(pairs[i].Key, c);
            }
            ov.ApplyOverrides(pairs);
            if (missing.Count > 0) Debug.LogWarning("[AudienceVariantBuilder] " + model.name + " has no clip for: " + string.Join(", ", missing) + " (uses the base clip).");
            EditorUtility.SetDirty(ov);
            return ov;
        }
    }
}
