using System.IO;
using _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns;
using _00_WorkFolder.PAP._01.Scripts.UI;
using _00_WorkFolder.SUH.TutorialUI.Scripts.Data;
using Mori.PoseDetection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts.Editor
{
    public static partial class TutorialUIBuilder
    {
        private const string Root = "Assets/00_WorkFolder/SUH/TutorialUI";
        private const string PrefabPath = Root + "/Prefabs/TutorialUI.prefab";
        private const string KoreanSource = Root + "/Fonts/Pretendard-Regular.otf";
        private const string KoreanPath = Root + "/Fonts/Pretendard-Regular SDF.asset";
        private const string PapFonts = "Assets/00_WorkFolder/PAP/Fonts/";
        private const string SceneName = "TutorialScene";
        private const string InstanceName = "Tutorial UI";

        private static readonly Color Yellow = new(1f, .902f, .051f);
        private static readonly Color Ink = new(.039f, .039f, .051f);
        private static readonly Color Red = new(.929f, .122f, .2f);
        private static readonly Color Pink = new(1f, .2f, .42f);
        private static readonly Color Night = new(.15f, .15f, .19f);
        private static readonly Color Clear = Color.clear;

        private static readonly Vector2 Middle = new(.5f, .5f);
        private static readonly Vector2 Top = new(.5f, 1f);
        private static readonly Vector2 Bottom = new(.5f, 0f);
        private static readonly Vector2 TopLeft = new(0f, 1f);
        private static readonly Vector2 TopRight = new(1f, 1f);
        private static readonly Vector2 BottomLeft = new(0f, 0f);
        private static readonly Vector2 BottomRight = new(1f, 0f);

        private static TMP_FontAsset _black;
        private static TMP_FontAsset _bold;
        private static TMP_FontAsset _italic;
        private static TMP_FontAsset _korean;
        private static Material _thick;

        [MenuItem("PoseFight/Tutorial UI/Build")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            _black = Load<TMP_FontAsset>(PapFonts + "Lato-BlackItalic SDF.asset");
            _bold = Load<TMP_FontAsset>(PapFonts + "Lato-BoldItalic SDF.asset");
            _italic = Load<TMP_FontAsset>(PapFonts + "Lato-Italic SDF.asset");
            _thick = Load<Material>(PapFonts + "Lato-BlackItalic SDF Thick Outline.mat");
            _korean = KoreanFont();
            TutorialMoveSO[] moves = Moves();

            GameObject canvas = Canvas();
            Transform parent = canvas.transform;
            TutorialPracticeView practice = Practice(parent);
            TutorialCutsceneView cutscene = Cutscene(parent);
            TutorialMoveCardView card = MoveCard(parent);
            TutorialPanel rules = Rules(parent);
            TutorialClearView clear = ClearScreen(parent);
            TutorialBannerView banner = Banner(parent);

            TutorialUIPreview preview = canvas.AddComponent<TutorialUIPreview>();
            Wire(preview, ("_cutscene", cutscene), ("_banner", banner), ("_card", card),
                ("_practice", practice), ("_rules", rules), ("_clear", clear));
            WireArray(preview, "_moves", moves);

            Directory.CreateDirectory(Root + "/Prefabs");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(canvas, PrefabPath);
            Object.DestroyImmediate(canvas);
            AssetDatabase.SaveAssets();
            Place(prefab);
        }

        private static void Place(GameObject prefab)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName) return;

            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == InstanceName) Object.DestroyImmediate(root);

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = InstanceName;
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static GameObject Canvas()
        {
            GameObject go = new(InstanceName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.layer = LayerMask.NameToLayer("UI");
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;
            return go;
        }

        private static T Panel<T>(string name, Transform parent) where T : TutorialPanel
        {
            RectTransform rect = Node(name, parent);
            Fill(rect);
            CanvasGroup group = rect.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            T panel = rect.gameObject.AddComponent<T>();
            Wire(panel, ("_group", group));
            rect.gameObject.SetActive(false);
            return panel;
        }

        private static TutorialCutsceneView Cutscene(Transform parent)
        {
            TutorialCutsceneView view = Panel<TutorialCutsceneView>("Cutscene", parent);
            Transform root = view.transform;

            RectTransform topBar = Plate("Top Bar", root, Color.black, false).rectTransform;
            Anchor(topBar, TopLeft, TopRight, Top, Vector2.zero, new Vector2(0f, 130f));
            RectTransform bottomBar = Plate("Bottom Bar", root, Color.black, false).rectTransform;
            Anchor(bottomBar, BottomLeft, BottomRight, Bottom, Vector2.zero, new Vector2(0f, 130f));

            Image chip = Plate("Chapter", root, Yellow, true);
            Put(chip.rectTransform, TopLeft, new Vector2(70f, -37f), new Vector2(270f, 56f));
            Fill(Label("Label", chip.transform, "TUTORIAL", _black, 32f, Ink).rectTransform);

            RectTransform skip = Key("Skip", root, "ENTER", "SKIP", 100f);
            Put(skip, TopRight, new Vector2(-50f, -44f), new Vector2(210f, 42f));

            RectTransform title = Band("Title Card", root, 300f, Yellow, out _);
            TMP_Text titleText = Label("Title", title, "TRAINING DAY", _black, 170f, Ink);
            Put(titleText.rectTransform, Middle, new Vector2(0f, 26f), new Vector2(1800f, 200f));
            TMP_Text subtitle = Label("Subtitle", title, "TUTORIAL · ROOKIE CAMP", _italic, 40f, Ink);
            subtitle.characterSpacing = 18f;
            Put(subtitle.rectTransform, Middle, new Vector2(0f, -90f), new Vector2(1600f, 60f));

            RectTransform dialogue = Node("Dialogue", root);
            Put(dialogue, Bottom, new Vector2(0f, 56f), new Vector2(1480f, 220f));
            Image box = Plate("Box", dialogue, new Color(Ink.r, Ink.g, Ink.b, .96f), true);
            Fill(box.rectTransform);
            Image edge = Plate("Edge", dialogue, Yellow, true);
            Anchor(edge.rectTransform, BottomLeft, BottomRight, Bottom, Vector2.zero, new Vector2(0f, 8f));
            Image nameTag = Plate("Speaker", dialogue, Yellow, true);
            Put(nameTag.rectTransform, TopLeft, new Vector2(80f, 34f), new Vector2(270f, 66f));
            TMP_Text speaker = Label("Label", nameTag.transform, "COACH", _black, 36f, Ink);
            Fill(speaker.rectTransform);
            TMP_Text line = Korean("Line", dialogue, "대사", 40f, Color.white, TextAlignmentOptions.TopLeft);
            Fill(line.rectTransform, 90f, 56f, 90f, 56f);
            RectTransform next = Key("Next", dialogue, "JAB", "NEXT", 80f);
            Put(next, BottomRight, new Vector2(-70f, 20f), new Vector2(190f, 42f));

            Wire(view, ("_topBar", topBar), ("_bottomBar", bottomBar), ("_titleCard", title),
                ("_title", titleText), ("_subtitle", subtitle), ("_dialogue", dialogue.gameObject),
                ("_speaker", speaker), ("_line", line), ("_nextHint", next.gameObject));
            return view;
        }

        private static TutorialBannerView Banner(Transform parent)
        {
            TutorialBannerView view = Panel<TutorialBannerView>("Banner", parent);
            RectTransform band = Band("Band", view.transform, 270f, Yellow, out Image plate);
            TMP_Text title = Label("Title", band, "ATTACK", _black, 180f, Ink);
            title.characterSpacing = 6f;
            Put(title.rectTransform, Middle, new Vector2(0f, 24f), new Vector2(1600f, 200f));
            TMP_Text subtitle = Korean("Subtitle", band, "타이밍에 맞춰 주먹을 꽂아라", 36f, Ink, TextAlignmentOptions.Center);
            Put(subtitle.rectTransform, Middle, new Vector2(0f, -88f), new Vector2(1400f, 54f));
            Wire(view, ("_band", band), ("_plate", plate), ("_title", title), ("_subtitle", subtitle));
            return view;
        }

        private static TutorialMoveCardView MoveCard(Transform parent)
        {
            TutorialMoveCardView view = Panel<TutorialMoveCardView>("Move Card", parent);
            Dim(view.transform);

            Image card = Plate("Card", view.transform, Yellow, false);
            Put(card.rectTransform, Middle, Vector2.zero, new Vector2(1640f, 880f));
            Transform body = card.transform;
            Image stripe = Plate("Stripe", body, Ink, false);
            Anchor(stripe.rectTransform, TopLeft, TopRight, Top, Vector2.zero, new Vector2(0f, 16f));

            Image category = Plate("Category", body, Ink, true);
            Put(category.rectTransform, TopLeft, new Vector2(72f, -50f), new Vector2(260f, 58f));
            TMP_Text categoryText = Label("Label", category.transform, "ATTACK", _black, 34f, Yellow);
            Fill(categoryText.rectTransform);

            TMP_Text index = Label("Index", body, "01 / 06", _black, 40f, Ink, TextAlignmentOptions.Right);
            Put(index.rectTransform, TopRight, new Vector2(-70f, -52f), new Vector2(300f, 56f));

            TMP_Text title = Label("Title", body, "JAB", _black, 140f, Ink, TextAlignmentOptions.Left);
            title.enableAutoSizing = true;
            title.fontSizeMin = 60f;
            title.fontSizeMax = 140f;
            Put(title.rectTransform, TopLeft, new Vector2(60f, -122f), new Vector2(570f, 165f));
            TMP_Text koreanName = Korean("Korean Name", body, "잽", 40f, Ink, TextAlignmentOptions.Left);
            Put(koreanName.rectTransform, TopLeft, new Vector2(70f, -284f), new Vector2(540f, 54f));

            Image howPlate = Plate("How To", body, Ink, false);
            Put(howPlate.rectTransform, TopLeft, new Vector2(60f, -360f), new Vector2(560f, 226f));
            TMP_Text howTo = Korean("Text", howPlate.transform, "설명", 32f, Color.white, TextAlignmentOptions.Left);
            Fill(howTo.rectTransform, 36f, 24f, 36f, 24f);

            Image tipTag = Plate("Tip Tag", body, Red, true);
            Put(tipTag.rectTransform, TopLeft, new Vector2(70f, -616f), new Vector2(100f, 40f));
            Fill(Label("Label", tipTag.transform, "TIP", _black, 24f, Color.white).rectTransform);
            TMP_Text tip = Korean("Tip", body, "팁", 29f, Ink, TextAlignmentOptions.TopLeft);
            Put(tip.rectTransform, TopLeft, new Vector2(66f, -670f), new Vector2(560f, 110f));

            RectTransform motion = Window("Motion", body, new Vector2(670f, -240f), new Vector2(440f, 520f), Color.white);
            PoseDemoFigure figure = Figure(motion);
            RectTransform cueWindow = Window("Cue", body, new Vector2(1140f, -240f), new Vector2(440f, 520f), Night);
            TutorialCuePreview cue = Cue(cueWindow);

            RectTransform footer = Footer(body, "START PRACTICE");
            Put(footer, Bottom, new Vector2(0f, 24f), new Vector2(520f, 62f));

            Wire(view, ("_card", card.rectTransform), ("_categoryPlate", category), ("_category", categoryText),
                ("_index", index), ("_title", title), ("_koreanName", koreanName), ("_howTo", howTo),
                ("_tip", tip), ("_figure", figure), ("_cue", cue));
            return view;
        }

        private static TutorialPracticeView Practice(Transform parent)
        {
            TutorialPracticeView view = Panel<TutorialPracticeView>("Practice", parent);
            Transform root = view.transform;

            Image header = Plate("Header", root, Ink, true);
            Put(header.rectTransform, TopLeft, new Vector2(60f, -40f), new Vector2(620f, 130f));
            TMP_Text tag = Label("Tag", header.transform, "PRACTICE", _bold, 26f, Yellow, TextAlignmentOptions.Left);
            tag.characterSpacing = 8f;
            Put(tag.rectTransform, TopLeft, new Vector2(46f, -10f), new Vector2(400f, 36f));
            TMP_Text title = Label("Title", header.transform, "JAB", _black, 68f, Color.white, TextAlignmentOptions.Left);
            Put(title.rectTransform, TopLeft, new Vector2(40f, -44f), new Vector2(560f, 80f));

            Image strip = Plate("Instruction", root, Yellow, true);
            Put(strip.rectTransform, TopLeft, new Vector2(40f, -182f), new Vector2(880f, 112f));
            TMP_Text instruction = Korean("Text", strip.transform, "설명", 27f, Ink, TextAlignmentOptions.Left);
            Fill(instruction.rectTransform, 44f, 10f, 40f, 10f);

            Image[] pips = new Image[5];
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i] = Plate($"Pip {i + 1}", root, Ink, true);
                Put(pips[i].rectTransform, Top, new Vector2(0f, -56f), new Vector2(92f, 44f));
            }

            TMP_Text progress = Outlined("Progress", root, "0 / 3", 48f, Color.white);
            Put(progress.rectTransform, Top, new Vector2(0f, -110f), new Vector2(300f, 64f));

            RectTransform motion = Window("Motion", root, Vector2.zero, new Vector2(300f, 340f), Color.white);
            Put(motion.parent as RectTransform, BottomLeft, new Vector2(60f, 60f), new Vector2(300f, 340f));
            PoseDemoFigure figure = Figure(motion);

            TMP_Text stamp = Outlined("Stamp", root, "NICE!", 180f, Yellow);
            Put(stamp.rectTransform, Middle, new Vector2(0f, -40f), new Vector2(1100f, 280f));

            Wire(view, ("_title", title), ("_instruction", instruction), ("_progress", progress),
                ("_stamp", stamp), ("_figure", figure));
            WireArray(view, "_pips", pips);
            return view;
        }

        private static TutorialPanel Rules(Transform parent)
        {
            TutorialPanel view = Panel<TutorialPanel>("Rules", parent);
            Dim(view.transform);

            Image card = Plate("Card", view.transform, Yellow, false);
            Put(card.rectTransform, Middle, Vector2.zero, new Vector2(1240f, 820f));
            Transform body = card.transform;

            TMP_Text title = Label("Title", body, "JUDGEMENT", _black, 116f, Ink, TextAlignmentOptions.Left);
            Put(title.rectTransform, TopLeft, new Vector2(70f, -40f), new Vector2(1000f, 140f));

            Row(body, -210f, "PERFECT", Yellow, "박자에 정확히 맞췄다", "+100");
            Row(body, -336f, "GOOD", Color.white, "살짝 빠르거나 늦었다", "+50");
            Row(body, -462f, "MISS", Pink, "펀치를 놓치면 -50, 피하지 못하면 -100", "MINUS");

            TMP_Text note = Korean("Note", body,
                "정확도는 PERFECT 100% · GOOD 50% · MISS 0%의 평균이다.\n노래가 끝나면 점수와 정확도로 등급이 매겨진다.",
                29f, Ink, TextAlignmentOptions.Left);
            Put(note.rectTransform, TopLeft, new Vector2(84f, -600f), new Vector2(1080f, 100f));

            RectTransform footer = Footer(body, "NEXT");
            Put(footer, Bottom, new Vector2(0f, 28f), new Vector2(360f, 62f));
            return view;
        }

        private static void Row(Transform parent, float y, string grade, Color tint, string description, string points)
        {
            Image plate = Plate(grade, parent, Ink, true);
            Put(plate.rectTransform, TopLeft, new Vector2(70f, y), new Vector2(1100f, 108f));
            TMP_Text name = Label("Grade", plate.transform, grade, _black, 60f, tint, TextAlignmentOptions.Left);
            Put(name.rectTransform, TopLeft, new Vector2(44f, -14f), new Vector2(340f, 80f));
            TMP_Text text = Korean("Text", plate.transform, description, 29f, Color.white, TextAlignmentOptions.Left);
            Put(text.rectTransform, TopLeft, new Vector2(370f, -28f), new Vector2(540f, 52f));
            TMP_Text score = Label("Points", plate.transform, points, _black, 56f, tint, TextAlignmentOptions.Right);
            Put(score.rectTransform, TopRight, new Vector2(-44f, -16f), new Vector2(190f, 76f));
        }

        private static TutorialClearView ClearScreen(Transform parent)
        {
            TutorialClearView view = Panel<TutorialClearView>("Clear", parent);
            Transform root = view.transform;
            Fill(Plate("Background", root, Yellow, false).rectTransform);

            TMP_Text title = Label("Title", root, "READY TO FIGHT", _black, 130f, Ink, TextAlignmentOptions.Left);
            Put(title.rectTransform, TopLeft, new Vector2(70f, -70f), new Vector2(1500f, 160f));

            Image tab = Plate("Tab", root, Ink, true);
            Anchor(tab.rectTransform, TopLeft, TopRight, Top, new Vector2(0f, -250f), new Vector2(-140f, 60f));
            TMP_Text tabText = Label("Label", tab.transform, "TRAINING CLEAR", _bold, 32f, Color.white,
                TextAlignmentOptions.Left);
            tabText.characterSpacing = 8f;
            Fill(tabText.rectTransform, 46f, 0f, 46f, 0f);

            RectTransform[] rows = new RectTransform[6];
            TMP_Text[] names = new TMP_Text[6];
            for (int i = 0; i < rows.Length; i++)
            {
                Image row = Plate($"Row {i + 1}", root, Ink, true);
                Vector2 cell = new((i / 3 == 0 ? -450f : 450f), 90f - i % 3 * 126f);
                Put(row.rectTransform, Middle, cell, new Vector2(840f, 100f));
                rows[i] = row.rectTransform;
                names[i] = Label("Name", row.transform, "JAB", _black, 52f, Color.white, TextAlignmentOptions.Left);
                Fill(names[i].rectTransform, 52f, 0f, 220f, 0f);
                TMP_Text done = Label("Done", row.transform, "CLEAR", _black, 38f, Yellow, TextAlignmentOptions.Right);
                Fill(done.rectTransform, 500f, 0f, 46f, 0f);
            }

            TMP_Text hint = Label("Hint", root, "PUNCH TO CONTINUE", _bold, 30f, Ink, TextAlignmentOptions.Right);
            hint.characterSpacing = 6f;
            Put(hint.rectTransform, BottomRight, new Vector2(-70f, 46f), new Vector2(800f, 50f));

            WireArray(view, "_rows", rows);
            WireArray(view, "_names", names);
            return view;
        }

        private static TutorialCuePreview Cue(RectTransform window)
        {
            TutorialCuePreview cue = window.gameObject.AddComponent<TutorialCuePreview>();

            Image region = Plate("Region", window, new Color(0f, 0f, 0f, .4f), false);
            Image meter = Plate("Meter", region.transform, new Color(1f, .36f, .32f, .6f), false);
            Fill(region.rectTransform);
            Fill(meter.rectTransform);

            ComicCueArrow arrow = Node("Arrow", window).gameObject.AddComponent<ComicCueArrow>();
            arrow.raycastTarget = false;
            Fill(arrow.rectTransform);

            ComicCueRing ring = Node("Ring", window).gameObject.AddComponent<ComicCueRing>();
            ring.raycastTarget = false;
            Put(ring.rectTransform, Middle, Vector2.zero, new Vector2(150f, 150f));
            ComicCueRing approach = Node("Approach", ring.transform).gameObject.AddComponent<ComicCueRing>();
            approach.raycastTarget = false;
            Fill(approach.rectTransform);

            Image ribbon = Plate("Ribbon", window, Ink, true);
            Put(ribbon.rectTransform, Top, new Vector2(0f, -18f), new Vector2(320f, 62f));
            TMP_Text label = Label("Label", ribbon.transform, "JAB", _black, 36f, Color.white);
            Fill(label.rectTransform);

            TMP_Text now = Outlined("Now", window, "NOW!", 72f, Yellow);
            Put(now.rectTransform, Bottom, new Vector2(0f, 14f), new Vector2(320f, 100f));

            Wire(cue, ("_targetRing", ring), ("_approachRing", approach), ("_arrow", arrow),
                ("_region", region), ("_meter", meter), ("_label", label), ("_nowStamp", now.gameObject));
            return cue;
        }

        private static PoseDemoFigure Figure(RectTransform window)
        {
            PoseDemoFigure figure = Node("Figure", window).gameObject.AddComponent<PoseDemoFigure>();
            figure.color = Ink;
            figure.raycastTarget = false;
            Fill(figure.rectTransform, 16f, 20f, 16f, 30f);
            return figure;
        }

        private static RectTransform Window(string name, Transform parent, Vector2 position, Vector2 size, Color inside)
        {
            Image frame = Plate(name, parent, Ink, false);
            Put(frame.rectTransform, TopLeft, position, size);
            Image view = Plate("View", frame.transform, inside, false);
            Fill(view.rectTransform, 8f, 8f, 8f, 8f);
            view.gameObject.AddComponent<RectMask2D>();

            Image chip = Plate("Chip", frame.transform, Ink, true);
            Put(chip.rectTransform, TopLeft, new Vector2(-8f, 36f), new Vector2(180f, 46f));
            Fill(Label("Label", chip.transform, name.ToUpperInvariant(), _black, 28f, Yellow).rectTransform);
            return view.rectTransform;
        }

        private static RectTransform Band(string name, Transform parent, float height, Color tint, out Image plate)
        {
            RectTransform band = Node(name, parent);
            Put(band, Middle, Vector2.zero, new Vector2(2300f, height));
            band.localEulerAngles = new Vector3(0f, 0f, 4f);
            Image under = Plate("Under", band, Ink, true);
            Fill(under.rectTransform, 0f, -34f, 0f, -34f);
            plate = Plate("Plate", band, tint, true);
            Fill(plate.rectTransform, 0f, -8f, 0f, -8f);
            return band;
        }

        private static RectTransform Footer(Transform parent, string action)
        {
            Image plate = Plate("Footer", parent, Ink, true);
            RectTransform key = Key("Key", plate.transform, "JAB", action, 80f);
            Put(key, Middle, Vector2.zero, new Vector2(100f + action.Length * 15f, 42f));
            return plate.rectTransform;
        }

        private static RectTransform Key(string name, Transform parent, string key, string action, float keyWidth)
        {
            RectTransform rect = Node(name, parent);
            Image cap = Plate("Cap", rect, Yellow, true);
            Put(cap.rectTransform, TopLeft, Vector2.zero, new Vector2(keyWidth, 42f));
            Fill(Label("Label", cap.transform, key, _black, 20f, Ink).rectTransform);
            TMP_Text text = Label("Action", rect, action, _bold, 28f, Color.white, TextAlignmentOptions.Left);
            Put(text.rectTransform, TopLeft, new Vector2(keyWidth + 20f, 0f), new Vector2(320f, 42f));
            return rect;
        }

        private static void Dim(Transform parent) =>
            Fill(Plate("Dim", parent, new Color(0f, 0f, 0f, .62f), false).rectTransform);

        private static RectTransform Node(string name, Transform parent)
        {
            GameObject go = new(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Image Plate(string name, Transform parent, Color tint, bool slant)
        {
            Image image = Node(name, parent).gameObject.AddComponent<Image>();
            image.color = tint;
            image.raycastTarget = false;
            if (slant) image.gameObject.AddComponent<UISlant>();
            return image;
        }

        private static TMP_Text Label(string name, Transform parent, string text, TMP_FontAsset font, float size,
            Color tint, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            TextMeshProUGUI label = Node(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = tint;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }

        private static TMP_Text Korean(string name, Transform parent, string text, float size, Color tint,
            TextAlignmentOptions alignment)
        {
            TMP_Text label = Label(name, parent, text, _korean, size, tint, alignment);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.lineSpacing = 12f;
            return label;
        }

        private static TMP_Text Outlined(string name, Transform parent, string text, float size, Color tint)
        {
            TMP_Text label = Label(name, parent, text, _black, size, tint);
            label.fontSharedMaterial = _thick;
            return label;
        }

        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position,
            Vector2 size)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Put(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size) =>
            Anchor(rect, anchor, anchor, anchor, position, size);

        private static void Fill(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f,
            float top = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void Wire(Object target, params (string field, Object value)[] links)
        {
            SerializedObject serialized = new(target);
            foreach ((string field, Object value) in links)
                serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireArray(Object target, string field, Object[] values)
        {
            SerializedObject serialized = new(target);
            SerializedProperty array = serialized.FindProperty(field);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        private static TMP_FontAsset KoreanFont()
        {
            TMP_FontAsset font = Load<TMP_FontAsset>(KoreanPath);
            if (font) return font;

            font = TMP_FontAsset.CreateFontAsset(Load<Font>(KoreanSource), 72, 8, GlyphRenderMode.SDFAA,
                1024, 1024, AtlasPopulationMode.Dynamic);
            font.name = Path.GetFileNameWithoutExtension(KoreanPath);
            AssetDatabase.CreateAsset(font, KoreanPath);
            font.material.name = font.name + " Material";
            font.atlasTexture.name = font.name + " Atlas";
            AssetDatabase.AddObjectToAsset(font.material, font);
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);

            SerializedObject serialized = new(font);
            serialized.FindProperty("m_ClearDynamicDataOnBuild").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return font;
        }

        private static TutorialMoveSO[] Moves()
        {
            Color orange = new(1f, .55f, .2f);
            Color cyan = new(.3f, .85f, 1f);
            Color danger = new(1f, .36f, .32f);
            Directory.CreateDirectory(Root + "/Data");
            AssetDatabase.Refresh();
            return new[]
            {
                Move("Jab", PoseAction.LeftPunch, MoveCategory.Attack, "JAB", "잽",
                    "가드를 올린 채 주먹을\n카메라 쪽으로 곧게\n뻗었다가 바로 당긴다.",
                    "바깥 원이 가운데 링에 겹치는 순간 뻗는다.\n손은 어느 쪽이든 좋다.",
                    MoveCue.Ring, Color.white, Vector2.zero, Vector2.one),
                Move("Hook", PoseAction.LeftHook, MoveCategory.Attack, "HOOK", "훅",
                    "팔꿈치를 어깨 높이로\n들고 옆에서 안쪽으로\n크게 휘두른다.",
                    "주황 화살표가 과녁에 닿는 순간!\n손은 어느 쪽이든 좋다.",
                    MoveCue.Arrow, orange, new Vector2(.14f, .5f), new Vector2(.8f, .5f)),
                Move("Uppercut", PoseAction.LeftUppercut, MoveCategory.Attack, "UPPERCUT", "어퍼컷",
                    "주먹을 가슴 아래로\n내렸다가 턱을\n올려치듯 위로 뻗는다.",
                    "하늘색 화살표가 아래에서 올라온다.\n닿는 순간 올려친다.",
                    MoveCue.Arrow, cyan, new Vector2(.4f, .2f), new Vector2(.4f, .76f)),
                Move("Duck", PoseAction.Duck, MoveCategory.Defense, "DUCK", "더킹",
                    "가드를 유지한 채\n무릎을 굽혀\n머리를 아래로 뺀다.",
                    "화면 위쪽이 빨갛게 차오르면,\n다 차는 순간 앉는다.",
                    MoveCue.Region, danger, new Vector2(0f, .55f), Vector2.one),
                Move("SlipLeft", PoseAction.LeftSlip, MoveCategory.Defense, "SLIP LEFT", "왼쪽 슬립",
                    "상체를 왼쪽으로 기울여\n날아오는 주먹을\n흘려보낸다.",
                    "오른쪽이 빨갛게 차오르면 왼쪽으로!\n방향이 틀리면 맞는다.",
                    MoveCue.Region, danger, new Vector2(.56f, 0f), Vector2.one),
                Move("SlipRight", PoseAction.RightSlip, MoveCategory.Defense, "SLIP RIGHT", "오른쪽 슬립",
                    "상체를 오른쪽으로 기울여\n날아오는 주먹을\n흘려보낸다.",
                    "왼쪽이 빨갛게 차오르면 오른쪽으로!\n방향이 틀리면 맞는다.",
                    MoveCue.Region, danger, Vector2.zero, new Vector2(.44f, 1f))
            };
        }

        private static TutorialMoveSO Move(string file, PoseAction pose, MoveCategory category, string title,
            string koreanName, string howTo, string tip, MoveCue cue, Color cueColor, Vector2 cueFrom, Vector2 cueTo)
        {
            string path = $"{Root}/Data/Move_{file}.asset";
            TutorialMoveSO move = Load<TutorialMoveSO>(path);
            if (move) return move;

            move = ScriptableObject.CreateInstance<TutorialMoveSO>();
            SerializedObject serialized = new(move);
            SerializedProperty Field(string name) => serialized.FindProperty($"<{name}>k__BackingField");
            Field("pose").intValue = (int)pose;
            Field("category").intValue = (int)category;
            Field("title").stringValue = title;
            Field("koreanName").stringValue = koreanName;
            Field("howTo").stringValue = howTo;
            Field("tip").stringValue = tip;
            Field("cue").intValue = (int)cue;
            Field("cueColor").colorValue = cueColor;
            Field("cueFrom").vector2Value = cueFrom;
            Field("cueTo").vector2Value = cueTo;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(move, path);
            return move;
        }
    }
}
