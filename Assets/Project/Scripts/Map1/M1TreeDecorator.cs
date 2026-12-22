using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// PLAYER'a (ya da herhangi bir objeye) ekle. Asset indirmeden ağaç görünümü yapar:
// Limon / Mandalina / Portakal adlı küp ağaçların yerine yılbaşı çamı koyar: gövde, 3 kat çam yaprağı, kar, tepede yıldız, dallarda meyveler.
// Ağacın adı ve Box Collider'ı olduğu gibi kalır, diğer scriptler etkilenmez.
public class M1TreeDecorator : MonoBehaviour
{
    public string[] treePrefixes = { "limon", "mandalina", "portakal" };
    public string[] enemyPrefixes = { "diken", "yarasa", "tilki", "golem", "muhafiz" };

    public Color trunkColor = new Color(0.40f, 0.26f, 0.13f);
    public Color leafColor  = new Color(0.08f, 0.38f, 0.20f);    // koyu çam yeşili
    public Color snowColor  = new Color(0.96f, 0.98f, 1f);
    public Color starColor  = new Color(1f, 0.85f, 0.2f);

    public float trunkHeight = 1.3f;
    public float trunkRadius = 0.18f;
    public float crownSize = 1.8f;
    public int fruitCount = 9;
    public float fruitSize = 0.28f;

    IEnumerator Start()
    {
        yield return null;   // harita (varsa oyun başında kuruluyor) oluşsun diye bir kare bekle

        foreach (var tr in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            string n = tr.name.ToLower();

            // Düşmanlara da yuvarlak gövde + takip + saldırı ekle (M1Enemy)
            if (StartsWith(n, enemyPrefixes))
            {
                if (tr.GetComponent<Collider>() != null && tr.GetComponent<M1Enemy>() == null)
                    tr.gameObject.AddComponent<M1Enemy>();
                continue;
            }

            if (!StartsWith(n, treePrefixes)) continue;
            if (tr.Find("M1TreeVisual") != null) continue;   // iki kez yapma
            if (tr.GetComponent<Collider>() == null) continue;   // sadece collider'ı olan asıl ağaç objesi
            Decorate(tr, n);
        }
    }

    void Decorate(Transform tree, string lowerName)
    {
        Color fruitColor =
            lowerName.StartsWith("limon")    ? new Color(1f, 0.92f, 0.1f) :
            lowerName.StartsWith("portakal") ? new Color(1f, 0.40f, 0f) :
                                               new Color(1f, 0.62f, 0.1f);

        var mr = tree.GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;                 // küp görünmesin, collider kalsın

        var col = tree.GetComponent<Collider>();
        float groundY = col.bounds.min.y;                   // ağacın yere bastığı yükseklik
        Vector3 c = col.bounds.center;

        var root = new GameObject("M1TreeVisual").transform;
        root.SetParent(tree, false);

        // Gövde (silindir, varsayılan boyu 2 birim)
        Part(root, "Govde", PrimitiveType.Cylinder,
             new Vector3(c.x, groundY + trunkHeight * 0.5f, c.z),
             new Vector3(trunkRadius * 2f, trunkHeight * 0.5f, trunkRadius * 2f), trunkColor);

        // Çam: aşağıdan yukarı küçülen üç kat koni
        float tierH = crownSize * 0.55f;
        float baseY = groundY + trunkHeight * 0.55f;
        float[] radius = { crownSize * 0.62f, crownSize * 0.48f, crownSize * 0.34f };
        float[] baseYs = new float[3];
        for (int i = 0; i < 3; i++)
        {
            baseYs[i] = baseY + i * tierH * 0.5f;
            Cone(root, "Yaprak", new Vector3(c.x, baseYs[i], c.z), radius[i], tierH, leafColor);

            // Kar şapkası: konin üst %40'ı beyaz
            float f = 0.6f;
            Cone(root, "Kar", new Vector3(c.x, baseYs[i] + tierH * f, c.z),
                 radius[i] * (1f - f) * 1.08f, tierH * (1f - f) + 0.03f, snowColor);
        }

        // Tepede yıldız
        float topY = baseYs[2] + tierH;
        Part(root, "Yildiz", PrimitiveType.Sphere, new Vector3(c.x, topY + 0.05f, c.z), Vector3.one * 0.22f, starColor);

        // Meyveler: üç katın yüzeyine, her biri farklı açıda
        for (int i = 0; i < fruitCount; i++)
        {
            int t = i % 3;
            float a = i * 2.4f;                    // dağılsınlar
            float f = 0.3f;
            float r = radius[t] * (1f - f) + fruitSize * 0.3f;
            Vector3 pos = new Vector3(c.x + Mathf.Cos(a) * r, baseYs[t] + tierH * f, c.z + Mathf.Sin(a) * r);
            Part(root, "Meyve", PrimitiveType.Sphere, pos, Vector3.one * fruitSize, fruitColor);
        }
    }

    // Koni: tabanı (worldBase) merkezinde, ucu yukarıda. radius taban yarıçapı, height boyu
    void Cone(Transform parent, string partName, Vector3 worldBase, float radius, float height, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = partName;
        var pc = go.GetComponent<Collider>();
        if (pc != null) Destroy(pc);
        go.GetComponent<MeshFilter>().sharedMesh = ConeMesh();

        var t = go.transform;
        t.SetParent(parent, false);
        t.position = worldBase;
        Vector3 ls = parent.lossyScale;
        Vector3 ws = new Vector3(radius * 2f, height, radius * 2f);
        t.localScale = new Vector3(
            ls.x != 0 ? ws.x / ls.x : ws.x,
            ls.y != 0 ? ws.y / ls.y : ws.y,
            ls.z != 0 ? ws.z / ls.z : ws.z);

        go.GetComponent<Renderer>().material.color = color;
    }

    // Tabanı y=0, ucu y=1, taban yarıçapı 0.5 olan koni. Her yüz kendi köşelerini kullanır: düz (low-poly) gölgeleme
    static Mesh coneMesh;
    static Mesh ConeMesh()
    {
        if (coneMesh != null) return coneMesh;

        const int n = 10;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        Vector3 apex = new Vector3(0f, 1f, 0f);
        Vector3 center = Vector3.zero;

        for (int i = 0; i < n; i++)
        {
            float a0 = i * Mathf.PI * 2f / n;
            float a1 = (i + 1) * Mathf.PI * 2f / n;
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0f, Mathf.Sin(a0) * 0.5f);
            Vector3 p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0f, Mathf.Sin(a1) * 0.5f);

            // yan yüz (dışa bakar)
            int k = verts.Count;
            verts.Add(p0); verts.Add(apex); verts.Add(p1);
            tris.Add(k); tris.Add(k + 1); tris.Add(k + 2);

            // taban (aşağı bakar)
            k = verts.Count;
            verts.Add(center); verts.Add(p0); verts.Add(p1);
            tris.Add(k); tris.Add(k + 1); tris.Add(k + 2);
        }

        coneMesh = new Mesh();
        coneMesh.name = "M1Cone";
        coneMesh.SetVertices(verts);
        coneMesh.SetTriangles(tris, 0);
        coneMesh.RecalculateNormals();
        coneMesh.RecalculateBounds();
        return coneMesh;
    }

    // worldPos / worldScale dünya birimi: ağacın kendi (düzgün olmayan) ölçeğini telafi eder
    void Part(Transform parent, string partName, PrimitiveType type, Vector3 worldPos, Vector3 worldScale, Color color)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = partName;
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);                      // parçalar çarpışma yapmasın

        var t = go.transform;
        t.SetParent(parent, false);
        t.position = worldPos;
        Vector3 ls = parent.lossyScale;
        t.localScale = new Vector3(
            ls.x != 0 ? worldScale.x / ls.x : worldScale.x,
            ls.y != 0 ? worldScale.y / ls.y : worldScale.y,
            ls.z != 0 ? worldScale.z / ls.z : worldScale.z);

        go.GetComponent<Renderer>().material.color = color;
    }

    bool StartsWith(string n, string[] prefixes)
    {
        foreach (var p in prefixes) if (n.StartsWith(p)) return true;
        return false;
    }
}
