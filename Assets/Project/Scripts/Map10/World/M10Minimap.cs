using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Sağ altta 'M' tuşu ile açılıp kapanan gelişmiş yuvarlak Fog of War korku radarı.
/// - Uzak koridor işleme mesafesi (~15m): çıkmaz yolları ve koridor sonu duvarlarını uzaktan işler.
/// - Oyuncunun baktığı yöne göre döner (yukarısı daima bakış yönü + görüş konisi).
/// - Dairenin kenarında çıkış (Exit) işareti ve keşfedilen alanda yakın düşman sinyalleri gösterir.
/// </summary>
public class M10Minimap : MonoBehaviour
{
    public static M10Minimap Instance { get; private set; }

    [Header("Mini Harita Ayarları")]
    [SerializeField] private bool startVisible = true;
    [SerializeField] private float revealRadiusMeters = 15.0f;
    [SerializeField] private float viewRangeCells = 7.5f;
    [SerializeField] private int mapSizePx = 198;

    private const int TexSize = 180;

    private bool isVisible = true;
    private char[,] grid;
    private bool[,] explored;
    private int rows;
    private int cols;
    private float cellSize = 3f;
    private bool mapParsed = false;

    private Transform playerTransform;
    private Transform exitTransform;
    private Texture2D radarTex;
    private Color32[] pixels;
    private Texture2D dotTex;
    private Texture2D playerArrowTex;
    private float redrawTimer = 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    public static M10Minimap EnsureInstance()
    {
        if (Instance != null) return Instance;

        M10Minimap existing = FindFirstObjectByType<M10Minimap>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject go = new GameObject("M10Minimap");
        Instance = go.AddComponent<M10Minimap>();
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        isVisible = startVisible;
    }

    void Start()
    {
        TryParseMap();
        InitTexture();
        FindRefs();
    }

    private void InitTexture()
    {
        if (radarTex == null)
        {
            radarTex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            radarTex.wrapMode = TextureWrapMode.Clamp;
            radarTex.filterMode = FilterMode.Bilinear;
            pixels = new Color32[TexSize * TexSize];
        }
        if (dotTex == null)
        {
            dotTex = MakeCircleTex(24, Color.white);
        }
        if (playerArrowTex == null)
        {
            playerArrowTex = MakePlayerChevronTex(24);
        }
    }

    private static Texture2D MakeCircleTex(int size, Color col)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) * 0.5f;
        float r2 = c * c;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d2 = (x - c) * (x - c) + (y - c) * (y - c);
                float a = d2 <= r2 ? Mathf.Clamp01((r2 - d2) / Mathf.Max(1f, size * 0.7f)) : 0f;
                t.SetPixel(x, y, new Color(col.r, col.g, col.b, a));
            }
        }
        t.Apply();
        return t;
    }

    private static Texture2D MakePlayerChevronTex(int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) * 0.5f;
        Color clear = new Color(0f, 0f, 0f, 0f);
        for (int y = 0; y < size; y++)
        {
            float ny = (y - c) / c; // +1 = yukarı (yüksek y GUI koordinatında alttır ama Texture2D alt->üst)
            for (int x = 0; x < size; x++)
            {
                float nx = Mathf.Abs(x - c) / c;
                // Yukarı bakan keskin üçgen ok
                bool inside = ny >= -0.55f && ny <= 0.85f && nx <= (0.85f - ny) * 0.62f;
                bool notch = ny < -0.25f && nx < (-0.25f - ny) * 0.85f;
                if (inside && !notch)
                {
                    t.SetPixel(x, y, new Color(0.28f, 0.94f, 1f, 1f));
                }
                else
                {
                    t.SetPixel(x, y, clear);
                }
            }
        }
        t.Apply();
        return t;
    }

    private void TryParseMap()
    {
        if (mapParsed) return;

        MapGenerator gen = FindFirstObjectByType<MapGenerator>();
        if (gen == null || string.IsNullOrEmpty(gen.mapText)) return;

        cellSize = gen.cellSize > 0.1f ? gen.cellSize : 3f;
        string[] rawLines = gen.mapText.Replace("\r", "").Split('\n');

        var parsedRows = new System.Collections.Generic.List<char[]>();
        int maxC = 0;
        foreach (string line in rawLines)
        {
            string trimmed = line.Trim();
            if (string.IsNullOrEmpty(trimmed)) continue;
            string[] tokens = trimmed.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0) continue;

            char[] rowArr = new char[tokens.Length];
            for (int c = 0; c < tokens.Length; c++)
            {
                rowArr[c] = tokens[c][0];
            }
            if (rowArr.Length > maxC) maxC = rowArr.Length;
            parsedRows.Add(rowArr);
        }

        if (parsedRows.Count == 0 || maxC == 0) return;

        rows = parsedRows.Count;
        cols = maxC;
        grid = new char[rows, cols];
        explored = new bool[rows, cols];

        for (int r = 0; r < rows; r++)
        {
            char[] src = parsedRows[r];
            for (int c = 0; c < cols; c++)
            {
                grid[r, c] = c < src.Length ? src[c] : '█';
            }
        }

        mapParsed = true;
    }

    private void FindRefs()
    {
        if (playerTransform == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }
        if (exitTransform == null)
        {
            Map10Finish fin = FindFirstObjectByType<Map10Finish>();
            if (fin != null) exitTransform = fin.transform;
        }
    }

    void Update()
    {
        if (!Application.isPlaying) return;

        if (!M10Round.Stopped && !Map10Finish.IsLevelFinished &&
            Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
        {
            isVisible = !isVisible;
        }

        if (!mapParsed) TryParseMap();
        if (playerTransform == null || exitTransform == null) FindRefs();
        if (!mapParsed || playerTransform == null) return;

        RevealAroundPlayer();

        if (isVisible)
        {
            redrawTimer -= Time.deltaTime;
            if (redrawTimer <= 0f)
            {
                redrawTimer = 0.045f; // Akıcı ~22 FPS güncelleme
                RedrawRadarTexture();
            }
        }
    }

    private void RevealAroundPlayer()
    {
        float pColF = playerTransform.position.x / cellSize;
        float pRowF = -playerTransform.position.z / cellSize;
        int pCol = Mathf.RoundToInt(pColF);
        int pRow = Mathf.RoundToInt(pRowF);

        if (pRow >= 0 && pRow < rows && pCol >= 0 && pCol < cols)
        {
            explored[pRow, pCol] = true;
        }

        // Açık koridor boyunca ~15m ileriyi ve bitiş duvarlarını işle (çıkmaz yol uzaktan görünsün)
        int cellRadius = Mathf.CeilToInt(revealRadiusMeters / cellSize) + 1;
        for (int r = pRow - cellRadius; r <= pRow + cellRadius; r++)
        {
            if (r < 0 || r >= rows) continue;
            for (int c = pCol - cellRadius; c <= pCol + cellRadius; c++)
            {
                if (c < 0 || c >= cols) continue;
                if (explored[r, c]) continue;

                float distM = Vector2.Distance(new Vector2(pColF, pRowF), new Vector2(c, r)) * cellSize;
                if (distM > revealRadiusMeters) continue;

                if (HasGridLineOfSight(pRow, pCol, r, c))
                {
                    explored[r, c] = true;
                }
            }
        }

        // Keşfedilen koridor hücrelerinin hemen bitişiğindeki çerçeve duvarlarını da aç ki
        // koridorun şekli ve çıkmaz sonu net okunsun
        int[] dr = { -1, 1, 0, 0 };
        int[] dc = { 0, 0, -1, 1 };
        for (int r = Mathf.Max(0, pRow - cellRadius); r <= Mathf.Min(rows - 1, pRow + cellRadius); r++)
        {
            for (int c = Mathf.Max(0, pCol - cellRadius); c <= Mathf.Min(cols - 1, pCol + cellRadius); c++)
            {
                if (!explored[r, c] || grid[r, c] == '█') continue;
                for (int k = 0; k < 4; k++)
                {
                    int nr = r + dr[k];
                    int nc = c + dc[k];
                    if (nr >= 0 && nr < rows && nc >= 0 && nc < cols && grid[nr, nc] == '█')
                    {
                        explored[nr, nc] = true;
                    }
                }
            }
        }
    }

    private bool HasGridLineOfSight(int r0, int c0, int r1, int c1)
    {
        int steps = Mathf.Max(Mathf.Abs(r1 - r0), Mathf.Abs(c1 - c0)) * 3;
        if (steps <= 1) return true;

        for (int s = 1; s < steps; s++)
        {
            float t = (float)s / steps;
            int cr = Mathf.RoundToInt(Mathf.Lerp(r0, r1, t));
            int cc = Mathf.RoundToInt(Mathf.Lerp(c0, c1, t));
            if (cr == r1 && cc == c1) return true;
            if (cr < 0 || cr >= rows || cc < 0 || cc >= cols) return false;
            if (grid[cr, cc] == '█')
            {
                explored[cr, cc] = true; // Işının çarptığı duvarın kendisi görünsün, arkası gizli kalsın
                return false;
            }
        }
        return true;
    }

    private void GetLookAxes(out Vector3 flatForward, out Vector3 flatRight)
    {
        Transform camTr = Camera.main != null ? Camera.main.transform : playerTransform;
        flatForward = camTr.forward;
        flatForward.y = 0f;
        if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;
        flatForward.Normalize();

        flatRight = new Vector3(flatForward.z, 0f, -flatForward.x);
    }

    private void RedrawRadarTexture()
    {
        if (radarTex == null || pixels == null) return;

        GetLookAxes(out Vector3 flatFwd, out Vector3 flatRight);
        Vector3 pPos = playerTransform.position;

        float half = (TexSize - 1) * 0.5f;
        float outerR = half;
        float bezelInnerR = half - 4.0f;
        float midRingR = bezelInnerR * 0.62f;
        float innerRingR = bezelInnerR * 0.30f;

        Color32 cTransparent = new Color32(0, 0, 0, 0);
        Color32 cBezelDark = new Color32(36, 8, 12, 255);
        Color32 cBezelGlow = new Color32(220, 42, 34, 255);
        Color32 cFog = new Color32(7, 4, 8, 242);
        Color32 cWallBase = new Color32(138, 34, 28, 250);
        Color32 cWallEdge = new Color32(198, 62, 42, 255);
        Color32 cPath = new Color32(36, 26, 32, 238);
        Color32 cDoor = new Color32(235, 178, 42, 250);
        Color32 cExitCell = new Color32(42, 225, 105, 255);
        Color32 cTree = new Color32(248, 132, 24, 255);

        for (int py = 0; py < TexSize; py++)
        {
            float dy = py - half;
            float ny = dy / bezelInnerR;
            for (int px = 0; px < TexSize; px++)
            {
                float dx = px - half;
                float nx = dx / bezelInnerR;
                float distPx = Mathf.Sqrt(dx * dx + dy * dy);

                int idx = py * TexSize + px;
                if (distPx > outerR)
                {
                    pixels[idx] = cTransparent;
                    continue;
                }

                // Çift katmanlı metalik/kanlı dış çerçeve halkası
                if (distPx >= bezelInnerR)
                {
                    float t = (distPx - bezelInnerR) / Mathf.Max(0.1f, outerR - bezelInnerR);
                    bool glowLine = t > 0.25f && t < 0.72f;
                    pixels[idx] = glowLine ? cBezelGlow : cBezelDark;
                    continue;
                }

                // Dünya hücresi örnekleme
                Vector3 worldPos = pPos + flatFwd * (ny * viewRangeCells * cellSize) + flatRight * (nx * viewRangeCells * cellSize);
                float colF = worldPos.x / cellSize;
                float rowF = -worldPos.z / cellSize;
                int c = Mathf.RoundToInt(colF);
                int r = Mathf.RoundToInt(rowF);

                Color col;
                if (r < 0 || r >= rows || c < 0 || c >= cols || !explored[r, c])
                {
                    col = cFog;
                }
                else
                {
                    char cell = grid[r, c];
                    if (cell == '█')
                    {
                        float cellEdge = Mathf.Max(Mathf.Abs(colF - c), Mathf.Abs(rowF - r));
                        col = cellEdge > 0.36f ? cWallEdge : cWallBase;
                    }
                    else if (cell == 'D') col = cDoor;
                    else if (cell == 'E') col = cExitCell;
                    else if (cell == 'm' || cell == 'l' || cell == 'p')
                    {
                        float dCell = Mathf.Sqrt((colF - c) * (colF - c) + (rowF - r) * (rowF - r));
                        col = dCell < 0.24f ? cTree : cPath;
                    }
                    else
                    {
                        col = cPath;
                    }
                }

                // Ön bakış yönü (yukarı) yarı saydam kan/kehribar görüş konisi
                if (dy > 2f && Mathf.Abs(dx) < dy * 0.52f && distPx < bezelInnerR * 0.92f)
                {
                    float fade = 1f - (distPx / (bezelInnerR * 0.92f));
                    col = Color.Lerp(col, new Color(0.85f, 0.22f, 0.14f, 1f), fade * 0.18f);
                }

                // İnce radar halkaları ve artı çizgileri
                if (Mathf.Abs(distPx - midRingR) < 0.65f || Mathf.Abs(distPx - innerRingR) < 0.65f ||
                    Mathf.Abs(dx) < 0.55f || Mathf.Abs(dy) < 0.55f)
                {
                    col = Color.Lerp(col, new Color(0.72f, 0.16f, 0.16f, 1f), 0.28f);
                }

                // Kenara doğru hafif koyu vinyet
                float radialRatio = distPx / bezelInnerR;
                if (radialRatio > 0.78f)
                {
                    float vig = (radialRatio - 0.78f) / 0.22f;
                    col = Color.Lerp(col, new Color(0.03f, 0.01f, 0.02f, 1f), vig * 0.55f);
                }

                pixels[idx] = col;
            }
        }

        radarTex.SetPixels32(pixels);
        radarTex.Apply(false);
    }

    void OnGUI()
    {
        if (!Application.isPlaying || M10Round.Stopped || Map10Finish.IsLevelFinished) return;
        if (M10AudioManager.IsSettingsOpen) return;

        InitTexture();

        float margin = 20f;
        if (!isVisible)
        {
            Texture2D hintBg = M10HudStyle.GetChamferedPanel(
                "minimap_hint", 142, 34, 10,
                new Color(0.14f, 0.03f, 0.05f, 0.90f),
                new Color(0.05f, 0.02f, 0.03f, 0.95f),
                new Color(0.85f, 0.16f, 0.14f, 0.96f),
                new Color(1f, 0.35f, 0.14f, 1f),
                true, true
            );
            float hx = Screen.width - 142f - margin;
            float hy = Screen.height - 34f - margin;
            GUI.DrawTexture(new Rect(hx, hy, 142f, 34f), hintBg);

            GUIStyle hint = new GUIStyle(GUI.skin.label);
            hint.fontSize = 12;
            hint.fontStyle = FontStyle.Bold;
            hint.alignment = TextAnchor.MiddleCenter;
            hint.normal.textColor = new Color(1f, 0.85f, 0.45f);
            GUI.Label(new Rect(hx + 4f, hy, 134f, 34f), "[M] HARİTA AÇ", hint);
            return;
        }

        float rx = Screen.width - mapSizePx - margin;
        float ry = Screen.height - mapSizePx - margin - 20f;

        if (radarTex != null)
        {
            GUI.DrawTexture(new Rect(rx, ry, mapSizePx, mapSizePx), radarTex);
        }

        float cx = rx + mapSizePx * 0.5f;
        float cy = ry + mapSizePx * 0.5f;
        float pxPerMeter = (mapSizePx * 0.5f - 5f) / (viewRangeCells * cellSize);

        GetLookAxes(out Vector3 flatFwd, out Vector3 flatRight);
        Color prev = GUI.color;

        // Keşfedilmiş hücrelerdeki yakın düşmanları nabız atan kırmızı tehlike noktası olarak çiz
        if (playerTransform != null && dotTex != null && mapParsed)
        {
            float enemyPulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 7f);
            Map10Enemy[] enemies = FindObjectsByType<Map10Enemy>(FindObjectsSortMode.None);
            foreach (Map10Enemy e in enemies)
            {
                if (e == null || !e.gameObject.activeInHierarchy) continue;
                Vector3 delta = e.transform.position - playerTransform.position;
                delta.y = 0f;
                if (delta.magnitude > viewRangeCells * cellSize * 0.92f) continue;

                int ec = Mathf.RoundToInt(e.transform.position.x / cellSize);
                int er = Mathf.RoundToInt(-e.transform.position.z / cellSize);
                if (er < 0 || er >= rows || ec < 0 || ec >= cols || !explored[er, ec]) continue;

                float up = Vector3.Dot(delta, flatFwd);
                float right = Vector3.Dot(delta, flatRight);
                float ex = cx + right * pxPerMeter;
                float ey = cy - up * pxPerMeter;

                GUI.color = new Color(1f, 0.14f, 0.12f, enemyPulse);
                GUI.DrawTexture(new Rect(ex - 4.5f, ey - 4.5f, 9f, 9f), dotTex);
            }
        }

        // Merkezde parlak camgöbeği oyuncu yön oku (daima yukarı)
        if (playerArrowTex != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(cx - 8f, cy - 8f, 16f, 16f), playerArrowTex);
        }

        // Çıkış (Exit) yönü işareti: dairenin kenarında bakış yönüne göre döner
        if (playerTransform != null && exitTransform != null && dotTex != null)
        {
            Vector3 toExit = exitTransform.position - playerTransform.position;
            toExit.y = 0f;

            if (toExit.sqrMagnitude > 0.01f)
            {
                float up = Vector3.Dot(toExit, flatFwd);
                float right = Vector3.Dot(toExit, flatRight);
                Vector2 dir = new Vector2(right, up).normalized;

                float rimR = mapSizePx * 0.5f - 9f;
                float ex = cx + dir.x * rimR;
                float ey = cy - dir.y * rimR;

                float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * 5f);
                GUI.color = new Color(0.15f, 1f, 0.45f, pulse * 0.45f);
                GUI.DrawTexture(new Rect(ex - 11f, ey - 11f, 22f, 22f), dotTex);

                GUI.color = new Color(0.18f, 1f, 0.48f, 1f);
                GUI.DrawTexture(new Rect(ex - 7.5f, ey - 7.5f, 15f, 15f), dotTex);

                GUIStyle exitLbl = new GUIStyle(GUI.skin.label);
                exitLbl.fontSize = 9;
                exitLbl.fontStyle = FontStyle.Bold;
                exitLbl.alignment = TextAnchor.MiddleCenter;
                exitLbl.normal.textColor = Color.black;
                GUI.color = Color.white;
                GUI.Label(new Rect(ex - 8f, ey - 8f, 16f, 16f), "Ç", exitLbl);
            }
        }
        GUI.color = prev;

        // Alt etiket
        Texture2D footerBg = M10HudStyle.GetChamferedPanel(
            "minimap_footer", 198, 22, 7,
            new Color(0.14f, 0.03f, 0.05f, 0.88f),
            new Color(0.05f, 0.02f, 0.03f, 0.94f),
            new Color(0.82f, 0.16f, 0.14f, 0.92f),
            new Color(1f, 0.35f, 0.14f, 1f),
            false, false
        );
        GUI.DrawTexture(new Rect(rx, ry + mapSizePx + 2f, mapSizePx, 20f), footerBg);

        GUIStyle footer = new GUIStyle(GUI.skin.label);
        footer.fontSize = 10;
        footer.fontStyle = FontStyle.Bold;
        footer.alignment = TextAnchor.MiddleCenter;
        footer.normal.textColor = new Color(1f, 0.84f, 0.50f, 0.96f);
        GUI.Label(new Rect(rx, ry + mapSizePx + 2f, mapSizePx, 20f), "[M] RADAR  |  Ç: ÇIKIŞ  |  ●: TEHLİKE", footer);
    }
}
