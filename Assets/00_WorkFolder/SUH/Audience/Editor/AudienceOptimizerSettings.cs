using System.Collections.Generic;
using System.Globalization;
using System.IO;
using _00_WorkFolder.SUH.Audience.Scripts;
using UnityEditor;
using UnityEngine;

namespace PoseFight.Audience.EditorTools
{
    /// <summary>
    /// Settings shared by the Audience Optimizer tools (Tools/Audience/Audience Optimizer).
    /// Stored at Audience/Editor/AudienceOptimizerSettings.asset so the team gets the same result.
    /// </summary>
    public class AudienceOptimizerSettings : ScriptableObject
    {
        public const string Root = "Assets/00_WorkFolder/SUH/Audience/";
        public const string AssetPath = Root + "Editor/AudienceOptimizerSettings.asset";
        public const string VariantsDir = Root + "Variants/";
        public const string CardsDir = Root + "Cards/";
        public const string FrameFile = CardsDir + "CrowdAtlasFrame.txt";
        public const string BaseController = Root + "Animations/AudienceSeated.controller";
        public const string ModelsDir = "Assets/00_WorkFolder/SUH/_Models/Character/";

        [Header("Characters")]
        [Tooltip("Audience models (FBX). Placed at random in the stands and baked into the crowd cards.")]
        public List<GameObject> audienceModels = new List<GameObject>();
        [Tooltip("Juror models (FBX). Placed on the ringside chairs.")]
        public List<GameObject> jurorModels = new List<GameObject>();
        [Tooltip("RealSeats groups that get jurors instead of audience.")]
        public List<string> jurorGroups = new List<string> { "Ringside" };
        [Tooltip("Random seed for seat placement / card variants. Change it to reshuffle.")]
        public int seed = 12345;
        [Tooltip("Pushes every seated character forward (metres, along its facing) so the legs clear the chair seat. " +
                 "Measured: the new models need ~0.52 on the arena chairs.")]
        public float seatForwardOffset = 0.56f;

        [Header("Mesh combine (1 draw call per character)")]
        [Tooltip("Max texture size per part in the audience atlas (they are far away).")]
        public int audiencePartTexture = 1024;
        [Tooltip("Max texture size per part in the juror atlas (close to the camera).")]
        public int jurorPartTexture = 2048;
        [Tooltip("Mesh LOD levels generated for the combined mesh (0 = none).")]
        public int meshLods = 8;
        [Tooltip("Skin weights for the audience. 2 bones is cheaper and hard to tell apart at a distance.")]
        public SkinQuality audienceSkinQuality = SkinQuality.Bone2;
        [Tooltip("Turn on 'Optimize Game Objects' in the audience FBX import (no 930 bone Transforms per member = much cheaper animation). Jurors are left as-is.")]
        public bool optimizeAudienceRig = true;

        [Header("Crowd cards (viewport frame flipbook)")]
        public bool bakeSitCheer = true;
        public bool bakeSitBoo = true;
        public bool bakeSitBossHit = true;
        [Range(4, 32)] public int framesPerClip = 12;
        [Tooltip("Pixels per frame in the atlas.")]
        public int cellSize = 256;
        public int maxAtlasWidth = 4096;
        [Tooltip("Seat scale the cards were built for (RealSeats members use 1.7).")]
        public float seatScale = 1.7f;

        [Header("Viewport frame (character space, unscaled)")]
        public Vector3 frameCenter = new Vector3(-0.0417f, 0.8714f, 0.2572f);
        public float frameSide = 1.8986f;

        [Header("Bake lighting")]
        public Color bakeLightColor = Color.white;
        public float bakeLightIntensity = 1.6f;
        public Vector3 bakeLightEuler = new Vector3(35f, 160f, 0f);
        public Color bakeAmbient = new Color(0.45f, 0.45f, 0.5f);

        public List<CrowdCards.Clip> BakeClips()
        {
            var list = new List<CrowdCards.Clip>();
            if (bakeSitCheer) list.Add(CrowdCards.Clip.Sit_Cheer);
            if (bakeSitBoo) list.Add(CrowdCards.Clip.Sit_Boo);
            if (bakeSitBossHit) list.Add(CrowdCards.Clip.Sit_BossHit);
            return list;
        }

        public static string VariantPrefabPath(GameObject model) => VariantsDir + model.name + "/" + model.name + ".prefab";

        public static GameObject LoadVariantPrefab(GameObject model) =>
            model == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(VariantPrefabPath(model));

        public static AudienceOptimizerSettings Load()
        {
            var s = AssetDatabase.LoadAssetAtPath<AudienceOptimizerSettings>(AssetPath);
            if (s != null) return s;

            s = CreateInstance<AudienceOptimizerSettings>();
            foreach (var name in new[] { "Audience", "Audience_3", "Audience_4", "Audience_5", "Audience_6" })
            {
                var m = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + name + ".fbx");
                if (m != null) s.audienceModels.Add(m);
            }
            var juror = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "Juror.fbx");
            if (juror != null) s.jurorModels.Add(juror);
            s.ReadFrameFile();
            AssetDatabase.CreateAsset(s, AssetPath);
            AssetDatabase.SaveAssets();
            return s;
        }

        public void ReadFrameFile()
        {
            if (!File.Exists(FrameFile)) return;
            var inv = CultureInfo.InvariantCulture;
            foreach (var line in File.ReadAllLines(FrameFile))
            {
                var kv = line.Split('=');
                if (kv.Length != 2 || !float.TryParse(kv[1], NumberStyles.Float, inv, out float v)) continue;
                switch (kv[0].Trim())
                {
                    case "centerX": frameCenter.x = v; break;
                    case "centerY": frameCenter.y = v; break;
                    case "centerZ": frameCenter.z = v; break;
                    case "side": frameSide = v; break;
                }
            }
        }

        public void WriteFrameFile()
        {
            var inv = CultureInfo.InvariantCulture;
            File.WriteAllText(FrameFile,
                "centerX=" + frameCenter.x.ToString("F4", inv) + "\ncenterY=" + frameCenter.y.ToString("F4", inv) +
                "\ncenterZ=" + frameCenter.z.ToString("F4", inv) + "\nside=" + frameSide.ToString("F4", inv) + "\n");
            AssetDatabase.ImportAsset(FrameFile);
        }

        /// <summary>"Human.rigify|Audience_Sit_Cheer" / "Sit_Cheer" -> "Sit_Cheer".</summary>
        public static string NormalizeClipName(string clip)
        {
            int bar = clip.LastIndexOf('|');
            if (bar >= 0) clip = clip.Substring(bar + 1);
            if (clip.StartsWith("Audience_")) clip = clip.Substring("Audience_".Length);
            if (clip.StartsWith("Juror_")) clip = clip.Substring("Juror_".Length);
            return clip;
        }

        public static Dictionary<string, AnimationClip> ModelClips(GameObject model)
        {
            var result = new Dictionary<string, AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(model)))
                if (o is AnimationClip c && !c.name.StartsWith("__preview__"))
                    result[NormalizeClipName(c.name)] = c;
            return result;
        }
    }
}
