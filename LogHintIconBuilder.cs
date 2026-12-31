using UnityEngine;

namespace LogHint
{
    internal static class LogHintIconBuilder
    {
        private const int Size = 64;
        private const int X0 = 12;
        private const int Y0 = 8;
        private const int X1 = 51;
        private const int Y1 = 55;
        private const int Cut = 12;
        private const int BorderW = 3;

        private static Texture2D sTexture;
        private static Sprite sSprite;

        internal static Sprite GetDataDriveSprite() => sSprite != null ? sSprite : (sSprite = BuildSprite());

        private static Sprite BuildSprite()
        {
            sTexture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "LogHint_DataDriveIcon",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var colBg = new Color32(14, 24, 38, 235);
            var colCyan = new Color32(56, 224, 240, 255);
            var colGold = new Color32(227, 191, 56, 255);
            var pixels = new Color32[Size * Size];

            // Document body with crisp top-right chamfer and inner L-shaped dog-ear crease (V2: Crisp Dog-Ear).
            const int fx = X1 - Cut;
            const int fy = Y1 - Cut;
            for (int y = Y0; y <= Y1; y++)
            {
                for (int x = X0; x <= X1; x++)
                {
                    if (!IsInside(x, y))
                    {
                        continue;
                    }

                    bool crease = x >= fx && y >= fy && (x < fx + BorderW || y < fy + BorderW);
                    pixels[y * Size + x] = (crease || !IsInterior(x, y)) ? colCyan : colBg;
                }
            }

            // Interior accent bar and horizontal data-log lines, clipped strictly inside interior.
            FillRectClipped(pixels, 18, 44, 33, 47, colGold);
            FillRectClipped(pixels, 18, 34, 44, 36, colCyan);
            FillRectClipped(pixels, 18, 25, 44, 27, colCyan);
            FillRectClipped(pixels, 18, 16, 36, 18, colCyan);

            sTexture.SetPixels32(pixels);
            sTexture.Apply(false, true);

            var sprite = Sprite.Create(sTexture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "LogHint_DataDriveSprite";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        internal static void Dispose()
        {
            if (sSprite != null)
            {
                Object.Destroy(sSprite);
                sSprite = null;
            }

            if (sTexture != null)
            {
                Object.Destroy(sTexture);
                sTexture = null;
            }
        }

        private static bool IsInside(int x, int y) =>
            x >= X0 && x <= X1 && y >= Y0 && y <= Y1 && (X1 - x) + (Y1 - y) >= Cut;

        private static bool IsInterior(int x, int y) =>
            x >= X0 + BorderW && x <= X1 - BorderW && y >= Y0 + BorderW && y <= Y1 - BorderW &&
            (X1 - x) + (Y1 - y) >= Cut + BorderW;

        private static void FillRectClipped(Color32[] pixels, int xMin, int yMin, int xMax, int yMax, Color32 color)
        {
            for (int y = yMin; y <= yMax; y++)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    if (IsInterior(x, y))
                    {
                        pixels[y * Size + x] = color;
                    }
                }
            }
        }
    }
}
