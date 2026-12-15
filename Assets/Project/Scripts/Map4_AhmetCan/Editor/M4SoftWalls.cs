using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Map4 · Yumuşak duvarlar: hücre hücre dizilmiş 3.12 m'lik küplerin yerine tek parça, organik bir duvar modeli üretir.
//   1. Haritanın duvar/yol ızgarası ince örneklenir (hücre başına 8 örnek) ve bulanıklaştırılır:
//      dış köşeler yuvarlanır, iç köşeler kavisle dolar; düz duvarlar yerinde kalır, koridor genişliği değişmez.
//   2. Hafif gürültü eklenir: duvar yüzü kerpiç gibi dalgalanır, üst kenar 3.3–3.7 m arasında iner çıkar.
//   3. Marching squares ile üst yüz ve yan yüzler çıkarılır; doku duvar boyunca kesintisiz akar.
// Zemin de tek parça olur (yuvarlanan köşelerin altında boşluk kalmasın). Eski küpler ve yol karoları silinmez, gizlenir.
public static class M4SoftWalls
{
    private const float Cell = M4FinalMapSetup.Cell;
    private const int PerCell = 8;                      // hücre başına örnek: 3.12 / 8 = 0.39 m
    private const float WallHeight = 3.5f;
    private const float FloorTop = 0.05f;               // eski yol karolarının üst yüzü
    private const string MeshDir = "Assets/Map4ACM/CS_Tema/Generated";

    private static float[,] field;
    private static int n;                               // örnek sayısı (bir eksende)
    private static float step, x0, z0;

    [MenuItem("Tools/Map4/Duvarları Yumuşat")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject generated = GameObject.Find("LevelBuilder/GeneratedMap");
        if (EditorApplication.isPlaying || scene.name != "Map_4" || generated == null || generated.transform.Find("Walls") == null)
        {
            EditorUtility.DisplayDialog("Yumuşak Duvarlar", "Play modundan çık, Map_4'ü aç ve önce Final Harita Kur'u çalıştır.", "Tamam");
            return;
        }
        Transform walls = generated.transform.Find("Walls");
        Transform paths = generated.transform.Find("Paths");
        Material wallMat = FirstMaterial(walls);
        Material floorMat = FirstMaterial(paths);

        BuildField();
        Mesh wallMesh = SaveMesh(BuildWallMesh(), "M4_YumusakDuvar");
        Mesh floorMesh = SaveMesh(BuildFloorMesh(), "M4_Zemin");

        Undo.SetCurrentGroupName("Map4 Yumuşak Duvarlar");
        int undoGroup = Undo.GetCurrentGroup();

        GameObject soft = Replace(generated.transform, "SoftWalls", wallMesh, wallMat);
        Undo.AddComponent<MeshCollider>(soft).sharedMesh = wallMesh;

        GameObject floor = Replace(generated.transform, "Floor", floorMesh, floorMat);
        int ground = LayerMask.NameToLayer("Ground");
        if (ground >= 0) floor.layer = ground;                  // zıplama zemini bu katmanda arar
        BoxCollider box = Undo.AddComponent<BoxCollider>(floor);
        float size = n * step;
        box.center = new Vector3(-Cell / 2f + size / 2f, 0f, Cell / 2f - size / 2f);   // üst yüzü 0.05'te
        box.size = new Vector3(size, 0.1f, size);

        foreach (Transform old in new[] { walls, paths })
        {
            Undo.RecordObject(old.gameObject, "Gizle");
            old.gameObject.SetActive(false);
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Map4 duvarları yumuşatıldı: " + wallMesh.vertexCount + " köşe, " + wallMesh.triangles.Length / 3 + " üçgen. Ctrl+S ile kaydet.");
    }

    // ---------- Alan: 1 = duvar, 0 = yol, sınır 0.5 ----------

    private static void BuildField()
    {
        string[][] map = new string[M4FinalMapSetup.Map.Length][];
        for (int r = 0; r < map.Length; r++) map[r] = M4FinalMapSetup.Map[r].Split(' ');

        n = map.Length * PerCell;
        step = Cell / PerCell;
        x0 = -Cell / 2f + step / 2f;     // örnekler ince hücrelerin ortasında
        z0 = Cell / 2f - step / 2f;

        float[,] occ = new float[n, n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                occ[i, j] = map[j / PerCell][i / PerCell] == "█" ? 1f : 0f;

        // iki kez kutu bulanıklığı (±1 örnek) ≈ 0.5 m yarıçaplı yuvarlak köşeler
        field = Blur(Blur(occ));
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                float x = x0 + i * step, z = z0 - j * step;
                field[i, j] += (Mathf.PerlinNoise(x * 0.45f + 5.1f, z * 0.45f + 9.7f) - 0.5f) * 0.1f;   // ±8 cm dalga
            }
    }

    private static float[,] Blur(float[,] src)
    {
        float[,] dst = new float[n, n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                float sum = 0f;
                for (int di = -1; di <= 1; di++)
                    for (int dj = -1; dj <= 1; dj++)
                    {
                        int a = i + di, b = j + dj;
                        sum += a < 0 || b < 0 || a >= n || b >= n ? 1f : src[a, b];   // harita dışı duvar sayılır
                    }
                dst[i, j] = sum / 9f;
            }
        return dst;
    }

    private static float Sample(float x, float z)
    {
        float fi = Mathf.Clamp((x - x0) / step, 0f, n - 1.001f);
        float fj = Mathf.Clamp((z0 - z) / step, 0f, n - 1.001f);
        int i = (int)fi, j = (int)fj;
        float u = fi - i, v = fj - j;
        return Mathf.Lerp(Mathf.Lerp(field[i, j], field[i + 1, j], u), Mathf.Lerp(field[i, j + 1], field[i + 1, j + 1], u), v);
    }

    // Duvarın dışına bakan yatay yön (alan duvarın içinde büyük olduğu için eğimin tersi)
    private static Vector3 Outward(Vector3 p)
    {
        float d = step * 0.5f;
        Vector3 g = new Vector3(Sample(p.x + d, p.z) - Sample(p.x - d, p.z), 0f, Sample(p.x, p.z + d) - Sample(p.x, p.z - d));
        return g.sqrMagnitude > 1e-10f ? -g.normalized : Vector3.forward;
    }

    private static float Height(float x, float z)
    {
        return WallHeight + (Mathf.PerlinNoise(x * 0.15f + 3.7f, z * 0.15f + 1.3f) * 2f - 1f) * 0.2f;
    }

    // ---------- Duvar modeli ----------

    private struct Segment { public long a, b; }   // iki kesişim noktasının anahtarı

    private static Mesh BuildWallMesh()
    {
        Dictionary<long, Vector3> points = new Dictionary<long, Vector3>();   // anahtar → yer (köşe ya da kesişim)
        Dictionary<long, int> capIndex = new Dictionary<long, int>();
        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();
        List<Segment> segments = new List<Segment>();

        // kare köşeleri yukarıdan bakınca saat yönünün tersine: sol-alt, sağ-alt, sağ-üst, sol-üst
        int[] ci = { 0, 1, 1, 0 }, cj = { 1, 1, 0, 0 };
        List<long> poly = new List<long>(8);
        for (int i = 0; i < n - 1; i++)
            for (int j = 0; j < n - 1; j++)
            {
                poly.Clear();
                long pendingExit = -1, firstEnter = -1;
                for (int k = 0; k < 4; k++)
                {
                    int ai = i + ci[k], aj = j + cj[k], bi = i + ci[(k + 1) % 4], bj = j + cj[(k + 1) % 4];
                    bool aIn = field[ai, aj] >= 0.5f, bIn = field[bi, bj] >= 0.5f;
                    if (aIn) poly.Add(CornerKey(ai, aj, points));
                    if (aIn == bIn) continue;

                    long cross = CrossKey(ai, aj, bi, bj, points);
                    poly.Add(cross);
                    if (aIn) pendingExit = cross;                                   // duvardan çıkış
                    else if (pendingExit >= 0) { segments.Add(new Segment { a = pendingExit, b = cross }); pendingExit = -1; }
                    else firstEnter = cross;
                }
                if (pendingExit >= 0 && firstEnter >= 0) segments.Add(new Segment { a = pendingExit, b = firstEnter });

                // üst yüz: içerideki çokgeni yelpaze gibi üçgenle
                for (int k = 1; k + 1 < poly.Count; k++)
                    CapTriangle(poly[0], poly[k], poly[k + 1], points, capIndex, verts, norms, uvs, tris);
            }

        AddSides(segments, points, verts, norms, uvs, tris);

        Mesh mesh = new Mesh { name = "M4_YumusakDuvar", indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }

    private static long CornerKey(int i, int j, Dictionary<long, Vector3> points)
    {
        long key = ((long)i * 10000 + j) * 4;
        if (!points.ContainsKey(key))
        {
            float x = x0 + i * step, z = z0 - j * step;
            points[key] = new Vector3(x, Height(x, z), z);
        }
        return key;
    }

    // Kenar her zaman küçük indeksten büyüğe hesaplanır: komşu iki kare aynı noktayı bulur.
    private static long CrossKey(int ai, int aj, int bi, int bj, Dictionary<long, Vector3> points)
    {
        if (bi < ai || bj < aj) { (ai, bi) = (bi, ai); (aj, bj) = (bj, aj); }
        long key = ((long)ai * 10000 + aj) * 4 + (ai != bi ? 1 : 2);
        if (!points.ContainsKey(key))
        {
            float fa = field[ai, aj], fb = field[bi, bj];
            float t = Mathf.Clamp01((0.5f - fa) / (fb - fa));
            float x = x0 + Mathf.Lerp(ai, bi, t) * step, z = z0 - Mathf.Lerp(aj, bj, t) * step;
            points[key] = new Vector3(x, Height(x, z), z);
        }
        return key;
    }

    private static void CapTriangle(long a, long b, long c, Dictionary<long, Vector3> points, Dictionary<long, int> capIndex,
                                    List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris)
    {
        Vector3 pa = points[a], pb = points[b], pc = points[c];
        Vector3 cross = Vector3.Cross(pb - pa, pc - pa);
        if (cross.sqrMagnitude < 1e-12f) return;   // sıfır alanlı üçgen
        int ia = CapVertex(a, points, capIndex, verts, norms, uvs);
        int ib = CapVertex(b, points, capIndex, verts, norms, uvs);
        int ic = CapVertex(c, points, capIndex, verts, norms, uvs);
        if (cross.y > 0f) tris.AddRange(new[] { ia, ib, ic });   // Unity: ön yüz normal yönünden saat yönünde
        else tris.AddRange(new[] { ia, ic, ib });
    }

    private static int CapVertex(long key, Dictionary<long, Vector3> points, Dictionary<long, int> capIndex,
                                 List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs)
    {
        if (capIndex.TryGetValue(key, out int index)) return index;
        Vector3 p = points[key];
        index = verts.Count;
        verts.Add(p);
        norms.Add(Vector3.up);
        uvs.Add(new Vector2(p.x / Cell, p.z / Cell));
        capIndex[key] = index;
        return index;
    }

    // Yan yüzler: kesişim çizgileri zincirlenir, doku yatayda duvar boyunca ölçülen uzunlukla akar.
    private static void AddSides(List<Segment> segments, Dictionary<long, Vector3> points,
                                 List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris)
    {
        Dictionary<long, List<int>> byPoint = new Dictionary<long, List<int>>();
        for (int s = 0; s < segments.Count; s++)
            foreach (long key in new[] { segments[s].a, segments[s].b })
            {
                if (!byPoint.TryGetValue(key, out List<int> list)) byPoint[key] = list = new List<int>(2);
                list.Add(s);
            }

        bool[] done = new bool[segments.Count];
        for (int start = 0; start < segments.Count; start++)
        {
            if (done[start]) continue;
            // zincirin başına git (kapalı döngüde başladığımız yerde kalırız)
            int s = start;
            long from = segments[s].a;
            for (int guard = 0; guard < segments.Count; guard++)
            {
                int prev = Other(byPoint[from], s);
                if (prev < 0 || prev == start) break;
                from = segments[prev].a == from ? segments[prev].b : segments[prev].a;
                s = prev;
            }
            // baştan sona yürü, u'yu biriktir
            float u = 0f;
            while (s >= 0 && !done[s])
            {
                done[s] = true;
                long to = segments[s].a == from ? segments[s].b : segments[s].a;
                Vector3 a = points[from], b = points[to];
                float length = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
                SideQuad(a, b, u, u + length, verts, norms, uvs, tris);
                u += length;
                from = to;
                s = Other(byPoint[to], s);
            }
        }
    }

    private static int Other(List<int> list, int s)
    {
        foreach (int o in list) if (o != s) return o;
        return -1;
    }

    private static void SideQuad(Vector3 a, Vector3 b, float ua, float ub,
                                 List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris)
    {
        Vector3 na = Outward(a), nb = Outward(b);
        int i = verts.Count;
        Vector3 a0 = new Vector3(a.x, 0f, a.z), b0 = new Vector3(b.x, 0f, b.z);
        verts.AddRange(new[] { a0, a, b0, b });
        norms.AddRange(new[] { na, na, nb, nb });
        uvs.AddRange(new[] { new Vector2(ua / Cell, 0f), new Vector2(ua / Cell, a.y / WallHeight),
                             new Vector2(ub / Cell, 0f), new Vector2(ub / Cell, b.y / WallHeight) });
        // ön yüz dışarı baksın
        bool outward = Vector3.Dot(Vector3.Cross(a - a0, b - a0), na + nb) > 0f;
        if (outward) tris.AddRange(new[] { i, i + 1, i + 3, i, i + 3, i + 2 });
        else tris.AddRange(new[] { i, i + 3, i + 1, i, i + 2, i + 3 });
    }

    // ---------- Zemin ----------

    private static Mesh BuildFloorMesh()
    {
        float xa = -Cell / 2f, za = Cell / 2f, size = n * step;
        Vector3[] v =
        {
            new Vector3(xa, FloorTop, za - size), new Vector3(xa + size, FloorTop, za - size),
            new Vector3(xa, FloorTop, za), new Vector3(xa + size, FloorTop, za),
        };
        Mesh mesh = new Mesh { name = "M4_Zemin" };
        mesh.vertices = v;
        mesh.uv = System.Array.ConvertAll(v, p => new Vector2(p.x / Cell, p.z / Cell));   // eski karolarla aynı doku sıklığı
        mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    // ---------- Yardımcılar ----------

    private static Mesh SaveMesh(Mesh mesh, string name)
    {
        if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets/Map4ACM/CS_Tema", "Generated");
        string path = MeshDir + "/" + name + ".asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, existing);   // aynı dosya: sahnedeki bağlantılar kopmaz
        AssetDatabase.SaveAssets();
        return existing;
    }

    private static GameObject Replace(Transform parent, string name, Mesh mesh, Material material)
    {
        Transform old = parent.Find(name);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        GameObject go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    private static Material FirstMaterial(Transform group)
    {
        Renderer r = group != null ? group.GetComponentInChildren<Renderer>(true) : null;
        return r != null ? r.sharedMaterial : null;
    }
}
