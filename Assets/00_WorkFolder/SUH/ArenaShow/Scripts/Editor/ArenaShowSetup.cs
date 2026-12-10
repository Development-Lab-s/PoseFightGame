using System.IO;
using _00_WorkFolder.SUH.ArenaFX.Scripts;
using _00_WorkFolder.SUH.ArenaFX.Scripts.Data;
using _00_WorkFolder.SUH.ArenaShow.Scripts;
using _00_WorkFolder.SUH.ArenaShow.Scripts.Data;
using _00_WorkFolder.SUH.BroadcastHUD.Scripts;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace PoseFight.ArenaShow.EditorTools
{
    public static class ArenaShowSetup
    {
        private const string SoDir = "Assets/00_WorkFolder/SUH/_SO";
        private const string ShowRoot = "Assets/00_WorkFolder/SUH/ArenaShow";
        private const string PrefabDir = ShowRoot + "/Prefabs";
        private const string OverlayPrefab = PrefabDir + "/ShowOverlay.prefab";
        private const string RingTexture = ShowRoot + "/Textures/UI_SkipRing.png";
        private const string FlashTexture = ShowRoot + "/Textures/ScreenFlash.png";
        private const string RoundedTexture = "Assets/00_WorkFolder/SUH/BroadcastHUD/Textures/UI_RoundedRect.png";
        private const string FxMaterials = "Assets/00_WorkFolder/SUH/ArenaFX/Materials";
        private const string SkipText = "길게 눌러 건너뛰기";
        private const float BarHeight = 58f;
        private const float SkipRingSize = 44f;

        private static readonly Color BarTop = Rgb(52, 55, 54, .94f);
        private static readonly Color BarBottom = Rgb(27, 30, 29, .94f);
        private static readonly Color Highlight = Rgb(92, 97, 99, .85f);
        private static readonly Color SeparatorColor = Rgb(128, 130, 130);
        private static readonly Color BoxTop = Rgb(176, 178, 178);
        private static readonly Color BoxBottom = Rgb(138, 140, 140);
        private static readonly Color BoxText = Rgb(34, 36, 36);
        private static readonly Color TextColor = Rgb(246, 246, 246);
        private static readonly Color PlayerLed = new(.35f, .6f, 1f);
        private static readonly Color BossLed = new(1f, .2f, .14f);

        [MenuItem("PoseFight/Arena Show/Setup Data + Overlay (keeps shot markers)")]
        public static void Run()
        {
            ShowAssets assets = CreateAssets();
            GameObject overlay = BuildOverlayPrefab();
            WireScene(assets, overlay);
            AssetDatabase.SaveAssets();
            Debug.Log("[ArenaShowSetup] 완료. 씬을 저장하세요.");
        }

        private struct ShowAssets
        {
            public ShowDirectorSO director;
            public CrowdFlashSO flash;
            public WalkoutReactionSO reaction;
            public WalkoutGateSO gate;
            public SweepLightsSO sweep;
            public WallSpotRigSO wallSpot;
        }

        private static ShowAssets CreateAssets()
        {
            EnsureFolder(SoDir);
            ShowAssets assets = new()
            {
                director = LoadOrCreate<ShowDirectorSO>("ShowDirector"),
                flash = LoadOrCreate<CrowdFlashSO>("CrowdFlash"),
                reaction = LoadOrCreate<WalkoutReactionSO>("WalkoutReaction"),
                gate = LoadOrCreate<WalkoutGateSO>("WalkoutGate"),
                sweep = LoadOrCreate<SweepLightsSO>("SweepLights"),
                wallSpot = LoadOrCreate<WallSpotRigSO>("WallSpotRig")
            };

            SetBacking(assets.flash, "flashMaterial", AssetDatabase.LoadAssetAtPath<Material>(ShowRoot + "/Materials/CameraFlash.mat"));
            SetBacking(assets.sweep, "beamMaterial", FxMaterial("LightBeam"));
            SetBacking(assets.sweep, "starFlareMaterial", FxMaterial("LightFlare_Star_Blue"));
            SetBacking(assets.sweep, "streakFlareMaterial", FxMaterial("LightFlare_Streak_Blue"));
            SetBacking(assets.wallSpot, "beamMaterial", FxMaterial("LightBeam"));
            SetBacking(assets.wallSpot, "starFlareMaterial", FxMaterial("LightFlare_Star"));
            SetBacking(assets.wallSpot, "streakFlareMaterial", FxMaterial("LightFlare_Streak"));
            return assets;
        }

        private static GameObject BuildOverlayPrefab()
        {
            EnsureFolder(PrefabDir);
            Sprite ring = RingSprite();
            Sprite rounded = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedTexture);
            Sprite flash = AssetDatabase.LoadAssetAtPath<Sprite>(FlashTexture);

            GameObject root = new("ShowOverlay", typeof(RectTransform));
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            canvas.enabled = false;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;
            Transform parent = root.transform;

            Image flashWhite = NewImage("FlashWhite", parent, null, new Color(1f, 1f, 1f, 0f));
            Stretch(flashWhite.rectTransform);
            flashWhite.gameObject.SetActive(false);
            Image flashImage = NewImage("FlashImage", parent, flash, new Color(1f, 1f, 1f, 0f));
            Place(flashImage.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(3000f, 1500f));
            flashImage.gameObject.SetActive(false);

            RectTransform top = NewImage("LetterboxTop", parent, null, Color.black).rectTransform;
            top.anchorMin = new Vector2(0f, 1f);
            top.anchorMax = Vector2.one;
            top.pivot = new Vector2(.5f, 1f);
            top.sizeDelta = Vector2.zero;
            RectTransform bottom = NewImage("LetterboxBottom", parent, null, Color.black).rectTransform;
            bottom.anchorMin = Vector2.zero;
            bottom.anchorMax = new Vector2(1f, 0f);
            bottom.pivot = new Vector2(.5f, 0f);
            bottom.sizeDelta = Vector2.zero;

            LowerThirdView lowerThird = BuildLowerThird(parent, rounded);

            Image fade = NewImage("Fade", parent, null, new Color(0f, 0f, 0f, 0f));
            Stretch(fade.rectTransform);

            GameObject hint = new("SkipHint", typeof(RectTransform));
            hint.transform.SetParent(parent, false);
            Place((RectTransform)hint.transform, new Vector2(1f, 0f), new Vector2(-56f, 30f), new Vector2(600f, SkipRingSize));
            CanvasGroup hintGroup = hint.AddComponent<CanvasGroup>();
            hintGroup.alpha = 0f;
            hintGroup.blocksRaycasts = false;
            hintGroup.interactable = false;

            RectTransform ringRect = new GameObject("Ring", typeof(RectTransform)).GetComponent<RectTransform>();
            ringRect.SetParent(hint.transform, false);
            Place(ringRect, new Vector2(1f, .5f), Vector2.zero, Vector2.one * SkipRingSize);
            Stretch(NewImage("Track", ringRect, ring, new Color(1f, 1f, 1f, .28f)).rectTransform);
            Image fill = NewImage("Fill", ringRect, ring, TextColor);
            Stretch(fill.rectTransform);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = true;
            fill.fillAmount = 0f;

            TMP_Text skipLabel = NewText("Label", hint.transform, SkipText, 20f, TextColor, TextAlignmentOptions.MidlineRight);
            Place(skipLabel.rectTransform, new Vector2(1f, .5f), new Vector2(-SkipRingSize - 14f, 0f), new Vector2(600f - SkipRingSize - 14f, SkipRingSize));

            ShowOverlay overlay = root.AddComponent<ShowOverlay>();
            SerializedObject fields = new(overlay);
            fields.FindProperty("letterboxTop").objectReferenceValue = top;
            fields.FindProperty("letterboxBottom").objectReferenceValue = bottom;
            fields.FindProperty("fade").objectReferenceValue = fade;
            fields.FindProperty("flashWhite").objectReferenceValue = flashWhite;
            fields.FindProperty("flashImage").objectReferenceValue = flashImage;
            fields.FindProperty("lowerThird").objectReferenceValue = lowerThird;
            fields.FindProperty("skipHint").objectReferenceValue = hintGroup;
            fields.FindProperty("skipRing").objectReferenceValue = ringRect;
            fields.FindProperty("skipFill").objectReferenceValue = fill;
            fields.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, OverlayPrefab);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static LowerThirdView BuildLowerThird(Transform parent, Sprite rounded)
        {
            GameObject lowerThird = new("LowerThird", typeof(RectTransform));
            lowerThird.transform.SetParent(parent, false);
            Place((RectTransform)lowerThird.transform, Vector2.zero, new Vector2(96f, 162f), new Vector2(260f, 98f));
            lowerThird.AddComponent<CanvasGroup>().alpha = 0f;
            lowerThird.AddComponent<RectMask2D>();

            Image tab = RoundedImage("SubtitleTab", lowerThird.transform, rounded, BarTop, BarBottom);
            RectTransform tabRect = tab.rectTransform;
            tabRect.anchorMin = tabRect.anchorMax = tabRect.pivot = new Vector2(0f, 1f);
            tab.gameObject.AddComponent<CanvasGroup>();
            AddHighlight(tabRect);
            TMP_Text subtitle = NewText("SubtitleText", tabRect, string.Empty, 21f, TextColor, TextAlignmentOptions.Center);
            Stretch(subtitle.rectTransform);

            Image bar = RoundedImage("Bar", lowerThird.transform, rounded, BarTop, BarBottom);
            RectTransform barRect = bar.rectTransform;
            barRect.anchorMin = barRect.anchorMax = barRect.pivot = new Vector2(0f, 1f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = new Vector2(260f, BarHeight);
            AddHighlight(barRect);

            Image corner = NewImage("Corner", barRect, null, Color.white);
            Place(corner.rectTransform, new Vector2(0f, .5f), new Vector2(12f, 0f), new Vector2(14f, 40f));
            UIVerticalGradient cornerGradient = AddGradient(corner, Color.white, Color.white);

            TMP_Text title = NewText("Name", barRect, string.Empty, 38f, TextColor, TextAlignmentOptions.MidlineLeft);
            Place(title.rectTransform, new Vector2(0f, .5f), new Vector2(40f, 1f), new Vector2(300f, BarHeight));

            Image separator = NewImage("Separator", barRect, null, SeparatorColor);
            Place(separator.rectTransform, new Vector2(1f, .5f), Vector2.zero, new Vector2(3f, 25f));

            Image box = RoundedImage("LabelBox", barRect, rounded, BoxTop, BoxBottom);
            Place(box.rectTransform, new Vector2(1f, .5f), new Vector2(-12f, 0f), new Vector2(60f, 30f));
            TMP_Text label = NewText("Label", box.rectTransform, string.Empty, 20f, BoxText, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);

            LowerThirdView view = lowerThird.AddComponent<LowerThirdView>();
            SerializedObject fields = new(view);
            fields.FindProperty("bar").objectReferenceValue = barRect;
            fields.FindProperty("tab").objectReferenceValue = tabRect;
            fields.FindProperty("labelBox").objectReferenceValue = box.rectTransform;
            fields.FindProperty("separator").objectReferenceValue = separator.rectTransform;
            fields.FindProperty("corner").objectReferenceValue = cornerGradient;
            fields.FindProperty("nameText").objectReferenceValue = title;
            fields.FindProperty("labelText").objectReferenceValue = label;
            fields.FindProperty("subtitleText").objectReferenceValue = subtitle;
            fields.ApplyModifiedPropertiesWithoutUndo();

            lowerThird.SetActive(false);
            return view;
        }

        private static void WireScene(ShowAssets assets, GameObject overlayPrefab)
        {
            ArenaShowDirector director = Object.FindFirstObjectByType<ArenaShowDirector>(FindObjectsInactive.Include);
            if (director == null)
            {
                Debug.LogWarning("[ArenaShowSetup] 씬에 ArenaShowDirector 없음. 에셋만 만들었습니다.");
                return;
            }

            SetData(director, assets.director);
            foreach (CrowdCameraFlashes flashes in Find<CrowdCameraFlashes>()) SetData(flashes, assets.flash);
            foreach (CrowdWalkoutReaction reaction in Find<CrowdWalkoutReaction>()) SetData(reaction, assets.reaction);
            foreach (CrowdSweepLights sweep in Find<CrowdSweepLights>()) SetData(sweep, assets.sweep);
            foreach (WallSpotRig rig in Find<WallSpotRig>()) SetData(rig, assets.wallSpot);
            foreach (WalkoutGate gate in Find<WalkoutGate>())
            {
                SerializedObject gateFields = new(gate);
                gateFields.FindProperty("data").objectReferenceValue = assets.gate;
                gateFields.FindProperty("ledColor").colorValue = gate.name.Contains("Boss") ? BossLed : PlayerLed;
                gateFields.ApplyModifiedProperties();
            }

            SerializedObject fields = new(director);
            ReplaceOverlay(fields.FindProperty("overlay"), director.transform, overlayPrefab);
            fields.FindProperty("onShowFinished.m_PersistentCalls.m_Calls").arraySize = 0;
            fields.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(director.gameObject.scene);
        }

        private static void ReplaceOverlay(SerializedProperty slot, Transform fallbackParent, GameObject prefab)
        {
            ShowOverlay current = slot.objectReferenceValue as ShowOverlay;
            if (current != null && PrefabUtility.GetCorrespondingObjectFromSource(current.gameObject) == prefab) return;

            Transform parent = current != null ? current.transform.parent : fallbackParent;
            int index = current != null ? current.transform.GetSiblingIndex() : parent.childCount;
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(instance, "Replace Overlay");
            instance.name = "Overlay";
            instance.transform.SetSiblingIndex(index);
            if (current != null) Undo.DestroyObjectImmediate(current.gameObject);
            slot.objectReferenceValue = instance.GetComponent<ShowOverlay>();
        }

        private static Sprite RingSprite()
        {
            if (!File.Exists(RingTexture))
            {
                const int size = 128;
                const float outer = 62f;
                const float thickness = 9f;
                Texture2D texture = new(size, size, TextureFormat.RGBA32, false);
                Vector2 center = Vector2.one * (size * .5f);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float distance = Vector2.Distance(new Vector2(x + .5f, y + .5f), center);
                        float alpha = Mathf.Clamp01(outer - distance + .5f) * Mathf.Clamp01(distance - (outer - thickness) + .5f);
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }

                File.WriteAllBytes(RingTexture, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(RingTexture);
            }

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(RingTexture);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(RingTexture);
        }

        private static T LoadOrCreate<T>(string name) where T : ScriptableObject
        {
            string path = $"{SoDir}/{name}.asset";
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void SetBacking(ScriptableObject asset, string property, Object value)
        {
            SerializedObject fields = new(asset);
            fields.FindProperty($"<{property}>k__BackingField").objectReferenceValue = value;
            fields.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void SetData(Object target, Object asset)
        {
            SerializedObject fields = new(target);
            fields.FindProperty("data").objectReferenceValue = asset;
            fields.ApplyModifiedProperties();
        }

        private static T[] Find<T>() where T : Object =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        private static Material FxMaterial(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{FxMaterials}/{name}.mat");

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            AssetDatabase.CreateFolder(Path.GetDirectoryName(path)!.Replace('\\', '/'), Path.GetFileName(path));
        }

        private static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject node = new(name, typeof(RectTransform));
            node.transform.SetParent(parent, false);
            Image image = node.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Image RoundedImage(string name, Transform parent, Sprite sprite, Color top, Color bottom)
        {
            Image image = NewImage(name, parent, sprite, Color.white);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2f;
            AddGradient(image, top, bottom);
            return image;
        }

        private static UIVerticalGradient AddGradient(Graphic graphic, Color top, Color bottom)
        {
            UIVerticalGradient gradient = graphic.gameObject.AddComponent<UIVerticalGradient>();
            SerializedObject fields = new(gradient);
            fields.FindProperty("top").colorValue = top;
            fields.FindProperty("bottom").colorValue = bottom;
            fields.ApplyModifiedPropertiesWithoutUndo();
            return gradient;
        }

        private static void AddHighlight(RectTransform parent)
        {
            RectTransform line = NewImage("TopHighlight", parent, null, Highlight).rectTransform;
            line.anchorMin = new Vector2(0f, 1f);
            line.anchorMax = Vector2.one;
            line.offsetMin = new Vector2(4f, -1f);
            line.offsetMax = new Vector2(-4f, 0f);
        }

        private static TMP_Text NewText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions alignment)
        {
            GameObject node = new(name, typeof(RectTransform));
            node.transform.SetParent(parent, false);
            TextMeshProUGUI label = node.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static Color Rgb(int r, int g, int b, float a = 1f) => new(r / 255f, g / 255f, b / 255f, a);
    }
}
