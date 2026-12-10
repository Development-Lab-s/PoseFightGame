using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

// Contact sheet: dissolve textures drawn as the shader would at a given cut (0 = fully visible).
public static class ComicPreview
{
    public static void Run(string dir, string outFile, string[] names, float cut)
    {
        const int Cell = 340, Cols = 6;
        int rows = (names.Length + Cols - 1) / Cols;
        var sheet = new Bitmap(Cell * Cols, Cell * rows, PixelFormat.Format32bppArgb);
        for (int y = 0; y < sheet.Height; y++)
            for (int x = 0; x < sheet.Width; x++)
            {
                bool dark = ((x / Cell) + (y / Cell)) % 2 == 0;
                sheet.SetPixel(x, y, dark ? Color.FromArgb(52, 150, 160) : Color.FromArgb(150, 140, 128));
            }
        for (int n = 0; n < names.Length; n++)
        {
            string name = names[n];
            bool plain = name == "sparkle" || name == "ray" || name == "stamp_box" || name == "star";
            using (var src = new Bitmap(Path.Combine(dir, name + ".png")))
            {
                float scale = Math.Min((Cell - 20f) / src.Width, (Cell - 20f) / src.Height);
                int w = (int)(src.Width * scale), h = (int)(src.Height * scale);
                int ox = (n % Cols) * Cell + (Cell - w) / 2, oy = (n / Cols) * Cell + (Cell - h) / 2;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Color c = src.GetPixel(Math.Min((int)(x / scale), src.Width - 1), Math.Min((int)(y / scale), src.Height - 1));
                        float a = c.A / 255f;
                        if (!plain) { float t = (a - cut) / .06f; t = t < 0 ? 0 : t > 1 ? 1 : t; a = t * t * (3 - 2 * t); }
                        if (a <= 0) continue;
                        Color b = sheet.GetPixel(ox + x, oy + y);
                        sheet.SetPixel(ox + x, oy + y, Color.FromArgb(
                            (int)(b.R + (c.R - b.R) * a), (int)(b.G + (c.G - b.G) * a), (int)(b.B + (c.B - b.B) * a)));
                    }
            }
        }
        sheet.Save(outFile, ImageFormat.Png);
        sheet.Dispose();
    }
}

