using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Harita üretildikten sonra Map10 labirenti için Unity'nin dahili NavMeshBuilder'ı ile
/// yürünebilir NavMesh oluşturur (Packages/manifest.json'a dokunmaz, arkadaşlarla çakışmaz).
/// </summary>
public static class Map10NavMeshBuilder
{
    private static NavMeshData navMeshData;
    private static NavMeshDataInstance navMeshInstance;
    private static bool isBuilt = false;
    private static readonly List<Vector3> walkableCells = new List<Vector3>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        if (navMeshInstance.valid)
        {
            navMeshInstance.Remove();
        }
        if (navMeshData != null)
        {
            Object.Destroy(navMeshData);
            navMeshData = null;
        }
        isBuilt = false;
        walkableCells.Clear();
    }

    public static bool IsBuilt => isBuilt && navMeshInstance.valid;

    public static void EnsureBuilt(bool forceRebuild = false)
    {
        if (!Application.isPlaying) return;
        if (IsBuilt && !forceRebuild) return;

        GameObject genMap = GameObject.Find("GeneratedMap");
        if (genMap == null) return;

        Transform pathsRoot = genMap.transform.Find("Paths");
        Transform wallsRoot = genMap.transform.Find("Walls");
        if (pathsRoot == null) return;

        List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
        Bounds totalBounds = new Bounds(genMap.transform.position, Vector3.one);
        bool hasBounds = false;
        walkableCells.Clear();

        // 1. Yürünebilir yol zeminleri (Area 0 = Walkable)
        AddBoxSources(pathsRoot, 0, sources, ref totalBounds, ref hasBounds, true);

        // Kapıların altındaki taban bloklarını da yürünebilir say
        Transform doorsRoot = genMap.transform.Find("Doors");
        if (doorsRoot != null)
        {
            for (int i = 0; i < doorsRoot.childCount; i++)
            {
                Transform c = doorsRoot.GetChild(i);
                if (c != null && c.name.StartsWith("Floor_"))
                {
                    AddColliderBoxSource(c.gameObject, 0, sources, ref totalBounds, ref hasBounds);
                }
            }
        }

        // 2. Duvarları NavMesh engeli (Area 1 = Not Walkable) olarak ekle
        if (wallsRoot != null)
        {
            AddBoxSources(wallsRoot, 1, sources, ref totalBounds, ref hasBounds, false);
        }

        if (sources.Count == 0 || !hasBounds) return;

        totalBounds.Expand(new Vector3(8f, 10f, 8f));

        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
        settings.agentRadius = 0.36f;
        settings.agentHeight = 1.25f;
        settings.agentClimb = 0.35f;
        settings.agentSlope = 45f;
        settings.overrideVoxelSize = true;
        settings.voxelSize = 0.14f;
        settings.overrideTileSize = true;
        settings.tileSize = 128;

        if (navMeshInstance.valid)
        {
            navMeshInstance.Remove();
        }
        if (navMeshData != null)
        {
            Object.Destroy(navMeshData);
        }

        navMeshData = NavMeshBuilder.BuildNavMeshData(
            settings,
            sources,
            totalBounds,
            Vector3.zero,
            Quaternion.identity
        );

        if (navMeshData != null)
        {
            navMeshInstance = NavMesh.AddNavMeshData(navMeshData);
            isBuilt = navMeshInstance.valid;
            Debug.Log($"[Map10NavMesh] NavMesh kuruldu! Yürünebilir hücre: {walkableCells.Count}, Kaynak: {sources.Count}");
        }
    }

    private static void AddBoxSources(
        Transform parent, int area, List<NavMeshBuildSource> sources,
        ref Bounds totalBounds, ref bool hasBounds, bool recordWaypoints)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child == null || !child.gameObject.activeInHierarchy) continue;

            if (AddColliderBoxSource(child.gameObject, area, sources, ref totalBounds, ref hasBounds) && recordWaypoints)
            {
                Vector3 wp = new Vector3(child.position.x, child.position.y + 0.05f, child.position.z);
                walkableCells.Add(wp);
            }
        }
    }

    private static bool AddColliderBoxSource(
        GameObject obj, int area, List<NavMeshBuildSource> sources,
        ref Bounds totalBounds, ref bool hasBounds)
    {
        Collider col = obj.GetComponent<Collider>();
        if (col == null) return false;

        Vector3 size = Vector3.one;
        Vector3 center = Vector3.zero;
        if (col is BoxCollider box)
        {
            size = box.size;
            center = box.center;
        }
        else
        {
            Bounds b = col.bounds;
            NavMeshBuildSource fallback = new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                transform = Matrix4x4.TRS(b.center, Quaternion.identity, Vector3.one),
                size = b.size,
                area = area
            };
            sources.Add(fallback);
            Encapsulate(ref totalBounds, ref hasBounds, b);
            return true;
        }

        Transform tr = obj.transform;
        Matrix4x4 mat = Matrix4x4.TRS(tr.TransformPoint(center), tr.rotation, tr.lossyScale);
        NavMeshBuildSource src = new NavMeshBuildSource
        {
            shape = NavMeshBuildSourceShape.Box,
            transform = mat,
            size = size,
            area = area
        };
        sources.Add(src);
        Encapsulate(ref totalBounds, ref hasBounds, col.bounds);
        return true;
    }

    private static void Encapsulate(ref Bounds total, ref bool hasBounds, Bounds b)
    {
        if (!hasBounds)
        {
            total = b;
            hasBounds = true;
        }
        else
        {
            total.Encapsulate(b);
        }
    }

    public static Vector3[] GetPatrolPointsNear(Vector3 origin, int count = 4)
    {
        EnsureBuilt();

        List<Vector3> candidates = new List<Vector3>();
        for (int i = 0; i < walkableCells.Count; i++)
        {
            float d = Vector3.Distance(origin, walkableCells[i]);
            if (d >= 4.5f && d <= 22f)
            {
                if (NavMesh.SamplePosition(walkableCells[i], out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
                {
                    candidates.Add(hit.position);
                }
            }
        }

        if (candidates.Count == 0)
        {
            for (int i = 0; i < walkableCells.Count; i++)
            {
                if (NavMesh.SamplePosition(walkableCells[i], out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
                {
                    candidates.Add(hit.position);
                }
            }
        }

        if (candidates.Count == 0) return new Vector3[] { origin };

        List<Vector3> picked = new List<Vector3>(count);
        for (int i = 0; i < count; i++)
        {
            picked.Add(candidates[Random.Range(0, candidates.Count)]);
        }
        return picked.ToArray();
    }

    public static Vector3[] GetFarSpawnGates(Vector3 avoidPos, int gateCount = 3, float minDistance = 18f)
    {
        EnsureBuilt();

        List<Vector3> validFar = new List<Vector3>();
        for (int i = 0; i < walkableCells.Count; i++)
        {
            Vector3 c = walkableCells[i];
            if (Vector3.Distance(c, avoidPos) >= minDistance)
            {
                if (NavMesh.SamplePosition(c, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
                {
                    validFar.Add(hit.position);
                }
            }
        }

        if (validFar.Count == 0)
        {
            for (int i = 0; i < walkableCells.Count; i++)
            {
                if (NavMesh.SamplePosition(walkableCells[i], out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
                {
                    validFar.Add(hit.position);
                }
            }
        }

        if (validFar.Count == 0) return new Vector3[] { avoidPos + Vector3.forward * 6f };

        // Haritanın farklı bölgelerine dağılmış 3 kapı seç
        validFar.Sort((a, b) => (a.x - a.z).CompareTo(b.x - b.z));
        List<Vector3> gates = new List<Vector3>(gateCount);
        for (int i = 0; i < gateCount; i++)
        {
            int idx = Mathf.Clamp(Mathf.RoundToInt((i + 0.5f) / gateCount * (validFar.Count - 1)), 0, validFar.Count - 1);
            gates.Add(validFar[idx]);
        }
        return gates.ToArray();
    }
}
