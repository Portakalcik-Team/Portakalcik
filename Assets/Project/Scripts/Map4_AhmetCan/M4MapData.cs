using System.Collections.Generic;
using UnityEngine;

// Map4'ün ızgarası (Seviye 4 "Artı Kesişim"): hem kurulum menüleri hem oyun sırasında canavarlar kullanır.
// Hücre (satır, sütun) → dünya: x = sütun × Cell, z = −satır × Cell. Yol bulma 4 yönlü BFS ile yapılır.
public static class M4MapData
{
    public const float Cell = 3.12f;         // 20 × 3.12 = 62.4 m

    // Ortada artı şeklinde ana yol; çıkışa canavarsız bir yol var (kontrol edildi).
    // 1 Diken · 2 Yarasa · 3 Tilki · p ağaç · S giriş · E çıkış
    public static readonly string[] Map =
    {
        "█ █ █ █ █ █ █ █ █ █ █ █ █ █ █ █ █ █ █ █",
        "█ S █ . . . . . . . . . █ p . . . . █ █",
        "█ . █ █ █ . █ . █ . █ . █ █ █ 1 █ . █ █",
        "█ . . . . . . . █ . █ . . . . . █ . █ █",
        "█ █ █ █ █ █ █ █ █ . █ █ █ █ █ █ █ . █ █",
        "█ . . . . . . . . . . . . . 1 . █ . █ █",
        "█ . █ . █ █ █ . █ . █ █ █ . █ . █ . █ █",
        "█ . █ . █ p . . . . . . . . █ p █ . █ █",
        "█ . █ 1 █ █ █ █ █ . █ . █ █ █ █ █ . █ █",
        "█ . . . . . . . . . . . . . . . . . █ █",
        "█ . █ █ █ █ █ . █ . █ . █ . █ █ █ . █ █",
        "█ . █ . . . . . . . █ 3 █ . █ p . . █ █",
        "█ . █ . █ . █ █ █ . █ . █ . █ █ █ . █ █",
        "█ . █ p █ . . . █ . █ . █ . . . █ . █ █",
        "█ . █ █ █ . █ . █ . █ . █ █ █ . █ . █ █",
        "█ . 3 . █ . █ . █ . █ . . 2 █ . █ . █ █",
        "█ █ █ . █ . █ . █ . █ . █ . █ . █ . █ █",
        "█ . . . . 2 █ . █ . . . █ . . . . . . E",
        "█ █ █ █ █ █ █ █ █ █ █ █ █ █ █ █ █ █ █ █",
        "█ █ █ █ █ █ █ █ █ █ █ █ █ █ █ █ █ █ █ █",
    };

    private static string[][] cells;

    private static string[][] Cells
    {
        get
        {
            if (cells == null)
            {
                cells = new string[Map.Length][];
                for (int r = 0; r < Map.Length; r++) cells[r] = Map[r].Split(' ');
            }
            return cells;
        }
    }

    public static bool Walkable(Vector2Int cell)   // x = sütun, y = satır
    {
        string[][] c = Cells;
        return cell.y >= 0 && cell.y < c.Length && cell.x >= 0 && cell.x < c[cell.y].Length && c[cell.y][cell.x] != "█";
    }

    public static Vector2Int CellOf(Vector3 world)
    {
        return new Vector2Int(Mathf.RoundToInt(world.x / Cell), Mathf.RoundToInt(-world.z / Cell));
    }

    public static Vector3 Center(Vector2Int cell, float y)
    {
        return new Vector3(cell.x * Cell, y, -cell.y * Cell);
    }

    private static readonly Vector2Int[] Dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    // from'dan to'ya en kısa hücre yolu (from hariç, to dahil); yol yoksa null
    public static List<Vector2Int> Path(Vector2Int from, Vector2Int to)
    {
        if (!Walkable(from) || !Walkable(to)) return null;
        Dictionary<Vector2Int, Vector2Int> came = new Dictionary<Vector2Int, Vector2Int> { [from] = from };
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(from);
        while (queue.Count > 0)
        {
            Vector2Int cur = queue.Dequeue();
            if (cur == to) break;
            foreach (Vector2Int d in Dirs)
            {
                Vector2Int next = cur + d;
                if (Walkable(next) && !came.ContainsKey(next)) { came[next] = cur; queue.Enqueue(next); }
            }
        }
        if (!came.ContainsKey(to)) return null;
        List<Vector2Int> path = new List<Vector2Int>();
        for (Vector2Int c = to; c != from; c = came[c]) path.Add(c);
        path.Reverse();
        return path;
    }

    // home'dan en fazla radius adımda varılan hücreler (canavarın gezinme alanı)
    public static List<Vector2Int> Area(Vector2Int home, int radius)
    {
        Dictionary<Vector2Int, int> dist = new Dictionary<Vector2Int, int> { [home] = 0 };
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(home);
        while (queue.Count > 0)
        {
            Vector2Int cur = queue.Dequeue();
            if (dist[cur] >= radius) continue;
            foreach (Vector2Int d in Dirs)
            {
                Vector2Int next = cur + d;
                if (Walkable(next) && !dist.ContainsKey(next)) { dist[next] = dist[cur] + 1; queue.Enqueue(next); }
            }
        }
        return new List<Vector2Int>(dist.Keys);
    }
}
