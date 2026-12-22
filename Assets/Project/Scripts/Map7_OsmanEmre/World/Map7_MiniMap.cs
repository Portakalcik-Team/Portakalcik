using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Tasarım dökümanı 2.5: M tuşuyla açılan YUVARLAK mini harita.
// Yalnızca keşfedilen yollar görünür (fog of war), harita oyuncunun baktığı yöne göre döner,
// çıkışın yönü dairenin kenarında bir okla gösterilir.
public class Map7_MiniMap : MonoBehaviour
{
    private const int Px = 6;              // hücre başına doku pikseli
    private const float CellUi = 20f;      // hücre başına ekran pikseli
    private const float Diameter = 320f;
    private const int RevealDepth = 3;     // oyuncudan kaç hücre uzağa kadar keşfedilir (bağlı yollar)

    private Map7_MapInfo info;
    private Transform player;
    private Vector3 exitWorld;

    private bool[,] discovered;
    private Texture2D tex;
    private Color32[] pixels;
    private RawImage mapImage;
    private RectTransform mapRt;
    private RectTransform exitArrow;
    private GameObject root;
    private float revealTimer;
    private bool open;

    public static Map7_MiniMap Create(Transform canvas, Map7_MapInfo info, Transform player, Vector3 exitWorld)
    {
        GameObject go = new GameObject("Map7_MiniMap", typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(canvas, false);
        Map7_MiniMap mm = go.AddComponent<Map7_MiniMap>();
        mm.Build(info, player, exitWorld);
        return mm;
    }

    void Build(Map7_MapInfo mapInfo, Transform playerTransform, Vector3 exit)
    {
        info = mapInfo;
        player = playerTransform;
        exitWorld = exit;
        discovered = new bool[info.rows, info.cols];

        tex = new Texture2D(info.cols * Px, info.rows * Px, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        pixels = new Color32[tex.width * tex.height];
        RedrawAll();

        // Kök: sağ alt köşe
        RectTransform rt = (RectTransform)transform;
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-50f, 50f);
        rt.sizeDelta = new Vector2(Diameter, Diameter);
        root = gameObject;

        // Dairesel maske (arka plan koyu daire)
        Sprite circle = MakeCircleSprite();
        Image mask = gameObject.AddComponent<Image>();
        mask.sprite = circle;
        mask.color = new Color(0.02f, 0.03f, 0.05f, 0.88f);
        gameObject.AddComponent<Mask>().showMaskGraphic = true;

        // Dönen harita: pivot oyuncunun uv'sinde, ekranda hep merkezde
        GameObject map = new GameObject("Map", typeof(RectTransform));
        map.layer = LayerMask.NameToLayer("UI");
        map.transform.SetParent(transform, false);
        mapRt = (RectTransform)map.transform;
        mapRt.anchorMin = new Vector2(0.5f, 0.5f);
        mapRt.anchorMax = new Vector2(0.5f, 0.5f);
        mapRt.sizeDelta = new Vector2(info.cols * CellUi, info.rows * CellUi);
        mapImage = map.AddComponent<RawImage>();
        mapImage.texture = tex;
        mapImage.raycastTarget = false;

        // Oyuncu oku (merkez, hep yukarı bakar)
        Sprite arrow = MakeArrowSprite();
        GameObject me = new GameObject("Me", typeof(RectTransform));
        me.layer = LayerMask.NameToLayer("UI");
        me.transform.SetParent(transform, false);
        RectTransform mrt = (RectTransform)me.transform;
        mrt.sizeDelta = new Vector2(26f, 26f);
        Image mi = me.AddComponent<Image>();
        mi.sprite = arrow;
        mi.color = new Color(0.4f, 1f, 0.55f);
        mi.raycastTarget = false;

        // Çıkış oku: dairenin kenarında (maskenin dışında durması için kökün kardeşi olarak)
        GameObject ex = new GameObject("Map7_MiniMapExit", typeof(RectTransform));
        ex.layer = LayerMask.NameToLayer("UI");
        ex.transform.SetParent(transform.parent, false);
        exitArrow = (RectTransform)ex.transform;
        exitArrow.anchorMin = rt.anchorMin;
        exitArrow.anchorMax = rt.anchorMax;
        exitArrow.pivot = new Vector2(0.5f, 0.5f);
        exitArrow.sizeDelta = new Vector2(34f, 34f);
        Image ei = ex.AddComponent<Image>();
        ei.sprite = arrow;
        ei.color = new Color(1f, 0.8f, 0.15f);
        ei.raycastTarget = false;

        SetOpen(false);
    }

    void SetOpen(bool value)
    {
        open = value;
        // GameObject'i kapatırsak Update çalışmaz ve M'ye basılamaz: sadece görüntüyü aç/kapa
        if (mapImage != null) mapImage.enabled = value;
        Image bg = GetComponent<Image>();
        if (bg != null) bg.enabled = value;
        Transform me = transform.Find("Me");
        if (me != null) me.gameObject.SetActive(value);
        if (exitArrow != null) exitArrow.gameObject.SetActive(value);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame && Time.timeScale > 0f)
            SetOpen(!open);

        if (player == null) return;

        revealTimer -= Time.unscaledDeltaTime;
        if (revealTimer <= 0f)
        {
            revealTimer = 0.15f;
            Reveal();
        }

        if (!open) return;

        // Oyuncunun hücre koordinatı ve doku üzerindeki yeri
        float colf = player.position.x / info.cellSize;
        float rowf = -player.position.z / info.cellSize;
        float u = (colf + 0.5f) / info.cols;
        float v = 1f - (rowf + 0.5f) / info.rows;
        mapRt.pivot = new Vector2(u, v);
        mapRt.anchoredPosition = Vector2.zero;

        Camera cam = Camera.main;
        float yaw = cam != null ? cam.transform.eulerAngles.y : player.eulerAngles.y;
        mapRt.localRotation = Quaternion.Euler(0f, 0f, yaw);   // baktığın yön hep yukarı

        // Çıkış oku: çıkışın yönü, baktığın yöne göre
        Vector3 to = exitWorld - player.position;
        float ang = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg - yaw;
        float rad = ang * Mathf.Deg2Rad;
        float r = Diameter * 0.5f + 4f;
        exitArrow.anchoredPosition = new Vector2(-50f - Diameter * 0.5f + Mathf.Sin(rad) * r,
                                                  50f + Diameter * 0.5f + Mathf.Cos(rad) * r);
        exitArrow.localRotation = Quaternion.Euler(0f, 0f, -ang);
    }

    // Oyuncudan itibaren bağlı yolları (duvar aşmadan) keşfeder; yolun yanındaki duvarlar da görünür.
    void Reveal()
    {
        int pr = Mathf.RoundToInt(-player.position.z / info.cellSize);
        int pc = Mathf.RoundToInt(player.position.x / info.cellSize);
        if (!info.InRange(pr, pc)) return;

        bool changed = false;
        int[,] depth = new int[info.rows, info.cols];
        System.Collections.Generic.Queue<Vector2Int> q = new System.Collections.Generic.Queue<Vector2Int>();
        bool[,] seen = new bool[info.rows, info.cols];
        seen[pr, pc] = true;
        q.Enqueue(new Vector2Int(pr, pc));
        int[] dr = { 1, -1, 0, 0 };
        int[] dc = { 0, 0, 1, -1 };
        while (q.Count > 0)
        {
            Vector2Int p = q.Dequeue();
            if (!discovered[p.x, p.y]) { discovered[p.x, p.y] = true; PaintCell(p.x, p.y); changed = true; }

            // yan duvarlar
            for (int i = 0; i < 4; i++)
            {
                int nr = p.x + dr[i], nc = p.y + dc[i];
                if (!info.InRange(nr, nc)) continue;
                if (info.IsWall(nr, nc) && !discovered[nr, nc]) { discovered[nr, nc] = true; PaintCell(nr, nc); changed = true; }
            }

            if (depth[p.x, p.y] >= RevealDepth) continue;
            for (int i = 0; i < 4; i++)
            {
                int nr = p.x + dr[i], nc = p.y + dc[i];
                if (info.IsWall(nr, nc) || seen[nr, nc]) continue;
                seen[nr, nc] = true;
                depth[nr, nc] = depth[p.x, p.y] + 1;
                q.Enqueue(new Vector2Int(nr, nc));
            }
        }

        if (changed)
        {
            tex.SetPixels32(pixels);
            tex.Apply(false);
        }
    }

    void RedrawAll()
    {
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(0, 0, 0, 0);
        tex.SetPixels32(pixels);
        tex.Apply(false);
    }

    void PaintCell(int row, int col)
    {
        Color32 color = info.IsWall(row, col)
            ? new Color32(46, 56, 70, 255)
            : new Color32(190, 215, 205, 255);
        if (info.cells[row, col] == 'E') color = new Color32(255, 205, 40, 255);

        int y0 = (info.rows - 1 - row) * Px;   // satır 0 üstte
        int x0 = col * Px;
        for (int y = 0; y < Px; y++)
            for (int x = 0; x < Px; x++)
                pixels[(y0 + y) * tex.width + x0 + x] = color;
    }

    static Sprite MakeCircleSprite()
    {
        const int size = 128;
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float a = Mathf.Clamp01((c - d) / 1.5f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite MakeArrowSprite()
    {
        const int size = 64;
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // yukarı bakan üçgen: tepe üstte, taban altta (doku y'si aşağıdan yukarı artar)
                float halfWidth = (size - y) * 0.5f;
                bool inside = Mathf.Abs(x - (size - 1) * 0.5f) <= halfWidth && y > 4 && y < size - 2;
                t.SetPixel(x, y, inside ? Color.white : new Color(1f, 1f, 1f, 0f));
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    void OnDestroy()
    {
        if (tex != null) Destroy(tex);
    }
}
