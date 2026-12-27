using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Map10 için kırmızı kanlı / volkanik korku temalı köşeleri kesik (chamfered)
/// HUD dokuları, 9-slice UI Sprite'ları ve kanlı vinyet efektleri üretir.
/// </summary>
public static class M10HudStyle
{
    private static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
    private static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
    private static Texture2D bloodVignetteTex;
    private static Texture2D solidWhiteTex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        foreach (var kv in spriteCache)
        {
            if (kv.Value != null) Object.Destroy(kv.Value);
        }
        spriteCache.Clear();

        foreach (var kv in texCache)
        {
            if (kv.Value != null) Object.Destroy(kv.Value);
        }
        texCache.Clear();

        if (bloodVignetteTex != null)
        {
            Object.Destroy(bloodVignetteTex);
            bloodVignetteTex = null;
        }
        solidWhiteTex = null;
    }

    public static Texture2D WhiteTex
    {
        get
        {
            if (solidWhiteTex == null) solidWhiteTex = Texture2D.whiteTexture;
            return solidWhiteTex;
        }
    }

    public static Texture2D GetChamferedPanel(
        string key, int width, int height, int chamfer,
        Color topBg, Color bottomBg, Color borderColor, Color accentColor,
        bool leftAccentBar = true, bool bloodSpecks = true)
    {
        if (texCache.TryGetValue(key, out Texture2D cached) && cached != null)
            return cached;

        Texture2D tex = BuildChamferedTexture(
            width, height, chamfer, topBg, bottomBg, borderColor, accentColor, leftAccentBar, bloodSpecks
        );
        texCache[key] = tex;
        return tex;
    }

    public static Sprite GetChamferedSprite(
        string key, int width, int height, int chamfer,
        Color topBg, Color bottomBg, Color borderColor, Color accentColor,
        bool leftAccentBar = false, bool bloodSpecks = true)
    {
        if (spriteCache.TryGetValue(key, out Sprite cached) && cached != null)
            return cached;

        Texture2D tex = GetChamferedPanel(
            key, width, height, chamfer, topBg, bottomBg, borderColor, accentColor, leftAccentBar, bloodSpecks
        );
        int b = Mathf.Max(chamfer + 4, 14);
        Sprite sp = Sprite.Create(
            tex,
            new Rect(0f, 0f, tex.width, tex.height),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(b, b, b, b)
        );
        spriteCache[key] = sp;
        return sp;
    }

    private static Texture2D BuildChamferedTexture(
        int w, int h, int chamfer,
        Color topBg, Color bottomBg, Color borderCol, Color accentCol,
        bool leftAccentBar, bool bloodSpecks)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] px = new Color32[w * h];
        Color clear = new Color(0f, 0f, 0f, 0f);
        float borderThick = 2.0f;

        // Köşe kesik (chamfer) mesafesi: sol üst ve sağ alt daha belirgin kesik -> agresif korku/oyun HUD formu
        float cTL = chamfer;
        float cBR = chamfer;
        float cTR = chamfer * 0.55f;
        float cBL = chamfer * 0.55f;

        for (int y = 0; y < h; y++)
        {
            float vNorm = (float)y / Mathf.Max(1, h - 1); // 0=alt, 1=üst (Texture2D alt-üst düzeni)
            Color rowBg = Color.Lerp(bottomBg, topBg, vNorm);

            for (int x = 0; x < w; x++)
            {
                // Köşelerden uzaklık hesabı (L1 kesik mesafesi)
                float dLeft = x;
                float dRight = (w - 1) - x;
                float dBottom = y;
                float dTop = (h - 1) - y;

                // Kesik köşe sınır fonksiyonu: > 0 ise içeride, < 0 ise dışarıda
                float mTL = (dLeft + dTop) - cTL;
                float mBR = (dRight + dBottom) - cBR;
                float mTR = (dRight + dTop) - cTR;
                float mBL = (dLeft + dBottom) - cBL;

                float edgeBox = Mathf.Min(Mathf.Min(dLeft, dRight), Mathf.Min(dBottom, dTop));
                float edgeChamfer = Mathf.Min(Mathf.Min(mTL, mBR), Mathf.Min(mTR, mBL)) * 0.7071f;
                float signedDist = Mathf.Min(edgeBox, edgeChamfer);

                if (signedDist < -0.5f)
                {
                    px[y * w + x] = clear;
                    continue;
                }

                Color col = rowBg;

                // İç kısımda ince kanlı kenar parlaması
                if (signedDist < 9f)
                {
                    float innerGlow = (1f - signedDist / 9f) * 0.28f;
                    col = Color.Lerp(col, new Color(accentCol.r, accentCol.g * 0.35f, accentCol.b * 0.35f, col.a), innerGlow);
                }

                // Hafif kan lekesi / organik doku (deterministik hash)
                if (bloodSpecks)
                {
                    float noise = Mathf.PerlinNoise(x * 0.085f + 3.1f, y * 0.085f + 7.4f);
                    if (noise > 0.68f)
                    {
                        float strength = (noise - 0.68f) * 1.4f;
                        col = Color.Lerp(col, new Color(0.55f, 0.03f, 0.05f, col.a), Mathf.Clamp01(strength * 0.45f));
                    }
                }

                // Sol tarafta parlak aksan şeridi
                if (leftAccentBar && dLeft >= 2f && dLeft <= 6f && dTop > cTL * 0.45f && dBottom > cBL * 0.45f)
                {
                    col = Color.Lerp(col, accentCol, 0.92f);
                }

                // Üst ve alt orta kısımda keskin ince kırmızı vurgu çizgisi
                if ((dTop >= 2f && dTop <= 3.5f || dBottom >= 2f && dBottom <= 3.5f) &&
                    x > w * 0.22f && x < w * 0.78f)
                {
                    col = Color.Lerp(col, accentCol, 0.45f);
                }

                // Dış kenarlık
                if (signedDist < borderThick)
                {
                    float aa = Mathf.Clamp01((signedDist + 0.5f) / 1.2f);
                    col = new Color(borderCol.r, borderCol.g, borderCol.b, borderCol.a * aa);
                }

                px[y * w + x] = col;
            }
        }

        tex.SetPixels32(px);
        tex.Apply(false);
        return tex;
    }

    public static Texture2D GetBloodVignette(int size = 256)
    {
        if (bloodVignetteTex != null) return bloodVignetteTex;

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] px = new Color32[size * size];
        float half = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            float ny = (y - half) / half;
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / half;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float edgeMask = Mathf.SmoothStep(0.52f, 1.18f, r);

                float splatter = Mathf.PerlinNoise(nx * 4.5f + 11.2f, ny * 4.5f + 5.7f);
                float veins = Mathf.PerlinNoise(nx * 10.5f + 2.3f, ny * 10.5f + 9.1f);
                float bloodIntensity = edgeMask * (0.65f + 0.35f * splatter);
                if (veins > 0.62f && edgeMask > 0.15f)
                {
                    bloodIntensity += (veins - 0.62f) * edgeMask * 0.7f;
                }

                float alpha = Mathf.Clamp01(bloodIntensity);
                float red = Mathf.Lerp(0.45f, 0.85f, splatter);
                px[y * size + x] = new Color(red, 0.02f, 0.03f, alpha);
            }
        }

        tex.SetPixels32(px);
        tex.Apply(false);
        bloodVignetteTex = tex;
        return bloodVignetteTex;
    }
}
