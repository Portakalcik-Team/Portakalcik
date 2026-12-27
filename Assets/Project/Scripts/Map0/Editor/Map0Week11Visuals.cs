using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// 11. haftanın görünen kısmı: mor hırsızın gövdesi, kapı halkaları ve HUD'daki dalga kutusu
public static class Map0Week11Visuals
{
    const string MatDir = "Assets/Project/Art/Materials/Map0";

    static readonly Color CardBg = new Color(0.11f, 0.095f, 0.085f, 0.93f);
    static readonly Color TextMain = new Color(1f, 0.96f, 0.9f);
    static readonly Color TextDim = new Color(1f, 0.96f, 0.9f, 0.7f);
    static readonly Color Purple = new Color32(0x8E, 0x44, 0xAD, 255);      // düşman rengi
    static readonly Color PurpleLight = new Color32(0xC0, 0x7C, 0xDD, 255); // koyu kartta okunan tonu
    static readonly Color Ink = new Color32(0x1C, 0x1F, 0x26, 255);
    static readonly Color Red = new Color32(0xFF, 0x4B, 0x3A, 255);

    // kapsül + vizör + iki göz; dönen nesne kovalarken açılan işaret (kırmızı gözler ve "!")
    public static GameObject BuildEnemyBody(GameObject enemy)
    {
        Material body = Mat("M_Map0_Enemy", Purple, false);
        Material dark = Mat("M_Map0_Enemy_Vizor", Ink, false);
        Material calm = Mat("M_Map0_Enemy_Goz", TextMain, true);
        Material angry = Mat("M_Map0_Enemy_Kizgin", Red, true);

        Part("Govde", PrimitiveType.Capsule, enemy.transform, Vector3.zero, Vector3.one, body);
        Part("Visor", PrimitiveType.Cube, enemy.transform, new Vector3(0, 0.5f, 0.38f), new Vector3(0.76f, 0.26f, 0.3f), dark);
        Eyes(enemy.transform, 0.535f, 0.13f, calm);

        GameObject alert = new GameObject("Uyari");
        alert.transform.SetParent(enemy.transform, false);
        Eyes(alert.transform, 0.545f, 0.17f, angry);
        // "!" üstten bakan kameradan okunsun diye kalın ve başın üstünde
        Part("Unlem", PrimitiveType.Capsule, alert.transform, new Vector3(0, 2.0f, 0), new Vector3(0.24f, 0.32f, 0.24f), angry);
        Part("UnlemNokta", PrimitiveType.Sphere, alert.transform, new Vector3(0, 1.42f, 0), Vector3.one * 0.26f, angry);
        alert.SetActive(false);
        return alert;
    }

    static void Eyes(Transform parent, float z, float size, Material mat)
    {
        Part("Goz_L", PrimitiveType.Cube, parent, new Vector3(-0.17f, 0.5f, z), new Vector3(size, size * 0.8f, 0.03f), mat);
        Part("Goz_R", PrimitiveType.Cube, parent, new Vector3(0.17f, 0.5f, z), new Vector3(size, size * 0.8f, 0.03f), mat);
    }

    // yerde koyu disk + mor halka: "buradan bir şey çıkacak"
    public static void BuildGate(GameObject gate)
    {
        Part("Halka", PrimitiveType.Cylinder, gate.transform, new Vector3(0, 0.012f, 0), new Vector3(2.1f, 0.01f, 2.1f), Mat("M_Map0_Enemy", Purple, false));
        Part("Delik", PrimitiveType.Cylinder, gate.transform, new Vector3(0, 0.024f, 0), new Vector3(1.7f, 0.01f, 1.7f), Mat("M_Map0_Enemy_Vizor", Ink, false));
    }

    // sağ üstte, eğitim sayacının hemen altında: "Dalga 1/3" ve geri sayım
    public static void BuildWaveBox(RectTransform hud, out RectTransform box, out TMP_Text waveText, out TMP_Text countdownText)
    {
        Transform old = hud.Find("DalgaKutu");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Sprite rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        box = Rect("DalgaKutu", hud, Vector2.one, Vector2.one, Vector2.one);
        box.anchoredPosition = new Vector2(-32, -108);
        box.sizeDelta = new Vector2(280, 108);
        Fill(box, rounded, CardBg);
        // panel açılınca kutu kararan ekranın altında kalsın
        Transform panel = hud.Find("GameOverPanel");
        if (panel != null) box.SetSiblingIndex(panel.GetSiblingIndex());

        RectTransform strip = Rect("Serit", box, new Vector2(1, 0), Vector2.one, new Vector2(1, 0.5f));
        strip.anchoredPosition = new Vector2(-16, 0);
        strip.sizeDelta = new Vector2(6, -36);
        Fill(strip, rounded, PurpleLight).pixelsPerUnitMultiplier = 3f;

        waveText = Label("WaveText", box, 40, TextMain, "Dalga 1/3", new Vector2(0, 0.42f), Vector2.one, new Vector2(0, -8));
        countdownText = Label("CountdownText", box, 26, TextDim, "Sonraki: 10 sn", Vector2.zero, new Vector2(1, 0.46f), Vector2.zero);
    }

    static TMP_Text Label(string name, RectTransform parent, float size, Color color, string text, Vector2 min, Vector2 max, Vector2 top)
    {
        RectTransform rt = Rect(name, parent, min, max, new Vector2(0.5f, 0.5f));
        rt.offsetMin = new Vector2(16, min.y > 0f ? 0 : 12);
        rt.offsetMax = new Vector2(-36, top.y);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = TMP_Settings.defaultFontAsset;
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.color = color;
        t.text = text;
        t.alignment = TextAlignmentOptions.MidlineRight;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    static Image Fill(RectTransform rt, Sprite sprite, Color color)
    {
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static RectTransform Rect(string name, RectTransform parent, Vector2 min, Vector2 max, Vector2 pivot)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = min; rt.anchorMax = max; rt.pivot = pivot;
        rt.sizeDelta = Vector2.zero;
        return rt;
    }

    // collider'sız hazır şekil: gövde itmesin, dokunmayı kökteki trigger yapsın
    static void Part(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    static Material Mat(string name, Color color, bool glow)
    {
        string path = MatDir + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find(glow ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        if (!glow) m.SetFloat("_Smoothness", 0.25f);
        EditorUtility.SetDirty(m);
        return m;
    }
}
