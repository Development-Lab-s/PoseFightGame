using TMPro;
using UnityEngine;

namespace _00_WorkFolder.SUH.BroadcastHUD.Scripts
{
    public static class OsFont
    {
        private const string Family = "Malgun Gothic";
        private const string Style = "Bold";
        private const int SamplingSize = 90;
        private const string Digits = "0123456789:R- ";

        public static TMP_FontAsset Create()
        {
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(Family, Style, SamplingSize);
            if (font == null) return null;
            font.name = $"{Family} {Style}";
            font.hideFlags = HideFlags.DontSave;
            font.TryAddCharacters(Digits);
            return font;
        }

        public static void Apply(TMP_FontAsset font, Component root)
        {
            if (font == null) return;
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                font.TryAddCharacters(text.text);
                text.font = font;
            }
        }

        public static void Release(TMP_FontAsset font)
        {
            if (font == null) return;
            foreach (Texture2D atlas in font.atlasTextures) Object.Destroy(atlas);
            Object.Destroy(font.material);
            Object.Destroy(font);
        }
    }
}
