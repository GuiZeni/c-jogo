using UnityEngine;

public static class DuoSpriteUtil
{
    public static Sprite WhiteRounded(int w, int h, int radius)
    {
        if (w < 1) w = 1;
        if (h < 1) h = 1;
        radius = Mathf.Clamp(radius, 0, Mathf.Min(w, h) / 2);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var c = Color.white;
        var clear = new Color(1, 1, 1, 0);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            bool inside = RoundedRectContains(x, y, w, h, radius);
            tex.SetPixel(x, y, inside ? c : clear);
        }

        tex.Apply(false);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }

    static bool RoundedRectContains(int x, int y, int w, int h, int r)
    {
        if (x < 0 || y < 0 || x >= w || y >= h) return false;
        r = Mathf.Min(r, w / 2, h / 2);
        if (x >= r && x < w - r) return true;
        if (y >= r && y < h - r) return true;
        float rr = r * r;
        if (x < r && y < r) return SqDist(x, y, r - 0.5f, r - 0.5f) <= rr;
        if (x >= w - r && y < r) return SqDist(x, y, w - r - 0.5f, r - 0.5f) <= rr;
        if (x < r && y >= h - r) return SqDist(x, y, r - 0.5f, h - r - 0.5f) <= rr;
        if (x >= w - r && y >= h - r) return SqDist(x, y, w - r - 0.5f, h - r - 0.5f) <= rr;
        return false;
    }

    static float SqDist(float x, float y, float cx, float cy)
    {
        float dx = x - cx;
        float dy = y - cy;
        return dx * dx + dy * dy;
    }

    public static Sprite VerticalGradient(Color top, Color mid, Color bottom)
    {
        const int h = 256;
        const int w = 8;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
        {
            float t = y / (float)(h - 1);
            Color c;
            if (t < 0.42f)
                c = Color.Lerp(top, mid, t / 0.42f);
            else
                c = Color.Lerp(mid, bottom, (t - 0.42f) / 0.58f);
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, c);
        }

        tex.Apply(false);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }
}
