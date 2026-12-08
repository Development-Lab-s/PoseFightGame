using System.IO;
using _00_WorkFolder.SUH.BroadcastHUD.Scripts;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace PoseFight.BroadcastHUD.Editor
{
    /// <summary>
    /// Builds the UFC-broadcast style HUD (scoreboard + DevLab SPORTS corner bug) into the active scene
    /// and saves it as a prefab. Re-running replaces the previous instance.
    /// Measurements are taken from a 2000px-wide broadcast frame and scaled to a 1920x1080 canvas.
    /// </summary>
    public static class BroadcastHUDBuilder
    {
        private const string Root = "Assets/00_WorkFolder/SUH/BroadcastHUD";
        private const string TexDir = Root + "/Textures";
        private const string PrefabPath = Root + "/Prefabs/BroadcastHUD.prefab";
        private const string RoundedPath = TexDir + "/UI_RoundedRect.png";
        private const string BugPath = TexDir + "/DevLab_SportsBug.png";
        private const string WordmarkPath = TexDir + "/DevLab_Wordmark_White.png";

        // Board geometry (canvas px @1920x1080, before the runtime scoreboardScale)
        private const float BoardW = 1036f, BoardH = 55f;
        private const float TabW = 356f, TabH = 32f, TabGap = 8f;
        private const float Radius = 4f;

        private static readonly Color BarTop = C(52, 55, 54, 0.94f);
        private static readonly Color BarBottom = C(27, 30, 29, 0.94f);
        private static readonly Color Highlight = C(92, 97, 99, 0.85f);
        private static readonly Color RedCorner = C(212, 22, 28);
        private static readonly Color RedCornerDark = C(160, 10, 14);
        private static readonly Color BlackCorner = C(6, 6, 6);
        private static readonly Color SeparatorCol = C(128, 130, 130);
        private static readonly Color RoundBoxTop = C(176, 178, 178);
        private static readonly Color RoundBoxBottom = C(138, 140, 140);
        private static readonly Color RoundTextCol = C(34, 36, 36);
        private static readonly Color TextCol = C(246, 246, 246);

        [MenuItem("PoseFight/Broadcast HUD/Add To Active Scene")]
        public static void AddToActiveScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[BroadcastHUD] Stop play mode before building the HUD.");
                return;
            }
            EnsureTextures();
            var rounded = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedPath);
            var bug = AssetDatabase.LoadAssetAtPath<Sprite>(BugPath);
            var wordmark = AssetDatabase.LoadAssetAtPath<Sprite>(WordmarkPath);

            var existing = GameObject.Find("BroadcastHUD");
            if (existing) Undo.DestroyObjectImmediate(existing);

            // ---- Canvas ----
            var canvasGo = new GameObject("BroadcastHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.layer = LayerMask.NameToLayer("UI");
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // ---- Corner bug (DevLab SPORTS) ----
            var logo = NewImage("DevLabSportsBug", canvasGo.transform, bug, Color.white);
            logo.preserveAspect = true;
            logo.color = new Color(1f, 1f, 1f, 0.92f);

            // ---- Scoreboard ----
            var board = NewRect("Scoreboard", canvasGo.transform);
            board.sizeDelta = new Vector2(BoardW, BoardH + TabGap + TabH);

            // Main bar
            var bar = NewImage("Bar", board, rounded, Color.white);
            Rounded(bar);
            Place(bar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(BoardW, BoardH));
            Gradient(bar, BarTop, BarBottom);

            // 1px top highlight that follows the rounded top edge
            var hl = NewImage("TopHighlight", bar.transform, null, Highlight);
            var hlRt = hl.rectTransform;
            hlRt.anchorMin = new Vector2(0f, 1f); hlRt.anchorMax = new Vector2(1f, 1f);
            hlRt.offsetMin = new Vector2(Radius, -1f); hlRt.offsetMax = new Vector2(-Radius, 0f);

            // Left fighter (red corner)
            var leftName = NewText("LeftName", bar.transform, "플레이어", 31f, TextCol);
            Place(leftName.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-358f, 0f), new Vector2(300f, BoardH));
            leftName.overflowMode = TextOverflowModes.Ellipsis;

            var red = NewImage("RedCorner", bar.transform, null, Color.white);
            Place(red.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-194f, 0f), new Vector2(14f, 39f));
            Gradient(red, RedCorner, RedCornerDark);

            // Brand (DevLab wordmark in the "UFC" slot)
            var brand = NewImage("Brand", bar.transform, wordmark, Color.white);
            brand.preserveAspect = true;
            Place(brand.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-108f, 0f), new Vector2(104f, 29f));

            // Clock
            var clock = NewText("Clock", bar.transform, "5:00", 42f, TextCol);
            Place(clock.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(7f, 1f), new Vector2(120f, BoardH));
            clock.characterSpacing = -2f;

            // | R1 |
            var sep1 = NewImage("Separator L", bar.transform, null, SeparatorCol);
            Place(sep1.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(82f, 0f), new Vector2(3f, 25f));

            var roundBox = NewImage("RoundBox", bar.transform, rounded, Color.white);
            Rounded(roundBox);
            Place(roundBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(117f, 0f), new Vector2(44f, 28f));
            Gradient(roundBox, RoundBoxTop, RoundBoxBottom);
            var roundText = NewText("RoundText", roundBox.transform, "R1", 20f, RoundTextCol);
            Stretch(roundText.rectTransform);

            var sep2 = NewImage("Separator R", bar.transform, null, SeparatorCol);
            Place(sep2.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(152f, 0f), new Vector2(3f, 25f));

            // Right fighter (black corner)
            var black = NewImage("BlackCorner", bar.transform, null, BlackCorner);
            Place(black.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(194f, 0f), new Vector2(14f, 39f));

            var rightName = NewText("RightName", bar.transform, "보스", 31f, TextCol);
            Place(rightName.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(356f, 0f), new Vector2(300f, BoardH));
            rightName.overflowMode = TextOverflowModes.Ellipsis;

            // Subtitle tab (weight class)
            var tab = NewImage("SubtitleTab", board, rounded, Color.white);
            Rounded(tab);
            Place(tab.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -(BoardH + TabGap)), new Vector2(TabW, TabH));
            Gradient(tab, BarTop, BarBottom);
            var tabHl = Object.Instantiate(hl.gameObject, tab.transform);
            tabHl.name = "TopHighlight";
            var subtitle = NewText("SubtitleText", tab.transform, "헤비급", 21f, TextCol);
            Stretch(subtitle.rectTransform);

            // ---- Controller ----
            var sb = canvasGo.AddComponent<BroadcastScoreboard>();
            var so = new SerializedObject(sb);
            so.FindProperty("scoreboardRoot").objectReferenceValue = board;
            so.FindProperty("logoRoot").objectReferenceValue = logo.rectTransform;
            so.FindProperty("leftNameText").objectReferenceValue = leftName;
            so.FindProperty("rightNameText").objectReferenceValue = rightName;
            so.FindProperty("clockText").objectReferenceValue = clock;
            so.FindProperty("roundText").objectReferenceValue = roundText;
            so.FindProperty("subtitleText").objectReferenceValue = subtitle;
            so.ApplyModifiedPropertiesWithoutUndo();
            sb.enabled = false; sb.enabled = true; // re-run layout with the references set

            // ---- Prefab + scene ----
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath)!);
            PrefabUtility.SaveAsPrefabAssetAndConnect(canvasGo, PrefabPath, InteractionMode.AutomatedAction);
            Undo.RegisterCreatedObjectUndo(canvasGo, "Add Broadcast HUD");
            Selection.activeGameObject = canvasGo;
            EditorSceneManager.MarkSceneDirty(canvasGo.scene);
        }

        // ---------- helpers ----------

        private static Color C(int r, int g, int b, float a = 1f) => new Color(r / 255f, g / 255f, b / 255f, a);

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            return t;
        }

        private static void Rounded(Image img)
        {
            img.type = Image.Type.Sliced;
            img.fillCenter = true;
            // Sprite has an 8px corner radius; multiplier 2 => 4 canvas px.
            img.pixelsPerUnitMultiplier = 8f / Radius;
        }

        private static void Gradient(Graphic g, Color top, Color bottom)
        {
            g.gameObject.AddComponent<UIVerticalGradient>().Set(top, bottom);
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static void EnsureTextures()
        {
            if (!File.Exists(RoundedPath))
            {
                // 32x32 white rounded rect, 8px radius, anti-aliased edge.
                const int s = 32; const float r = 8f;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float cx = Mathf.Clamp(px, r, s - r), cy = Mathf.Clamp(py, r, s - r);
                    float d = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy)) - r;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d)));
                }
                File.WriteAllBytes(RoundedPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(RoundedPath);
            }

            ConfigureSprite(RoundedPath, new Vector4(8, 8, 8, 8));
            ConfigureSprite(BugPath, Vector4.zero);
            ConfigureSprite(WordmarkPath, Vector4.zero);
        }

        private static void ConfigureSprite(string path, Vector4 border)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti == null) { Debug.LogError($"[BroadcastHUD] Missing texture: {path}"); return; }
            bool changed = ti.textureType != TextureImporterType.Sprite || ti.spriteBorder != border || ti.mipmapEnabled;
            if (!changed) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.spriteBorder = border;
            ti.SaveAndReimport();
        }
    }
}
