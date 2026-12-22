using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Labirent MapGenerator tarafından oyun açılırken üretildiği için NavMesh'i Editor'de değil, çalışma anında bake ederiz (W11).
// Zemin (Paths) yürünebilir, duvarlar ve kapılar (Walls, Doors) yürünemez kabul edilir.
// Harita metni değişse bile hiçbir şeyi elle yeniden bake etmek gerekmez.
public class Map7_NavMeshHolder : MonoBehaviour
{
    private NavMeshDataInstance instance;

    // true dönerse NavMesh hazırdır
    public bool Build(Transform mapRoot)
    {
        if (mapRoot == null) return false;

        List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
        Bounds bounds = new Bounds(mapRoot.position, Vector3.zero);
        bool hasBounds = false;

        AddSources(mapRoot.Find("Paths"), 0, sources, ref bounds, ref hasBounds);   // 0 = Walkable
        AddSources(mapRoot.Find("Walls"), 1, sources, ref bounds, ref hasBounds);   // 1 = Not Walkable
        AddSources(mapRoot.Find("Doors"), 1, sources, ref bounds, ref hasBounds);

        if (sources.Count == 0 || !hasBounds)
        {
            Debug.LogWarning("[Map7] NavMesh için zemin bulunamadı (GeneratedMap/Paths boş).");
            return false;
        }

        // Koridorlar 3 m genişliğinde: dar bir ajan yarıçapı, düşmanın köşelere takılmasını önler
        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
        settings.agentRadius = 0.4f;
        settings.agentHeight = 1.8f;
        settings.agentClimb = 0.3f;
        settings.agentSlope = 40f;

        bounds.Expand(new Vector3(8f, 10f, 8f));
        NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        if (data == null)
        {
            Debug.LogWarning("[Map7] NavMesh bake edilemedi.");
            return false;
        }

        if (instance.valid) instance.Remove();
        instance = NavMesh.AddNavMeshData(data);
        Debug.Log("[Map7] NavMesh hazır (" + sources.Count + " parça).");
        return true;
    }

    static void AddSources(Transform container, int area, List<NavMeshBuildSource> sources, ref Bounds bounds, ref bool hasBounds)
    {
        if (container == null) return;

        foreach (MeshFilter mf in container.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;

            NavMeshBuildSource s = new NavMeshBuildSource();
            s.shape = NavMeshBuildSourceShape.Mesh;
            s.sourceObject = mf.sharedMesh;
            s.transform = mf.transform.localToWorldMatrix;
            s.area = area;
            sources.Add(s);

            Renderer r = mf.GetComponent<Renderer>();
            if (r != null)
            {
                if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                else bounds.Encapsulate(r.bounds);
            }
        }
    }

    void OnDestroy()
    {
        // Sahne yeniden yüklenince eski NavMesh üst üste binmesin
        if (instance.valid) instance.Remove();
    }
}
