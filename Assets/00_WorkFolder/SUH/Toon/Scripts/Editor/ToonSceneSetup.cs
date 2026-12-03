using System.Collections.Generic;
using System.IO;
using PoseFight.Toon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace PoseFight.Toon.Editor
{
    /// <summary>
    /// One-click toon conversion for the currently open scene.
    /// Tools > PoseFight > Toon > Apply Toon Look To Open Scene
    /// </summary>
    public static class ToonSceneSetup
    {
        const string Root = "Assets/00_WorkFolder/SUH/Toon";
        const string MaterialFolder = Root + "/Materials";
        const string SettingsFolder = Root + "/Settings";
        const string ProfilePath = SettingsFolder + "/ToonVolumeProfile.asset";
        const string ToonShaderName = "PoseFight/Toon Lit";
        const string PostShaderName = "Hidden/PoseFight/ToonPostProcess";

        static readonly string[] BaseTexProps = { "_BaseMap", "baseColorTexture", "_MainTex", "_BaseColorMap", "_Albedo" };
        static readonly string[] BaseColorProps = { "_BaseColor", "baseColorFactor", "_Color" };
        static readonly string[] EmissionTexProps = { "_EmissionMap", "emissiveTexture", "_EmissiveColorMap" };
        static readonly string[] EmissionColorProps = { "_EmissionColor", "emissiveFactor", "_EmissiveColor" };
        static readonly string[] SkipShaderTokens = { "TextMeshPro", "Sprites/", "Particles", "Skybox", "UI/", "PoseFight/" };
        // Source materials kept as-is (no toon shading). Matched by name prefix.
        // Banner* = DevLab logos, Material.004/.005 = cage chain-link net. (Cage posts/frame stay toon.)
        static readonly string[] KeepOriginalMaterialPrefixes =
        {
            "Banner", "Material.004", "Material.005",
        };

        // One-shot auto apply: if this file exists after a script reload, the toon look is applied
        // to the open scene (only when it is the toon scene) and the file is deleted.
        const string ApplyRequestFile = "Library/PoseFightToon.apply";
        const string TargetSceneName = "characterScene_toon";

        static double _nextRequestCheck;

        [InitializeOnLoadMethod]
        static void RegisterApplyRequestWatcher()
        {
            EditorApplication.update -= PollApplyRequest;
            EditorApplication.update += PollApplyRequest;
        }

        static void PollApplyRequest()
        {
            if (EditorApplication.timeSinceStartup < _nextRequestCheck) return;
            _nextRequestCheck = EditorApplication.timeSinceStartup + 1.0;

            if (File.Exists(DumpRequestFile) && !EditorApplication.isCompiling)
            {
                File.Delete(DumpRequestFile);
                DumpSourceMaterials();
            }

            if (!File.Exists(ApplyRequestFile)) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != TargetSceneName) return;

            File.Delete(ApplyRequestFile);
            Debug.Log($"[PoseFight Toon] Auto-applying toon look to '{scene.name}'...");
            try
            {
                Apply(scene, false);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[PoseFight Toon] Failed: {e}");
            }
        }

        const string DumpRequestFile = "Library/PoseFightToon.dump";
        const string DumpOutputFile = "Library/PoseFightToonDump.txt";

        // Diagnostics: writes the source material setup of every toon material to Library/PoseFightToonDump.txt
        static void DumpSourceMaterials()
        {
            var sb = new System.Text.StringBuilder();
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { MaterialFolder }))
            {
                var toon = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                string src = toon.GetTag("PoseFightToonSource", false);
                sb.AppendLine($"== {toon.name}  src={src}");
                string[] parts = src.Split(':');
                if (parts.Length != 2) continue;
                string srcPath = AssetDatabase.GUIDToAssetPath(parts[0]);
                Material srcMat = null;
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(srcPath))
                    if (o is Material m && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out _, out long id) && id.ToString() == parts[1])
                        srcMat = m;
                if (srcMat == null) { sb.AppendLine("   (source not found)"); continue; }
                sb.AppendLine($"   shader={srcMat.shader.name} queue={srcMat.renderQueue} keywords=[{string.Join(",", srcMat.shaderKeywords)}]");
                Shader sh = srcMat.shader;
                for (int i = 0; i < sh.GetPropertyCount(); i++)
                {
                    string n = sh.GetPropertyName(i);
                    switch (sh.GetPropertyType(i))
                    {
                        case UnityEngine.Rendering.ShaderPropertyType.Texture:
                            Texture t = srcMat.GetTexture(n);
                            if (t != null) sb.AppendLine($"   tex {n} = {t.name} ({t.width}x{t.height}) scale={srcMat.GetTextureScale(n)} offset={srcMat.GetTextureOffset(n)}");
                            break;
                        case UnityEngine.Rendering.ShaderPropertyType.Color:
                            sb.AppendLine($"   col {n} = {srcMat.GetColor(n)}");
                            break;
                        case UnityEngine.Rendering.ShaderPropertyType.Vector:
                            sb.AppendLine($"   vec {n} = {srcMat.GetVector(n)}");
                            break;
                        default:
                            sb.AppendLine($"   flt {n} = {srcMat.GetFloat(n)}");
                            break;
                    }
                }
            }
            File.WriteAllText(DumpOutputFile, sb.ToString());
            Debug.Log($"[PoseFight Toon] Dumped source materials to {DumpOutputFile}");
        }

        [MenuItem("Tools/PoseFight/Toon/Apply Toon Look To Open Scene")]
        public static void ApplyToOpenScene()
        {
            Apply(SceneManager.GetActiveScene(), true);
        }

        static void Apply(Scene scene, bool confirm)
        {
            if (confirm && !EditorUtility.DisplayDialog("PoseFight Toon",
                    $"'{scene.name}' 씬에 툰 머티리얼 / 툰 볼륨 / 라이팅을 적용합니다.\n" +
                    "(씬 변경은 Ctrl+Z로 되돌릴 수 있고, 저장은 직접 해주세요)", "적용", "취소"))
                return;

            Shader toonShader = Shader.Find(ToonShaderName);
            Shader postShader = Shader.Find(PostShaderName);
            if (toonShader == null || postShader == null)
            {
                EditorUtility.DisplayDialog("PoseFight Toon", "툰 셰이더를 찾을 수 없습니다. 콘솔의 셰이더 컴파일 에러를 확인하세요.", "OK");
                return;
            }

            EnsureFolder(MaterialFolder);
            EnsureFolder(SettingsFolder);

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Apply Toon Look");
            int group = Undo.GetCurrentGroup();

            int featureCount = InstallRendererFeature(postShader);
            int converted = ConvertSceneMaterials(scene, toonShader, out int renderers);
            VolumeProfile profile = CreateOrUpdateProfile(scene);
            AssignProfile(scene, profile);
            SetupLighting(scene);
            SetupCameras(scene);

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();

            Debug.Log($"[PoseFight Toon] Done. Renderers: {renderers}, toon materials: {converted}, " +
                      $"renderer feature added to {featureCount} renderer(s), profile: {ProfilePath}");
        }

        [MenuItem("Tools/PoseFight/Toon/Convert Selected Materials To Toon")]
        public static void ConvertSelectedMaterials()
        {
            Shader toonShader = Shader.Find(ToonShaderName);
            if (toonShader == null) return;
            EnsureFolder(MaterialFolder);
            foreach (Object obj in Selection.objects)
            {
                if (obj is Material mat && !IsSkipped(mat))
                    GetOrCreateToonMaterial(mat, toonShader, false, new Dictionary<(Material, bool), Material>());
            }
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------
        // Renderer feature
        // ------------------------------------------------------------------
        static int InstallRendererFeature(Shader postShader)
        {
            int added = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:UniversalRendererData"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.StartsWith("Assets/")) continue;
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
                if (data == null) continue;

                ToonPostProcessFeature existing = null;
                foreach (var f in data.rendererFeatures)
                    if (f is ToonPostProcessFeature t) existing = t;

                if (existing != null)
                {
                    existing.ToonShader = postShader;
                    existing.SetActive(true);
                    EditorUtility.SetDirty(existing);
                    continue;
                }

                var feature = ScriptableObject.CreateInstance<ToonPostProcessFeature>();
                feature.name = "PoseFightToonPostProcess";
                feature.ToonShader = postShader;
                AssetDatabase.AddObjectToAsset(feature, data);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

                var so = new SerializedObject(data);
                SerializedProperty features = so.FindProperty("m_RendererFeatures");
                SerializedProperty map = so.FindProperty("m_RendererFeatureMap");
                features.arraySize++;
                features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
                map.arraySize++;
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
                so.ApplyModifiedProperties();

                feature.Create();
                EditorUtility.SetDirty(data);
                added++;
            }
            return added;
        }

        // ------------------------------------------------------------------
        // Materials
        // ------------------------------------------------------------------
        static int ConvertSceneMaterials(Scene scene, Shader toonShader, out int rendererCount)
        {
            var cache = new Dictionary<(Material, bool), Material>();
            rendererCount = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer || r is SpriteRenderer)
                        continue;

                    bool isCharacter = IsCharacterRenderer(r);
                    Material[] mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        Material src = mats[i];
                        if (src == null) continue;
                        if (src.shader == toonShader) src = ResolveSource(src) ?? src;
                        if (src.shader != toonShader && KeepOriginal(src))
                        {
                            // Restore the original material if an earlier run converted it.
                            if (mats[i] != src) { mats[i] = src; changed = true; }
                            continue;
                        }
                        if (src.shader == toonShader || IsSkipped(src)) continue;
                        mats[i] = GetOrCreateToonMaterial(src, toonShader, isCharacter, cache);
                        changed = true;
                    }

                    if (!changed) continue;
                    Undo.RecordObject(r, "Apply Toon Materials");
                    r.sharedMaterials = mats;
                    if (PrefabUtility.IsPartOfPrefabInstance(r))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                    rendererCount++;
                }
            }
            return cache.Count;
        }

        // Characters = skinned meshes, or meshes (props on bones) under an Animator that drives a skinned mesh.
        static bool IsCharacterRenderer(Renderer r)
        {
            if (r is SkinnedMeshRenderer) return true;
            Animator animator = r.GetComponentInParent<Animator>(true);
            return animator != null && animator.GetComponentInChildren<SkinnedMeshRenderer>(true) != null;
        }

        static bool IsSkipped(Material m)
        {
            if (m.shader == null) return true;
            string n = m.shader.name;
            foreach (string token in SkipShaderTokens)
                if (n.Contains(token)) return true;
            return false;
        }

        // Source materials drawn as a flat color with toon highlights instead of their texture (cage posts/frame).
        static readonly string[] SolidMetalMaterialPrefixes = { "Edge Wear Peeled Metal" };

        static void ApplySolidMetalOverride(Material src, Material toon)
        {
            bool match = false;
            foreach (string prefix in SolidMetalMaterialPrefixes)
                if (src.name.StartsWith(prefix)) { match = true; break; }
            if (!match) return;

            toon.SetTexture("_BaseMap", null);
            toon.SetColor("_BaseColor", new Color(0.17f, 0.18f, 0.21f, 1f));
            toon.SetColor("_ShadeColor", new Color(0.40f, 0.40f, 0.55f, 1f));
            toon.SetColor("_SpecularColor", new Color(0.92f, 0.95f, 1f, 1f));
            toon.SetFloat("_SpecularIntensity", 1.2f);
            toon.SetFloat("_SpecularSize", 0.28f);
            toon.SetFloat("_SpecularSoftness", 0.015f);
            toon.SetColor("_RimColor", new Color(0.75f, 0.82f, 1f, 1f));
            toon.SetFloat("_RimIntensity", 0.55f);
            toon.SetFloat("_RimWidth", 0.22f);
            toon.SetFloat("_RimSoftness", 0.02f);
            toon.SetFloat("_RimLitOnly", 0.3f);
        }

        static bool KeepOriginal(Material m)
        {
            foreach (string prefix in KeepOriginalMaterialPrefixes)
                if (m.name.StartsWith(prefix)) return true;
            return false;
        }

        static Material GetOrCreateToonMaterial(Material src, Shader toonShader, bool isCharacter,
                                                Dictionary<(Material, bool), Material> cache)
        {
            if (cache.TryGetValue((src, isCharacter), out Material cached)) return cached;

            string suffix = isCharacter ? "_ToonChar" : "_Toon";
            string fileName = Sanitize(src.name) + suffix + ".mat";
            string path = $"{MaterialFolder}/{fileName}";

            // Disambiguate different source materials that share a name.
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null && existing.GetTag("PoseFightToonSource", false) != SourceId(src))
            {
                path = AssetDatabase.GenerateUniqueAssetPath(path);
                existing = null;
            }

            Material toon = existing;
            if (toon == null)
            {
                toon = new Material(toonShader) { name = Path.GetFileNameWithoutExtension(path) };
                toon.SetOverrideTag("PoseFightToonSource", SourceId(src));
                AssetDatabase.CreateAsset(toon, path);
            }
            else
            {
                toon.shader = toonShader;
            }

            CopySurface(src, toon);
            ApplyStyle(toon, isCharacter);
            ApplySolidMetalOverride(src, toon);
            EditorUtility.SetDirty(toon);

            cache[(src, isCharacter)] = toon;
            return toon;
        }

        static Material ResolveSource(Material toon)
        {
            string[] parts = toon.GetTag("PoseFightToonSource", false).Split(':');
            if (parts.Length != 2) return null;
            string path = AssetDatabase.GUIDToAssetPath(parts[0]);
            if (string.IsNullOrEmpty(path)) return null;
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is Material m && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out _, out long id) && id.ToString() == parts[1])
                    return m;
            return null;
        }

        static string SourceId(Material src)
        {
            return AssetDatabase.TryGetGUIDAndLocalFileIdentifier(src, out string guid, out long id)
                ? $"{guid}:{id}"
                : src.name;
        }

        static void CopySurface(Material src, Material dst)
        {
            // Base map + tiling
            Texture baseTex = null;
            foreach (string p in BaseTexProps)
            {
                if (!src.HasProperty(p)) continue;
                baseTex = src.GetTexture(p);
                if (baseTex == null) continue;
                Vector2 scale = src.GetTextureScale(p);
                Vector2 offset = src.GetTextureOffset(p);
                if (src.HasVector(p + "_ST"))
                {
                    Vector4 st = src.GetVector(p + "_ST");
                    if (st.x != 0 || st.y != 0) { scale = new Vector2(st.x, st.y); offset = new Vector2(st.z, st.w); }
                }
                dst.SetTextureScale("_BaseMap", scale);
                dst.SetTextureOffset("_BaseMap", offset);
                dst.SetTextureScale("_EmissionMap", scale);
                dst.SetTextureOffset("_EmissionMap", offset);
                break;
            }
            dst.SetTexture("_BaseMap", baseTex);

            // glTF materials can sample a texture from UV1 (TEXCOORD_1).
            float uvChannel = 0f;
            foreach (string p in new[] { "baseColorTexture_texCoord", "emissiveTexture_texCoord" })
                if (src.HasProperty(p)) { uvChannel = src.GetFloat(p); break; }
            dst.SetFloat("_UVChannel", uvChannel > 0.5f ? 1f : 0f);

            Color baseColor = Color.white;
            foreach (string p in BaseColorProps)
            {
                if (src.HasProperty(p)) { baseColor = src.GetColor(p); break; }
            }
            dst.SetColor("_BaseColor", baseColor);

            // Alpha
            bool alphaTest = src.IsKeywordEnabled("_ALPHATEST_ON") ||
                             (src.renderQueue >= (int)RenderQueue.AlphaTest && src.renderQueue < (int)RenderQueue.GeometryLast) ||
                             src.renderQueue >= (int)RenderQueue.Transparent;
            float cutoff = src.HasProperty("_Cutoff") ? src.GetFloat("_Cutoff")
                         : src.HasProperty("alphaCutoff") ? src.GetFloat("alphaCutoff") : 0.5f;
            if (src.renderQueue >= (int)RenderQueue.Transparent) cutoff = Mathf.Min(cutoff, 0.3f);
            dst.SetFloat("_AlphaClip", alphaTest ? 1 : 0);
            dst.SetFloat("_Cutoff", cutoff);
            SetKeyword(dst, "_ALPHATEST_ON", alphaTest);
            dst.renderQueue = alphaTest ? (int)RenderQueue.AlphaTest : -1;

            // Cull
            float cull = 2f;
            if (src.HasProperty("_Cull")) cull = src.GetFloat("_Cull");
            else if (src.HasProperty("_CullMode")) cull = src.GetFloat("_CullMode");
            if (src.doubleSidedGI || src.IsKeywordEnabled("_DOUBLESIDED_ON") || (src.HasProperty("_DoubleSided") && src.GetFloat("_DoubleSided") > 0.5f))
                cull = 0f;
            dst.SetFloat("_Cull", cull);

            // Emission
            Texture emTex = null;
            foreach (string p in EmissionTexProps)
                if (src.HasProperty(p) && (emTex = src.GetTexture(p)) != null) break;

            Color emColor = Color.black;
            foreach (string p in EmissionColorProps)
                if (src.HasProperty(p)) { emColor = src.GetColor(p); break; }

            bool urpEmissionOff = src.HasProperty("_EmissionColor") && src.shader.name.StartsWith("Universal Render Pipeline")
                                  && !src.IsKeywordEnabled("_EMISSION");
            if (urpEmissionOff) emColor = Color.black;

            dst.SetTexture("_EmissionMap", emTex);
            dst.SetColor("_EmissionColor", emColor);
        }

        static void ApplyStyle(Material m, bool isCharacter)
        {
            if (isCharacter)
            {
                m.SetColor("_ShadeColor", new Color(0.50f, 0.43f, 0.60f, 1f));
                m.SetFloat("_ShadeThreshold", 0.0f);
                m.SetFloat("_ShadeSoftness", 0.02f);
                m.SetFloat("_MidToneThreshold", 0.5f);
                m.SetFloat("_MidToneStrength", 0.12f);
                m.SetFloat("_SpecularIntensity", 0.35f);
                m.SetFloat("_SpecularSize", 0.15f);
                // Cool rim that also shows on the dark side so fighters pop out of the dark arena.
                m.SetColor("_RimColor", new Color(0.72f, 0.82f, 1f, 1f));
                m.SetFloat("_RimIntensity", 0.6f);
                m.SetFloat("_RimWidth", 0.32f);
                m.SetFloat("_RimLitOnly", 0.25f);
                m.SetFloat("_AmbientFlatten", 0.75f);
                m.SetColor("_OutlineColor", new Color(0.07f, 0.05f, 0.09f, 1f));
                m.SetFloat("_OutlineWidth", 2.5f);
                m.SetFloat("_OutlineMaxDistance", 200f);
                m.SetFloat("_LightIntensity", 1f);
                m.SetFloat("_MaxLightIntensity", 1.15f);
                m.SetShaderPassEnabled("SRPDefaultUnlit", true);
            }
            else
            {
                m.SetColor("_ShadeColor", new Color(0.42f, 0.40f, 0.55f, 1f));
                m.SetFloat("_ShadeThreshold", 0.05f);
                m.SetFloat("_ShadeSoftness", 0.04f);
                m.SetFloat("_MidToneThreshold", 0.55f);
                m.SetFloat("_MidToneStrength", 0.1f);
                m.SetFloat("_SpecularIntensity", 0f);
                m.SetFloat("_RimIntensity", 0.12f);
                m.SetFloat("_RimWidth", 0.25f);
                m.SetFloat("_RimLitOnly", 0.8f);
                m.SetFloat("_AmbientFlatten", 0.85f);
                m.SetFloat("_OutlineWidth", 0f);
                m.SetFloat("_LightIntensity", 1f);
                m.SetFloat("_MaxLightIntensity", 1.0f);
                // Environment edges come from the screen-space toon volume; skip the hull pass entirely.
                m.SetShaderPassEnabled("SRPDefaultUnlit", false);
            }
        }

        // ------------------------------------------------------------------
        // Volume
        // ------------------------------------------------------------------
        static VolumeProfile CreateOrUpdateProfile(Scene scene)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                Volume sceneVolume = FindGlobalVolume(scene);
                string srcPath = sceneVolume != null && sceneVolume.sharedProfile != null
                    ? AssetDatabase.GetAssetPath(sceneVolume.sharedProfile)
                    : null;

                if (!string.IsNullOrEmpty(srcPath) && srcPath != ProfilePath && AssetDatabase.CopyAsset(srcPath, ProfilePath))
                    profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
                else
                {
                    profile = ScriptableObject.CreateInstance<VolumeProfile>();
                    AssetDatabase.CreateAsset(profile, ProfilePath);
                }
            }

            var tonemapping = GetOrAdd<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.Neutral);

            var bloom = GetOrAdd<Bloom>(profile);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.7f);
            bloom.scatter.Override(0.6f);

            // Dark, gritty grade: slightly under-exposed, punchy contrast, no saturation boost
            // (saturated primaries in flat light are what made the arena look toy-like).
            var color = GetOrAdd<ColorAdjustments>(profile);
            color.postExposure.Override(-0.2f);
            color.contrast.Override(24f);
            color.saturation.Override(-8f);

            var smh = GetOrAdd<ShadowsMidtonesHighlights>(profile);
            smh.shadows.Override(new Vector4(0.88f, 0.92f, 1.08f, -0.12f));   // cool, crushed shadows
            smh.midtones.Override(new Vector4(1f, 0.98f, 0.98f, -0.04f));
            smh.highlights.Override(new Vector4(1.04f, 1f, 0.94f, 0f));       // warm spotlight highlights

            var vignette = GetOrAdd<Vignette>(profile);
            vignette.color.Override(new Color(0.01f, 0.01f, 0.03f));
            vignette.intensity.Override(0.38f);
            vignette.smoothness.Override(0.5f);

            var toon = GetOrAdd<ToonVolume>(profile);
            toon.intensity.Override(1f);
            toon.outlineThickness.Override(1.2f);
            toon.outlineColor.Override(new Color(0.06f, 0.05f, 0.09f, 1f));
            toon.outlineOpacity.Override(0.9f);
            toon.depthThreshold.Override(0.06f);
            toon.normalThreshold.Override(0.6f);
            toon.outlineFadeDistance.Override(250f);
            toon.colorSteps.Override(6);
            toon.posterizeBlend.Override(0.3f);
            toon.saturation.Override(1.0f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        static T GetOrAdd<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T comp))
            {
                comp.active = true;
                EditorUtility.SetDirty(comp);
                return comp;
            }

            comp = profile.Add<T>(false);
            comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            comp.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(comp, profile);
            EditorUtility.SetDirty(comp);
            return comp;
        }

        static Volume FindGlobalVolume(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Volume v in root.GetComponentsInChildren<Volume>(true))
                    if (v.isGlobal) return v;
            return null;
        }

        static void AssignProfile(Scene scene, VolumeProfile profile)
        {
            Volume volume = FindGlobalVolume(scene);
            if (volume == null)
            {
                var go = new GameObject("Toon Global Volume");
                SceneManager.MoveGameObjectToScene(go, scene);
                Undo.RegisterCreatedObjectUndo(go, "Create Toon Volume");
                volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
            }

            Undo.RecordObject(volume, "Assign Toon Profile");
            volume.sharedProfile = profile;
            volume.weight = 1f;
            volume.priority = Mathf.Max(volume.priority, 1f);
        }

        // ------------------------------------------------------------------
        // Lighting / camera
        // ------------------------------------------------------------------
        static void SetupLighting(Scene scene)
        {
            Light keyLight = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Light l in root.GetComponentsInChildren<Light>(true))
                    if (l.type == LightType.Directional) { keyLight = l; break; }

            if (keyLight == null)
            {
                var go = new GameObject("Toon Key Light");
                SceneManager.MoveGameObjectToScene(go, scene);
                Undo.RegisterCreatedObjectUndo(go, "Create Toon Key Light");
                keyLight = go.AddComponent<Light>();
                keyLight.type = LightType.Directional;
                go.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            }

            Undo.RecordObject(keyLight, "Toon Key Light");
            // Weak cool fill only: the arena is lit by the spotlights over the cage, not by a sun.
            keyLight.color = new Color(0.7f, 0.78f, 1f);
            keyLight.intensity = 0.12f;
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = 1f;

            Undo.RecordObject(keyLight.gameObject, "Toon Key Light");
            keyLight.gameObject.SetActive(true);

            // Dark cool ambient: the toon shader multiplies it with the shade color for the dark side.
            Color ambient = new Color(0.06f, 0.065f, 0.10f);
            RenderSettings.sun = keyLight;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.ambientIntensity = 1f;
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(ambient);
            RenderSettings.ambientProbe = sh;
        }

        static void SetupCameras(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Camera cam in root.GetComponentsInChildren<Camera>(true))
                {
                    var data = cam.GetUniversalAdditionalCameraData();
                    if (data == null) continue;
                    Undo.RecordObject(data, "Toon Camera");
                    data.renderPostProcessing = true;
                    if (data.antialiasing == AntialiasingMode.None)
                        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                    EditorUtility.SetDirty(data);
                }
            }
        }

        // ------------------------------------------------------------------
        static void SetKeyword(Material m, string keyword, bool on)
        {
            if (on) m.EnableKeyword(keyword);
            else m.DisableKeyword(keyword);
        }

        static string Sanitize(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name.Trim();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
