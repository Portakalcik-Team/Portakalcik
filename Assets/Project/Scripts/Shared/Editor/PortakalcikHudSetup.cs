using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Ortak oyun ekranı (HUD) ve haritalar arası düşme geçişi.
// Tools → Portakalcik → Ortak HUD ve Geçişi Kur: açık haritaya PortakalcikHUD prefab'ını koyar,
// oyuncuyu ve çıkışı bağlar, Map_0..Map_10'u Build Settings'e ekler. İki kez çalışsa da bozmaz.
public static class PortakalcikHudSetup
{
    private const string SpriteDir = "Assets/Project/Art/UI/HUD";
    private const string PrefabDir = "Assets/Project/Art/Prefabs/Shared";
    private const string PrefabPath = PrefabDir + "/PortakalcikHUD.prefab";

    private static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.55f);
    private static readonly Color OrangeColor = new Color(1f, 0.58f, 0.1f);

    [MenuItem("Tools/Portakalcik/Ortak HUD ve Geçişi Kur")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Ortak HUD", "Play modundan çık.", "Tamam");
            return;
        }

        GameObject player = FindPlayer(scene);
        Transform exit = FindExit(scene);
        if (player == null || exit == null)
        {
            EditorUtility.DisplayDialog("Ortak HUD",
                "Sahnede " + (player == null ? "oyuncu (Player)" : "çıkış (Exit)") + " bulunamadı. Nesnenin adı 'Player' / 'Exit' olmalı.", "Tamam");
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null || IsOutdated(prefab)) prefab = BuildPrefab();

        Undo.SetCurrentGroupName("Portakalcik Ortak HUD Kur");
        int undoGroup = Undo.GetCurrentGroup();

        // a. sahnede yoksa prefab'ı koy
        PortakalcikLevel level = Object.FindAnyObjectByType<PortakalcikLevel>(FindObjectsInactive.Include);
        if (level == null)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Undo.RegisterCreatedObjectUndo(instance, "PortakalcikHUD");
            level = instance.GetComponent<PortakalcikLevel>();
        }

        // b. oyuncu, göz ve çıkış bağlantıları
        Transform head = player.transform.Find("Head");
        SerializedObject so = new SerializedObject(level);
        so.FindProperty("player").objectReferenceValue = player;
        so.FindProperty("playerHead").objectReferenceValue = head;
        so.FindProperty("exit").objectReferenceValue = exit;
        SerializedProperty character = so.FindProperty("fallCharacter");
        if (character.objectReferenceValue == null) character.objectReferenceValue = FindCharacterVisual(player);   // elle atanmışsa dokunma
        so.ApplyModifiedProperties();

        if (exit.GetComponent<LevelExitTrigger>() == null) Undo.AddComponent<LevelExitTrigger>(exit.gameObject);

        // c. haritanın eski süre / skor yazıları yeni HUD'la çakışmasın
        foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
        {
            if (text.transform.IsChildOf(level.transform)) continue;
            if (text.name != "ScoreText" && text.name != "TimeText") continue;
            Undo.RecordObject(text.gameObject, "Eski HUD yazısını gizle");
            text.gameObject.SetActive(false);
        }

        // d. düşüşle sonraki haritaya geçilebilsin
        AddMapsToBuildSettings();

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = level.gameObject;
        Debug.Log("Portakalcik: ortak HUD ve düşme geçişi " + scene.name + " sahnesine kuruldu (oyuncu: " + player.name + ", çıkış: " + exit.name + "). Ctrl+S ile kaydet.");
    }

    [MenuItem("Tools/Portakalcik/HUD Prefab'ını Yeniden Oluştur")]
    public static void Rebuild()
    {
        if (!EditorUtility.DisplayDialog("HUD Prefab'ı",
            "PortakalcikHUD prefab'ı sıfırdan oluşturulacak. Prefab'da elle yapılan değişiklikler silinir.", "Oluştur", "Vazgeç")) return;
        BuildPrefab();
        Debug.Log("Portakalcik: " + PrefabPath + " yeniden oluşturuldu.");
    }

    // Eski sürüm prefab'da sonradan eklenen parçalar (ör. hasat ipucu) yoksa yeniden oluşturulur.
    private static bool IsOutdated(GameObject prefab)
    {
        GameHUD hud = prefab.GetComponent<GameHUD>();
        return hud == null || new SerializedObject(hud).FindProperty("prompt").objectReferenceValue == null;
    }

    // ---------- Sahne ----------

    private static GameObject FindPlayer(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Rigidbody rb in root.GetComponentsInChildren<Rigidbody>(true))
                if (rb.CompareTag("Player") || rb.name == "Player") return rb.gameObject;
        return null;
    }

    // Düşen karakter için varsayılan: oyuncunun görünüşünü taşıyan çocuk; yoksa oyuncunun kendisi.
    private static GameObject FindCharacterVisual(GameObject player)
    {
        foreach (string name in new[] { "Visual", "CharacterVisuals", "Model", "Karakter" })
        {
            Transform child = player.transform.Find(name);
            if (child != null && child.GetComponentInChildren<Renderer>(true) != null) return child.gameObject;
        }
        return player;
    }

    private static Transform FindExit(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == "Exit" && t.GetComponent<Collider>() != null) return t;
        return null;
    }

    private static void AddMapsToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool changed = false;
        for (int n = 0; n <= PortakalcikLevel.LastLevel; n++)
        {
            string path = "Assets/Scenes/Map_" + n + ".unity";
            if (!File.Exists(path) || scenes.Exists(s => s.path == path)) continue;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            changed = true;
        }
        if (changed) EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ---------- Prefab ----------

    private static GameObject BuildPrefab()
    {
        Directory.CreateDirectory(PrefabDir);
        Sprite circle = EnsureSprite("hud_circle", 256, (u, v) => u * u + v * v <= 0.96f ? Color.white : Color.clear);
        Sprite arrow = EnsureSprite("hud_arrow", 128, ArrowShape);
        Sprite heart = EnsureSprite("hud_heart", 128, HeartShape);
        Sprite orange = EnsureSprite("hud_orange", 128, OrangeShape);
        Sprite white = EnsureSprite("hud_white", 8, (u, v) => Color.white);
        Sprite panel = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        GameObject root = new GameObject("PortakalcikHUD", typeof(RectTransform));
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        PortakalcikLevel level = root.AddComponent<PortakalcikLevel>();
        GameHUD hud = root.AddComponent<GameHUD>();

        RectTransform gameplay = Stretch("Gameplay", root.transform);
        CanvasGroup gameplayGroup = gameplay.gameObject.AddComponent<CanvasGroup>();
        gameplayGroup.blocksRaycasts = false;
        gameplayGroup.interactable = false;

        // sol üst: süre | puan
        RectTransform topLeft = Box("TimeScore", gameplay, new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(460f, 76f));
        Panel(topLeft, panel);
        TMP_Text timeText = Text("TimeText", topLeft, new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(150f, 60f), 44f, TextAlignmentOptions.Left, "00:00");
        Image divider = Img("Divider", topLeft, null, new Vector2(0f, 0.5f), new Vector2(176f, 0f), new Vector2(3f, 46f), new Color(1f, 1f, 1f, 0.35f));
        divider.raycastTarget = false;
        TMP_Text scoreText = Text("ScoreText", topLeft, new Vector2(0f, 0.5f), new Vector2(196f, 0f), new Vector2(250f, 60f), 38f, TextAlignmentOptions.Left, "Puan 0");
        scoreText.color = new Color(1f, 0.85f, 0.4f);

        // sağ üst: yuvarlak mini harita
        RectTransform minimap = Box("Minimap", gameplay, new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(300f, 300f));
        Img("Border", minimap, circle, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 300f), new Color(1f, 1f, 1f, 0.85f));
        Image mask = Img("Mask", minimap, circle, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(286f, 286f), Color.white);
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        RawImage mapImage = new GameObject("MapImage", typeof(RectTransform)).AddComponent<RawImage>();
        Place(mapImage.rectTransform, mask.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(286f, 286f));
        mapImage.raycastTarget = false;
        Img("PlayerArrow", minimap, arrow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f), Color.white);
        RectTransform exitPivot = Box("ExitPivot", minimap, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 300f));
        exitPivot.pivot = new Vector2(0.5f, 0.5f);
        exitPivot.anchoredPosition = Vector2.zero;
        Img("ExitArrow", exitPivot, arrow, new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(34f, 34f), OrangeColor);

        // sol alt: can
        RectTransform health = Box("Health", gameplay, new Vector2(0f, 0f), new Vector2(30f, 30f), new Vector2(440f, 76f));
        Panel(health, panel);
        Img("HeartIcon", health, heart, new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(52f, 52f), new Color(0.95f, 0.25f, 0.3f));
        Image barBack = Img("BarBack", health, panel, new Vector2(0f, 0.5f), new Vector2(82f, 0f), new Vector2(250f, 26f), new Color(1f, 1f, 1f, 0.15f));
        barBack.type = Image.Type.Sliced;
        Image barFill = Img("BarFill", barBack.transform, white, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(250f, 26f), Color.white);
        barFill.preserveAspect = false;
        barFill.type = Image.Type.Filled;
        barFill.fillMethod = Image.FillMethod.Horizontal;
        TMP_Text healthText = Text("HealthText", health, new Vector2(0f, 0.5f), new Vector2(346f, 0f), new Vector2(84f, 60f), 38f, TextAlignmentOptions.Left, "100");

        // sağ alt: portakal
        RectTransform oranges = Box("Oranges", gameplay, new Vector2(1f, 0f), new Vector2(-30f, 30f), new Vector2(230f, 96f));
        Panel(oranges, panel);
        Img("OrangeIcon", oranges, orange, new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(72f, 72f), Color.white);
        TMP_Text orangeText = Text("OrangeText", oranges, new Vector2(0f, 0.5f), new Vector2(100f, 0f), new Vector2(120f, 80f), 58f, TextAlignmentOptions.Left, "0");
        orangeText.color = OrangeColor;

        // orta: mesaj (Seviye 10 sonu gibi)
        TMP_Text message = Text("Message", root.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 160f), 64f, TextAlignmentOptions.Center, "");
        message.rectTransform.pivot = new Vector2(0.5f, 0.5f);

        // alt orta: etkileşim ipucu ve basılı tutma çubuğu
        RectTransform prompt = Box("Prompt", gameplay, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(620f, 84f));
        Panel(prompt, panel);
        TMP_Text promptText = Text("PromptText", prompt, new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(600f, 44f), 30f, TextAlignmentOptions.Center, "");
        Image promptBack = Img("PromptBarBack", prompt, white, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(560f, 14f), new Color(1f, 1f, 1f, 0.2f));
        promptBack.preserveAspect = false;
        Image promptFill = Img("PromptBarFill", promptBack.transform, white, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(560f, 14f), OrangeColor);
        promptFill.preserveAspect = false;
        promptFill.type = Image.Type.Filled;
        promptFill.fillMethod = Image.FillMethod.Horizontal;

        // en üstte: geçişlerde kararan ekran
        RectTransform fadeRect = Stretch("Fade", root.transform);
        Image fadeImage = fadeRect.gameObject.AddComponent<Image>();
        fadeImage.color = Color.black;
        fadeImage.raycastTarget = false;
        CanvasGroup fade = fadeRect.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 0f;
        fade.blocksRaycasts = false;

        Gradient healthColors = new Gradient();
        healthColors.SetKeys(
            new[] { new GradientColorKey(new Color(0.9f, 0.2f, 0.2f), 0f), new GradientColorKey(new Color(1f, 0.75f, 0.2f), 0.5f), new GradientColorKey(new Color(0.35f, 0.85f, 0.35f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });

        SerializedObject so = new SerializedObject(hud);
        so.FindProperty("level").objectReferenceValue = level;
        so.FindProperty("timeText").objectReferenceValue = timeText;
        so.FindProperty("scoreText").objectReferenceValue = scoreText;
        so.FindProperty("healthText").objectReferenceValue = healthText;
        so.FindProperty("orangeText").objectReferenceValue = orangeText;
        so.FindProperty("messageText").objectReferenceValue = message;
        so.FindProperty("prompt").objectReferenceValue = prompt.gameObject;
        so.FindProperty("promptText").objectReferenceValue = promptText;
        so.FindProperty("promptFill").objectReferenceValue = promptFill;
        so.FindProperty("healthFill").objectReferenceValue = barFill;
        so.FindProperty("healthColors").gradientValue = healthColors;
        so.FindProperty("minimapImage").objectReferenceValue = mapImage;
        so.FindProperty("exitPivot").objectReferenceValue = exitPivot;
        so.FindProperty("gameplayGroup").objectReferenceValue = gameplayGroup;
        so.FindProperty("fade").objectReferenceValue = fade;
        so.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject levelSo = new SerializedObject(level);
        levelSo.FindProperty("hud").objectReferenceValue = hud;
        levelSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return saved;
    }

    private static RectTransform Stretch(string name, Transform parent)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    // Köşeye sabitlenmiş kutu: anchor ve pivot aynı köşede.
    private static RectTransform Box(string name, Transform parent, Vector2 corner, Vector2 position, Vector2 size)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        Place(rect, parent, corner, position, size);
        return rect;
    }

    private static void Place(RectTransform rect, Transform parent, Vector2 corner, Vector2 position, Vector2 size)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = corner;
        rect.anchorMax = corner;
        rect.pivot = corner;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Panel(RectTransform rect, Sprite sprite)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 0.4f;   // köşeler daha yuvarlak
        image.color = PanelColor;
        image.raycastTarget = false;
    }

    private static Image Img(string name, Transform parent, Sprite sprite, Vector2 corner, Vector2 position, Vector2 size, Color color)
    {
        Image image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        Place(image.rectTransform, parent, corner, position, size);
        image.sprite = sprite;
        image.color = color;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text Text(string name, Transform parent, Vector2 corner, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment, string value)
    {
        TextMeshProUGUI text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        Place(text.rectTransform, parent, corner, position, size);
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = alignment;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    // ---------- İkonlar (PNG olarak üretilir, sonradan değiştirilebilir) ----------

    // shape(u, v): u ve v -1..1 arası (v yukarı); o noktanın rengini döner.
    private static Sprite EnsureSprite(string name, int size, Func<float, float, Color> shape)
    {
        string path = SpriteDir + "/" + name + ".png";
        if (!File.Exists(path))
        {
            Directory.CreateDirectory(SpriteDir);
            const int samples = 4;   // kenarlar yumuşak olsun diye her pikselde 4×4 örnek
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Color sum = Color.clear;
                    for (int sy = 0; sy < samples; sy++)
                        for (int sx = 0; sx < samples; sx++)
                        {
                            float u = (x + (sx + 0.5f) / samples) / size * 2f - 1f;
                            float v = (y + (sy + 0.5f) / samples) / size * 2f - 1f;
                            Color c = shape(u, v);
                            sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                        }
                    float a = sum.a / (samples * samples);
                    tex.SetPixel(x, y, sum.a > 0f ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, a) : Color.clear);
                }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Yukarı bakan, arkası çentikli ok.
    private static Color ArrowShape(float u, float v)
    {
        bool inside = InTriangle(u, v, 0f, 0.9f, -0.75f, -0.8f, 0.75f, -0.8f)
                      && !InTriangle(u, v, 0f, -0.35f, -0.8f, -0.85f, 0.8f, -0.85f);
        return inside ? Color.white : Color.clear;
    }

    private static Color HeartShape(float u, float v)
    {
        float x = u * 1.2f, y = v * 1.2f + 0.1f;
        float a = x * x + y * y - 1f;
        return a * a * a - x * x * y * y * y <= 0f ? Color.white : Color.clear;
    }

    private static Color OrangeShape(float u, float v)
    {
        // yaprak: sağ üstte eğik elips
        float lx = u - 0.32f, ly = v - 0.72f;
        float cos = Mathf.Cos(0.5f), sin = Mathf.Sin(0.5f);
        float ru = lx * cos + ly * sin, rv = -lx * sin + ly * cos;
        if (ru * ru / 0.12f + rv * rv / 0.025f <= 1f) return new Color(0.3f, 0.7f, 0.25f);
        // gövde ve parlama
        float bx = u, by = v + 0.1f;
        if (bx * bx + by * by > 0.78f * 0.78f) return Color.clear;
        float hx = u + 0.28f, hy = v - 0.18f;
        return hx * hx + hy * hy <= 0.04f ? new Color(1f, 0.82f, 0.5f) : new Color(1f, 0.58f, 0.1f);
    }

    private static bool InTriangle(float px, float py, float ax, float ay, float bx, float by, float cx, float cy)
    {
        float d1 = (px - bx) * (ay - by) - (ax - bx) * (py - by);
        float d2 = (px - cx) * (by - cy) - (bx - cx) * (py - cy);
        float d3 = (px - ax) * (cy - ay) - (cx - ax) * (py - ay);
        bool neg = d1 < 0 || d2 < 0 || d3 < 0;
        bool pos = d1 > 0 || d2 > 0 || d3 > 0;
        return !(neg && pos);
    }
}
