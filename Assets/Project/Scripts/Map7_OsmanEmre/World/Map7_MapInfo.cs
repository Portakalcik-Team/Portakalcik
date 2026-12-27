using System.Collections.Generic;
using UnityEngine;

// Haritanın metnini (MapGenerator.mapText) bir ızgara olarak okur. Tasarım dökümanındaki "korunan ağaç" kuralını
// (bir ağaca ancak bir canavarın bulunduğu koridordan geçilerek ulaşılıyorsa) ızgara üzerinde hesaplar,
// böylece harita değişse bile ağaç verimleri otomatik doğru çıkar.
public class Map7_MapInfo
{
    public char[,] cells;
    public int rows;
    public int cols;
    public float cellSize = 3f;

    public static Map7_MapInfo Parse(string text, float cellSize)
    {
        List<string[]> lines = new List<string[]>();
        int maxCols = 0;
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            string[] tokens = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0) continue;
            lines.Add(tokens);
            maxCols = Mathf.Max(maxCols, tokens.Length);
        }

        Map7_MapInfo info = new Map7_MapInfo();
        info.rows = lines.Count;
        info.cols = maxCols;
        info.cellSize = cellSize;
        info.cells = new char[info.rows, info.cols];
        for (int r = 0; r < info.rows; r++)
            for (int c = 0; c < info.cols; c++)
                info.cells[r, c] = c < lines[r].Length ? lines[r][c][0] : '\u2588';
        return info;
    }

    public bool InRange(int r, int c) { return r >= 0 && c >= 0 && r < rows && c < cols; }
    public bool IsWall(int r, int c) { return !InRange(r, c) || cells[r, c] == '\u2588'; }
    public static bool IsMonster(char ch) { return ch >= '1' && ch <= '5'; }

    public Vector3 CellToWorld(int r, int c)
    {
        return new Vector3(c * cellSize, 0f, -r * cellSize);
    }

    public bool Find(char ch, out int row, out int col)
    {
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                if (cells[r, c] == ch) { row = r; col = c; return true; }
        row = -1; col = -1;
        return false;
    }

    public static string MonsterKey(char ch)
    {
        switch (ch)
        {
            case '1': return "DikenBocegi";
            case '2': return "GolgeYarasa";
            case '3': return "OrmanTilkisi";
            case '4': return "KokGolemi";
            default: return "LabirentMuhafiz";
        }
    }

    // BFS: duvarlar ve (istenirse) canavar hücreleri engel. Başlangıç hücresi her zaman girilebilir.
    public bool[,] Flood(int startR, int startC, bool monstersBlock)
    {
        bool[,] seen = new bool[rows, cols];
        Queue<Vector2Int> q = new Queue<Vector2Int>();
        seen[startR, startC] = true;
        q.Enqueue(new Vector2Int(startR, startC));
        int[] dr = { 1, -1, 0, 0 };
        int[] dc = { 0, 0, 1, -1 };
        while (q.Count > 0)
        {
            Vector2Int p = q.Dequeue();
            for (int i = 0; i < 4; i++)
            {
                int nr = p.x + dr[i], nc = p.y + dc[i];
                if (IsWall(nr, nc) || seen[nr, nc]) continue;
                if (monstersBlock && IsMonster(cells[nr, nc])) continue;
                seen[nr, nc] = true;
                q.Enqueue(new Vector2Int(nr, nc));
            }
        }
        return seen;
    }

    // Her ağaç hücresi (satır, sütun) için verim: korunan ağaç = bekçileri öldürmek için gereken portakal + 2,
    // kalan portakal serbest ağaçlara eşit dağıtılır. Seviyenin toplamı değişmez.
    public Dictionary<Vector2Int, int> TreeYields(int level, int totalOranges)
    {
        Dictionary<Vector2Int, int> result = new Dictionary<Vector2Int, int>();

        int sr, sc;
        if (!Find('S', out sr, out sc)) return result;
        bool[,] reach = Flood(sr, sc, true);

        List<Vector2Int> trees = new List<Vector2Int>();
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                if (cells[r, c] == 'p') trees.Add(new Vector2Int(r, c));

        List<Vector2Int> free = new List<Vector2Int>();
        Dictionary<string, List<Vector2Int>> groups = new Dictionary<string, List<Vector2Int>>();
        Dictionary<string, int> groupNeed = new Dictionary<string, int>();

        int[] dr = { 1, -1, 0, 0 };
        int[] dc = { 0, 0, 1, -1 };

        foreach (Vector2Int t in trees)
        {
            if (reach[t.x, t.y]) { free.Add(t); continue; }

            bool[,] comp = Flood(t.x, t.y, true);
            List<string> guardIds = new List<string>();
            int need = 2;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    if (!IsMonster(cells[r, c])) continue;
                    bool nearComp = false, nearReach = false;
                    for (int i = 0; i < 4; i++)
                    {
                        int nr = r + dr[i], nc = c + dc[i];
                        if (!InRange(nr, nc)) continue;
                        if (comp[nr, nc]) nearComp = true;
                        if (reach[nr, nc]) nearReach = true;
                    }
                    if (!nearComp || !nearReach) continue;
                    guardIds.Add(r + "_" + c);
                    need += Mathf.CeilToInt(Map7_Monster.MaxHpFor(MonsterKey(cells[r, c]), level) / 3f);
                }

            if (guardIds.Count == 0) { free.Add(t); continue; }

            guardIds.Sort();
            string key = string.Join(",", guardIds);
            if (!groups.ContainsKey(key)) { groups[key] = new List<Vector2Int>(); groupNeed[key] = need; }
            groups[key].Add(t);
        }

        int guardedSum = 0;
        foreach (KeyValuePair<string, List<Vector2Int>> g in groups)
        {
            int need = groupNeed[g.Key];
            guardedSum += need;
            int each = need / g.Value.Count;
            int rest = need % g.Value.Count;
            for (int i = 0; i < g.Value.Count; i++) result[g.Value[i]] = each + (i < rest ? 1 : 0);
        }

        if (free.Count > 0)
        {
            int freeTotal = Mathf.Max(0, totalOranges - guardedSum);
            int each = freeTotal / free.Count;
            int rest = freeTotal % free.Count;
            for (int i = 0; i < free.Count; i++) result[free[i]] = each + (i < rest ? 1 : 0);
        }
        return result;
    }
}
