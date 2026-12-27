using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Map4 · Çıkış girdabı: DesertVortex_UnityPack'teki karanlık kumul girdabını çıkış hücresinin zeminine kurar.
//   Model (OBJ + JSON) Assets/Map4ACM/Girdap'ta; huniye paketin animasyonlu kum shader'ı (DesertLabyrinth/GroundVortex),
//   taşlara/rünlere/kırıntılara modelin kendi kor ışımalı malzemeleri. Eski "Exit" kutusu gizlenir (silinmez),
//   seviye yöneticisinin çıkışı ve mini haritadaki ok girdabı gösterir. Tekrar çalıştırılabilir.
public static class M4VortexSetup
{
    private const string Dir = "Assets/Map4ACM/Girdap/";
    private const string PrefabPath = Dir + "M4_CikisGirdabi.prefab";
    private const float Scale = 0.35f;                                      // 7.8 m'lik model → ~2.7 m: 3.12 m'lik hücreye sığar
    private const float HoleRadius = 1.0f;                                  // Huninin ağzı (2.85 × 0.35); kenarı kum halkasının altında kalır
    private const string FloorSource = "Assets/Map4ACM/CS_Tema/Generated/M4_Zemin.asset";   // M4SoftWalls'un düz zemini
    private const string FloorWithHole = Dir + "M4_Zemin_Delikli.asset";

    [MenuItem("Tools/Map4/Çıkış Girdabını Kur")]
    public static void Run()
    {
        GameObject prefab = BuildPrefab();
        M4Level level = Object.FindAnyObjectByType<M4Level>();
        SerializedObject lso = level != null ? new SerializedObject(level) : null;
        Transform exit = GameObject.Find("Exit") != null ? GameObject.Find("Exit").transform : null;
        if (level == null || exit == null) { Debug.LogError("[Map4 Girdap] M4Level ya da Exit bulunamadı."); return; }

        // girdap çıkış hücresinin ortasında, zeminde
        Vector2Int cell = M4MapData.CellOf(exit.position);
        GameObject floor = GameObject.Find("Floor");
        Mesh flat = AssetDatabase.LoadAssetAtPath<Mesh>(FloorSource);
        float floorTop = flat != null ? flat.bounds.max.y : 0.05f;
        Vector3 at = M4MapData.Center(cell, floorTop);
        GameObject old = GameObject.Find("CikisGirdabi");
        if (old != null) Undo.DestroyObjectImmediate(old);
        GameObject vortex = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        vortex.name = "CikisGirdabi";
        Undo.RegisterCreatedObjectUndo(vortex, "Girdap");
        vortex.transform.SetPositionAndRotation(at, Quaternion.identity);

        // zemin: huninin görüneceği yuvarlak delik (yürüme collider'ı aynı kalır; oyuncuyu girdap yutar)
        if (floor != null && flat != null)
        {
            MeshFilter mf = floor.GetComponent<MeshFilter>();
            Undo.RecordObject(mf, "Zemin deliği");
            mf.sharedMesh = FloorWithHoleMesh(flat, floor.transform.InverseTransformPoint(at), HoleRadius);
        }

        // eski çıkış kutusu: görünmez ve dokunulmaz (oyuncu artık girdaba düşer)
        Undo.RecordObject(exit.gameObject, "Exit gizle");
        foreach (Renderer r in exit.GetComponentsInChildren<Renderer>()) { Undo.RecordObject(r, "Exit gizle"); r.enabled = false; }
        foreach (Collider c in exit.GetComponentsInChildren<Collider>()) { Undo.RecordObject(c, "Exit gizle"); c.enabled = false; }
        M4LevelExit trigger = exit.GetComponent<M4LevelExit>();
        if (trigger != null) { Undo.RecordObject(trigger, "Exit gizle"); trigger.enabled = false; }

        // seviye yöneticisinin çıkışı = girdap (mini haritadaki ok buraya döner)
        lso.FindProperty("exit").objectReferenceValue = vortex.transform;
        lso.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[Map4 Girdap] Çıkış girdabı " + cell + " hücresine kuruldu. Ctrl+S ile kaydet.");
    }

    private static GameObject BuildPrefab()
    {
        M4GlbPrefabBuilder.Build(Dir, "DesertVortex", PrefabPath, "DV", "M4_CikisGirdabi");
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);

        // glTF'in kökü modelin kendisi; ölçek bir alt düğüme verilir ki kök (çekim merkezi) 1 ölçekli kalsın
        Transform model = new GameObject("Model").transform;
        model.SetParent(root.transform, false);
        while (root.transform.childCount > 1)
        {
            Transform child = root.transform.GetChild(0);
            if (child == model) child = root.transform.GetChild(1);
            child.SetParent(model, false);
        }
        model.localScale = Vector3.one * Scale;

        // huni: paketin animasyonlu kum girdabı shader'ı
        Material sand = AssetDatabase.LoadAssetAtPath<Material>(Dir + "Malzemeler/DV_Huni_KumGirdabi.mat");
        if (sand == null)
        {
            sand = new Material(Shader.Find("DesertLabyrinth/GroundVortex"));
            AssetDatabase.CreateAsset(sand, Dir + "Malzemeler/DV_Huni_KumGirdabi.mat");
        }
        Transform funnel = Find(root.transform, "VortexFunnel");
        if (funnel != null)
        {
            MeshRenderer r = funnel.GetComponent<MeshRenderer>();
            r.sharedMaterial = sand;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        M4VortexPull pull = root.GetComponent<M4VortexPull>();
        if (pull == null) pull = root.AddComponent<M4VortexPull>();
        pull.rotatingVisualRoot = Find(root.transform, "VortexSpinRoot");
        pull.debrisRoot = Find(root.transform, "OrbitingDebrisRing");

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
    }

    // Düz zemin dikdörtgeninden, delik hücresi (3.12 m kare) dışındaki dört dikdörtgen + ortası yuvarlak delikli kare.
    // Delikli kare ışınsal şeritlerle örülür: her açıda dairedeki nokta ile karenin kenarındaki nokta birleşir.
    // UV dünya konumundan (zeminin kendi eşlemesi: uv = xz / 3.12), böylece doku kesintisiz devam eder.
    private static Mesh FloorWithHoleMesh(Mesh flat, Vector3 center, float radius)
    {
        Bounds b = flat.bounds;
        float y = b.max.y, h = M4MapData.Cell * 0.5f;
        float x0 = b.min.x, x1 = b.max.x, z0 = b.min.z, z1 = b.max.z;
        float hx0 = Mathf.Max(x0, center.x - h), hx1 = Mathf.Min(x1, center.x + h);
        float hz0 = Mathf.Max(z0, center.z - h), hz1 = Mathf.Min(z1, center.z + h);
        Vector2 uvScale = new Vector2(1f / M4MapData.Cell, 1f / M4MapData.Cell);

        var verts = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>();
        void Tri(Vector3 a, Vector3 c, Vector3 d)
        {
            if (Vector3.Cross(c - a, d - a).y < 0f) { Vector3 t = c; c = d; d = t; }   // ön yüz yukarı baksın
            int i = verts.Count;
            verts.Add(a); verts.Add(c); verts.Add(d);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }
        void Rect(float ax, float az, float bx, float bz)
        {
            if (bx - ax < 1e-3f || bz - az < 1e-3f) return;
            Vector3 p00 = new Vector3(ax, y, az), p01 = new Vector3(ax, y, bz), p11 = new Vector3(bx, y, bz), p10 = new Vector3(bx, y, az);
            Tri(p00, p01, p11);
            Tri(p00, p11, p10);
        }
        Rect(x0, z0, hx0, z1);                                              // sol
        Rect(hx1, z0, x1, z1);                                              // sağ
        Rect(hx0, z0, hx1, hz0);                                            // alt
        Rect(hx0, hz1, hx1, z1);                                            // üst

        const int segments = 64;
        Vector3 Edge(float angle)                                           // merkezden açı yönünde karenin kenarı
        {
            Vector2 d = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float tx = d.x > 0 ? (hx1 - center.x) / d.x : d.x < 0 ? (hx0 - center.x) / d.x : float.MaxValue;
            float tz = d.y > 0 ? (hz1 - center.z) / d.y : d.y < 0 ? (hz0 - center.z) / d.y : float.MaxValue;
            float t = Mathf.Min(tx, tz);
            return new Vector3(center.x + d.x * t, y, center.z + d.y * t);
        }
        for (int i = 0; i < segments; i++)
        {
            float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
            Vector3 in0 = new Vector3(center.x + Mathf.Cos(a0) * radius, y, center.z + Mathf.Sin(a0) * radius);
            Vector3 in1 = new Vector3(center.x + Mathf.Cos(a1) * radius, y, center.z + Mathf.Sin(a1) * radius);
            Vector3 out0 = Edge(a0), out1 = Edge(a1);
            Tri(in0, out0, out1);
            Tri(in0, out1, in1);
            // karenin köşesi iki açının arasında kalıyorsa onu da örtecek üçgen
            foreach (Vector3 corner in new[] { new Vector3(hx0, y, hz0), new Vector3(hx1, y, hz0), new Vector3(hx1, y, hz1), new Vector3(hx0, y, hz1) })
            {
                float ac = Mathf.Atan2(corner.z - center.z, corner.x - center.x);
                if (ac < 0f) ac += Mathf.PI * 2f;
                if (ac > a0 && ac < a1) { Tri(out0, corner, out1); }
            }
        }

        Vector2[] uv = new Vector2[verts.Count];
        for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(verts[i].x * uvScale.x, verts[i].z * uvScale.y);
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(FloorWithHole);
        bool created = mesh == null;
        if (created) mesh = new Mesh { name = "M4_Zemin_Delikli" };
        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.uv = uv;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        if (created) AssetDatabase.CreateAsset(mesh, FloorWithHole);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static Transform Find(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
        return null;
    }
}
