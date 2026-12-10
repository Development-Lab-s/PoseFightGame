using System.Collections.Generic;
using _00_WorkFolder.SUH.Audience.Scripts;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PoseFight.Audience.EditorTools
{
    /// <summary>
    /// Tools > Character Animator Controller
    /// Switches audience / jurors between their animation states (Sit_Cheer, Sit_Boo, Sit_BossHit, Cheer, Boo, BossHit).
    ///  - Play mode : changes them live (AudienceMember.PlayOnly) and the back-row crowd cards follow.
    ///  - Edit mode : sets each member's Start Anim (saved in the scene, undoable); "Preview" plays it in the Scene view.
    /// Targets can be everyone, only audience, only jurors, the selection, and filtered by seat group and percentage.
    /// </summary>
    public class CharacterAnimatorControllerWindow : EditorWindow
    {
        enum Target { Everyone, AudienceOnly, JurorsOnly, Selection }

        static readonly AudienceMember.Anim[] Sitting = { AudienceMember.Anim.Sit_Cheer, AudienceMember.Anim.Sit_Boo, AudienceMember.Anim.Sit_BossHit };
        static readonly AudienceMember.Anim[] Standing = { AudienceMember.Anim.Cheer, AudienceMember.Anim.Boo, AudienceMember.Anim.BossHit };

        [SerializeField] Target target = Target.Everyone;
        [SerializeField] List<string> disabledGroups = new List<string>();
        [SerializeField] float percent = 100f;
        [SerializeField] int mixSeed;
        [SerializeField] bool includeCards = true;
        [SerializeField] bool preview;
        [SerializeField] float previewSpeed = 1f;

        AudienceOptimizerSettings settings;
        readonly List<AudienceMember> previewSet = new List<AudienceMember>();
        readonly Dictionary<RuntimeAnimatorController, Dictionary<string, AnimationClip>> clipCache = new Dictionary<RuntimeAnimatorController, Dictionary<string, AnimationClip>>();
        double previewStart, lastSample;
        Vector2 scroll;

        [MenuItem("Tools/Character Animator Controller", priority = 0)]
        public static void Open() => GetWindow<CharacterAnimatorControllerWindow>("Character Animator").Show();

        void OnEnable()
        {
            settings = AudienceOptimizerSettings.Load();
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayMode;
            Selection.selectionChanged += Repaint;
        }

        void OnDisable()
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnPlayMode;
            Selection.selectionChanged -= Repaint;
            StopPreview();
        }

        void OnPlayMode(PlayModeStateChange c)
        {
            if (c == PlayModeStateChange.ExitingEditMode) StopPreview();
            Repaint();
        }

        // ------------------------------------------------------------------ GUI

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            bool playing = Application.isPlaying;
            EditorGUILayout.HelpBox(playing
                ? "Play 모드: 버튼을 누르면 바로 해당 애니메이션으로 바뀝니다."
                : "Edit 모드: 버튼은 시작 애니메이션(Start Anim)을 바꿔 씬에 저장합니다. Preview 를 켜면 Scene 뷰에서 재생됩니다.",
                MessageType.Info);

            target = (Target)EditorGUILayout.EnumPopup("대상", target);
            if (target != Target.Selection) DrawGroups();
            using (new EditorGUILayout.HorizontalScope())
            {
                percent = EditorGUILayout.Slider(new GUIContent("적용 비율 %", "대상 중 랜덤으로 이 비율만 바꿈 (섞인 반응)"), percent, 1f, 100f);
                if (GUILayout.Button("섞기", GUILayout.Width(44))) mixSeed++;
            }
            includeCards = EditorGUILayout.Toggle(new GUIContent("뒷줄 카드도 같이", "CrowdCards (2D 관중) 도 같은 앉은 동작으로"), includeCards);

            var targets = CollectTargets();
            EditorGUILayout.LabelField("대상 " + targets.Count + "명", EditorStyles.miniBoldLabel);

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("앉아서", EditorStyles.boldLabel);
            StateRow(Sitting, targets);
            EditorGUILayout.LabelField("일어서서", EditorStyles.boldLabel);
            StateRow(Standing, targets);

            EditorGUILayout.Space(6);
            if (GUILayout.Button("랜덤 반응 (각자 아무 상태)")) Apply(targets, null);

            EditorGUILayout.Space(8);
            using (new EditorGUI.DisabledScope(playing))
            {
                bool p = EditorGUILayout.ToggleLeft("Preview (Scene 뷰에서 재생)", preview, EditorStyles.boldLabel);
                if (p != preview) { if (p) StartPreview(); else StopPreview(); }
                previewSpeed = EditorGUILayout.Slider("Preview 속도", previewSpeed, 0.1f, 2f);
            }

            EditorGUILayout.Space(8);
            DrawCounts(targets, playing);
            EditorGUILayout.EndScrollView();
        }

        void DrawGroups()
        {
            var root = GameObject.Find(AudienceSeatPopulator.RealSeatsRoot);
            if (root == null) return;
            EditorGUILayout.LabelField("좌석 그룹", EditorStyles.miniBoldLabel);
            int col = 0;
            EditorGUILayout.BeginHorizontal();
            foreach (Transform g in root.transform)
            {
                bool on = !disabledGroups.Contains(g.name);
                bool n = GUILayout.Toggle(on, g.name, EditorStyles.miniButton, GUILayout.MinWidth(70));
                if (n != on) { if (n) disabledGroups.Remove(g.name); else disabledGroups.Add(g.name); }
                if (++col % 4 == 0) { EditorGUILayout.EndHorizontal(); EditorGUILayout.BeginHorizontal(); }
            }
            EditorGUILayout.EndHorizontal();
        }

        void StateRow(AudienceMember.Anim[] anims, List<AudienceMember> targets)
        {
            using (new EditorGUILayout.HorizontalScope())
                foreach (var a in anims)
                    if (GUILayout.Button(a.ToString(), GUILayout.Height(32))) Apply(targets, a);
        }

        void DrawCounts(List<AudienceMember> targets, bool playing)
        {
            var counts = new Dictionary<AudienceMember.Anim, int>();
            foreach (var m in targets)
            {
                var a = playing ? m.Current : m.StartAnim;
                counts[a] = counts.TryGetValue(a, out int n) ? n + 1 : 1;
            }
            EditorGUILayout.LabelField(playing ? "현재 상태" : "시작 상태", EditorStyles.boldLabel);
            foreach (AudienceMember.Anim a in System.Enum.GetValues(typeof(AudienceMember.Anim)))
                if (counts.TryGetValue(a, out int n)) EditorGUILayout.LabelField("  " + a, n.ToString());
        }

        // ------------------------------------------------------------------ targets / apply

        bool IsJuror(AudienceMember m)
        {
            if (m.name.StartsWith("Juror")) return true;
            var p = m.transform.parent;
            return p != null && settings != null && settings.jurorGroups.Contains(p.name);
        }

        List<AudienceMember> CollectTargets()
        {
            var list = new List<AudienceMember>();
            if (target == Target.Selection)
            {
                var seen = new HashSet<AudienceMember>();
                foreach (var go in Selection.gameObjects)
                    foreach (var m in go.GetComponentsInChildren<AudienceMember>(true))
                        if (seen.Add(m)) list.Add(m);
                return list;
            }
            foreach (var m in FindObjectsByType<AudienceMember>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var p = m.transform.parent;
                if (p != null && disabledGroups.Contains(p.name)) continue;
                bool j = IsJuror(m);
                if (target == Target.AudienceOnly && j) continue;
                if (target == Target.JurorsOnly && !j) continue;
                list.Add(m);
            }
            list.Sort((a, b) => a.GetInstanceID().CompareTo(b.GetInstanceID()));
            return list;
        }

        /// <param name="anim">null = random state per member.</param>
        void Apply(List<AudienceMember> targets, AudienceMember.Anim? anim)
        {
            var rng = new System.Random(mixSeed * 7919 + 17);
            var all = (AudienceMember.Anim[])System.Enum.GetValues(typeof(AudienceMember.Anim));
            bool playing = Application.isPlaying;
            if (!playing) Undo.RecordObjects(targets.ToArray(), "Set audience start anim");

            foreach (var m in targets)
            {
                if (percent < 100f && rng.NextDouble() * 100.0 >= percent) continue;
                var a = anim ?? all[rng.Next(all.Length)];
                if (playing) m.PlayOnly(a);
                else { m.StartAnim = a; EditorUtility.SetDirty(m); }
            }

            if (includeCards && anim.HasValue && target != Target.JurorsOnly)
                foreach (var cc in FindObjectsByType<CrowdCards>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    cc.SetClip(anim.Value);

            if (!playing)
            {
                foreach (var m in targets) if (m != null) EditorSceneManager.MarkSceneDirty(m.gameObject.scene);
                if (preview) StartPreview();
            }
            SceneView.RepaintAll();
        }

        // ------------------------------------------------------------------ edit-mode preview

        void StartPreview()
        {
            if (Application.isPlaying) return;
            if (!AnimationMode.InAnimationMode()) AnimationMode.StartAnimationMode();
            previewSet.Clear();
            previewSet.AddRange(CollectTargets());
            clipCache.Clear();
            previewStart = EditorApplication.timeSinceStartup;
            foreach (var m in previewSet)
            {
                var an = m.Animator;
                if (an == null || an.hasTransformHierarchy) continue;
                // Optimized rigs have no bone transforms to sample: drive the Animator itself.
                an.Rebind();
                an.Play(m.StartAnim.ToString(), 0, Offset(m));
                an.Update(0f);
            }
            preview = true;
        }

        void StopPreview()
        {
            if (!preview && !AnimationMode.InAnimationMode()) return;
            preview = false;
            foreach (var m in previewSet)
            {
                if (m == null || m.Animator == null || m.Animator.hasTransformHierarchy) continue;
                m.Animator.Rebind();
                m.Animator.Update(0f);
            }
            previewSet.Clear();
            if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
            SceneView.RepaintAll();
        }

        static float Offset(AudienceMember m) => Mathf.Abs(m.GetInstanceID() * 0.6180339f) % 1f;

        void Tick()
        {
            if (!preview || Application.isPlaying) return;
            double now = EditorApplication.timeSinceStartup;
            float dt = (float)(now - lastSample);
            if (dt < 1f / 30f) return;
            lastSample = now;
            float t = (float)(now - previewStart) * previewSpeed;

            AnimationMode.BeginSampling();
            foreach (var m in previewSet)
            {
                if (m == null) continue;
                var an = m.Animator;
                if (an == null) continue;
                if (!an.hasTransformHierarchy) { an.Update(Mathf.Min(dt, 0.1f) * previewSpeed); continue; }
                var clip = ClipFor(an, m.StartAnim.ToString());
                if (clip == null) continue;
                float len = Mathf.Max(clip.length, 0.01f);
                AnimationMode.SampleAnimationClip(m.gameObject, clip, Mathf.Repeat(t + Offset(m) * len, len));
            }
            AnimationMode.EndSampling();
            SceneView.RepaintAll();
        }

        AnimationClip ClipFor(Animator an, string state)
        {
            var ctrl = an.runtimeAnimatorController;
            if (ctrl == null) return null;
            if (!clipCache.TryGetValue(ctrl, out var map))
            {
                map = new Dictionary<string, AnimationClip>();
                foreach (var c in ctrl.animationClips) map[AudienceOptimizerSettings.NormalizeClipName(c.name)] = c;
                if (ctrl is AnimatorOverrideController ov)
                {
                    var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                    ov.GetOverrides(pairs);
                    foreach (var kv in pairs) if (kv.Value != null) map[AudienceOptimizerSettings.NormalizeClipName(kv.Key.name)] = kv.Value;
                }
                clipCache[ctrl] = map;
            }
            return map.TryGetValue(state, out var clip) ? clip : null;
        }
    }
}
