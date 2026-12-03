using UnityEngine;

/// <summary>Sprite/texture vẽ bằng code cho hiệu ứng môi trường (hạt sáng, ngọn đuốc, thảm đền, mũi tên chỉ đường).</summary>
public static class AtmosphereSprites
{
    private static Texture2D softCircle;
    private static Sprite softCircleSprite;
    private static Sprite flameSprite;
    private static Sprite brazierSprite;
    private static Sprite leafSprite;
    private static Sprite compassArrowSprite;
    private static Sprite edgeVignetteSprite;
    private static Sprite beamSprite;
    private static Sprite ringSprite;

    public static Texture2D SoftCircleTexture
    {
        get
        {
            if (softCircle != null) return softCircle;
            const int size = 64;
            softCircle = NewTexture(size, size, FilterMode.Bilinear);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Clamp01(Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half);
                    float a = Mathf.Pow(1f - d, 2.2f);
                    softCircle.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            softCircle.Apply();
            return softCircle;
        }
    }

    public static Sprite SoftCircle
    {
        get
        {
            if (softCircleSprite == null)
                softCircleSprite = Sprite.Create(SoftCircleTexture, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f);
            return softCircleSprite;
        }
    }

    public static Sprite Flame
    {
        get
        {
            if (flameSprite != null) return flameSprite;
            const int w = 8, h = 12;
            Texture2D tex = NewTexture(w, h, FilterMode.Point);
            Color clear = new Color(0, 0, 0, 0);
            Color outer = new Color(1f, 0.45f, 0.1f, 1f);
            Color mid = new Color(1f, 0.75f, 0.2f, 1f);
            Color core = new Color(1f, 0.97f, 0.75f, 1f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - 3.5f) / 3.5f;
                    float ny = y / (float)(h - 1);
                    // Hình giọt lửa: đáy tròn, đỉnh nhọn.
                    float width = ny < 0.35f ? Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((0.35f - ny) / 0.35f, 2f))) : 1f - (ny - 0.35f) / 0.65f;
                    float ax = Mathf.Abs(nx);
                    Color c = clear;
                    if (ax <= width) c = outer;
                    if (ax <= width * 0.6f && ny < 0.8f) c = mid;
                    if (ax <= width * 0.3f && ny < 0.5f) c = core;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            flameSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 16f);
            return flameSprite;
        }
    }

    public static Sprite Brazier
    {
        get
        {
            if (brazierSprite != null) return brazierSprite;
            const int w = 10, h = 14;
            Texture2D tex = NewTexture(w, h, FilterMode.Point);
            Color clear = new Color(0, 0, 0, 0);
            Color dark = new Color(0.16f, 0.13f, 0.14f, 1f);
            Color iron = new Color(0.33f, 0.29f, 0.3f, 1f);
            Color rim = new Color(0.62f, 0.5f, 0.32f, 1f);
            Color coal = new Color(0.95f, 0.38f, 0.12f, 1f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);
            // Chân đế
            for (int x = 2; x <= 7; x++) { tex.SetPixel(x, 0, dark); tex.SetPixel(x, 1, iron); }
            for (int y = 2; y <= 8; y++) { tex.SetPixel(4, y, iron); tex.SetPixel(5, y, dark); }
            // Chậu lửa
            for (int x = 1; x <= 8; x++) { tex.SetPixel(x, 9, dark); tex.SetPixel(x, 10, iron); }
            for (int x = 0; x <= 9; x++) tex.SetPixel(x, 11, rim);
            for (int x = 1; x <= 8; x++) tex.SetPixel(x, 12, coal);
            tex.Apply();
            brazierSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 16f);
            return brazierSprite;
        }
    }

    public static Sprite Leaf
    {
        get
        {
            if (leafSprite != null) return leafSprite;
            const int w = 6, h = 4;
            Texture2D tex = NewTexture(w, h, FilterMode.Point);
            string[] rows = { "..##..", ".####.", "######", ".##..." };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, h - 1 - y, rows[y][x] == '#' ? Color.white : new Color(1, 1, 1, 0));
            tex.Apply();
            leafSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return leafSprite;
        }
    }

    public static Sprite CompassArrow
    {
        get
        {
            if (compassArrowSprite != null) return compassArrowSprite;
            const int size = 32;
            Texture2D tex = NewTexture(size, size, FilterMode.Bilinear);
            Vector2 tip = new Vector2(30f, 16f);
            Vector2 left = new Vector2(4f, 29f);
            Vector2 right = new Vector2(4f, 3f);
            Vector2 notch = new Vector2(11f, 16f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    bool inside = InTriangle(p, tip, left, notch) || InTriangle(p, tip, notch, right);
                    bool inner = InTriangle(p, tip - new Vector2(4f, 0f), left + new Vector2(5f, -4f), notch + new Vector2(1.5f, 0f))
                              || InTriangle(p, tip - new Vector2(4f, 0f), notch + new Vector2(1.5f, 0f), right + new Vector2(5f, 4f));
                    Color c = new Color(0, 0, 0, 0);
                    if (inside) c = new Color(0.25f, 0.13f, 0.03f, 1f);
                    if (inner) c = Color.white;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            compassArrowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            return compassArrowSprite;
        }
    }

    /// <summary>Viền mờ quanh mép màn hình (trắng, alpha tăng dần ra ngoài) — tô màu đỏ để báo nguy hiểm.</summary>
    public static Sprite EdgeVignette
    {
        get
        {
            if (edgeVignetteSprite != null) return edgeVignetteSprite;
            const int size = 128;
            Texture2D tex = NewTexture(size, size, FilterMode.Bilinear);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half) / half;
                    float dy = Mathf.Abs(y - half) / half;
                    float d = Mathf.Max(Mathf.Pow(dx, 2.5f), Mathf.Pow(dy, 2.5f)) * 0.6f + Mathf.Sqrt(dx * dx + dy * dy) * 0.4f;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 1f, d));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            edgeVignetteSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return edgeVignetteSprite;
        }
    }

    /// <summary>Cột sáng dọc (đậm ở chân, mờ dần lên trên) cho mảnh chìa khóa.</summary>
    public static Sprite LightBeam
    {
        get
        {
            if (beamSprite != null) return beamSprite;
            const int w = 32, h = 128;
            Texture2D tex = NewTexture(w, h, FilterMode.Bilinear);
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float vertical = Mathf.Pow(1f - v, 1.6f) * Mathf.SmoothStep(0f, 1f, v / 0.06f);
                for (int x = 0; x < w; x++)
                {
                    float u = Mathf.Abs(x - (w - 1) * 0.5f) / ((w - 1) * 0.5f);
                    float horizontal = Mathf.Pow(1f - u, 1.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, vertical * horizontal));
                }
            }
            tex.Apply();
            beamSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 16f);
            return beamSprite;
        }
    }

    /// <summary>Vòng tròn rune (vành sáng có khấc) cho cổng dịch chuyển.</summary>
    public static Sprite RuneRing
    {
        get
        {
            if (ringSprite != null) return ringSprite;
            const int size = 64;
            Texture2D tex = NewTexture(size, size, FilterMode.Bilinear);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half, dy = y - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / half;
                    float angle = Mathf.Atan2(dy, dx);
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.86f) / 0.07f);
                    float inner = Mathf.Clamp01(1f - Mathf.Abs(r - 0.66f) / 0.035f);
                    // 8 khấc rune trên vành trong
                    float notch = Mathf.Abs(Mathf.Sin(angle * 4f)) > 0.92f ? Mathf.Clamp01(1f - Mathf.Abs(r - 0.76f) / 0.08f) : 0f;
                    float a = Mathf.Max(ring, Mathf.Max(inner * 0.8f, notch));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            return ringSprite;
        }
    }

    /// <summary>Thảm đá cổ dài có viền vàng và hoa văn rune, dùng cho lối đi chính của Ngôi Đền.</summary>
    public static Sprite CreateCarpet(int tilesLong)
    {
        int w = 40;
        int h = Mathf.Max(16, tilesLong * 16);
        Texture2D tex = NewTexture(w, h, FilterMode.Point);
        Color edge = new Color(0.78f, 0.6f, 0.24f, 1f);
        Color edgeDark = new Color(0.45f, 0.3f, 0.12f, 1f);
        Color cloth = new Color(0.42f, 0.08f, 0.12f, 1f);
        Color clothDark = new Color(0.32f, 0.05f, 0.09f, 1f);
        Color rune = new Color(0.95f, 0.78f, 0.35f, 1f);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color c = ((x / 2 + y / 2) % 2 == 0) ? cloth : clothDark;
                if (x <= 1 || x >= w - 2) c = edgeDark;
                else if (x <= 3 || x >= w - 4) c = edge;
                else if (x == 6 || x == w - 7) c = edge * 0.85f;

                // Hoa văn kim cương lặp lại mỗi 24px
                int ly = y % 24;
                int cx = Mathf.Abs(x - w / 2);
                int cy = Mathf.Abs(ly - 12);
                if (cx + cy == 7 || (cx + cy <= 2)) c = rune;
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 16f);
    }

    /// <summary>Cờ phướn treo tường của đền cổ.</summary>
    public static Sprite CreateBanner(Color clothColor)
    {
        const int w = 12, h = 26;
        Texture2D tex = NewTexture(w, h, FilterMode.Point);
        Color gold = new Color(0.9f, 0.72f, 0.3f, 1f);
        Color dark = clothColor * 0.7f; dark.a = 1f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color c = new Color(0, 0, 0, 0);
                int fromBottom = y;
                // đuôi cờ hình chữ V
                bool inTail = fromBottom < 4 && Mathf.Abs(x - 5.5f) < (4 - fromBottom) * 1.4f;
                if (!inTail && y < h - 2) c = (x == 0 || x == w - 1) ? dark : clothColor;
                if (y >= h - 2) c = gold;
                // Hoa văn rune hình thoi
                float rune = Mathf.Abs(x - 5.5f) + Mathf.Abs(y - 14f);
                if (!inTail && (rune > 3f && rune < 4.2f || rune < 1.2f)) c = gold;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 1f), 16f);
    }

    private static Texture2D NewTexture(int w, int h, FilterMode filter)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = filter;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    private static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Sign(p, a, b);
        float d2 = Sign(p, b, c);
        float d3 = Sign(p, c, a);
        bool hasNeg = d1 < 0 || d2 < 0 || d3 < 0;
        bool hasPos = d1 > 0 || d2 > 0 || d3 > 0;
        return !(hasNeg && hasPos);
    }

    private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
    {
        return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
    }
}
