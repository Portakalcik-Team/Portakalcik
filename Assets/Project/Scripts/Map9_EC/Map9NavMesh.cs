using UnityEngine;
using UnityEngine.AI;

// Seviye 9: pişirilmiş NavMesh'i sahneye koyar — düşmanların yürüyebileceği zemin haritası (Hafta 11)
// Derste bu işi AI Navigation paketinin NavMesh Surface'i yapıyor. Biz paketi kurmadık
// (Packages/manifest.json tüm projenin dosyası): Unity'nin kendi NavMesh motoruyla aynı haritayı
// Tools → Map9 → Hafta 11 Kur pişirir, bu bileşen de oyun başlayınca yükler.
[ExecuteAlways]   // Edit modunda da yüklü olsun: seçince mavi harita görünür
public class Map9NavMesh : MonoBehaviour
{
    [SerializeField] private NavMeshData data;   // pişirilmiş harita: Assets/Scenes/Map_9/NavMesh-Map_9

    private NavMeshDataInstance instance;
    private Mesh preview;   // Scene view'daki mavi önizleme

    void OnEnable()
    {
        if (data != null) instance = NavMesh.AddNavMeshData(data);
    }

    void OnDisable()
    {
        instance.Remove();   // sahne kapanınca haritayı da kaldır
        preview = null;
    }

    // kurulum menüsü yeni pişirdiği haritayı buraya verir
    public void SetData(NavMeshData newData)
    {
        OnDisable();
        data = newData;
        OnEnable();
    }

    // "Read the blue": NavMesh_09 seçiliyken yürünebilir zemin açık mavi görünür
    void OnDrawGizmosSelected()
    {
        if (data == null) return;
        if (preview == null)
        {
            NavMeshTriangulation t = NavMesh.CalculateTriangulation();
            preview = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            preview.vertices = t.vertices;
            preview.triangles = t.indices;
            preview.RecalculateNormals();
        }
        Gizmos.color = new Color(0.35f, 0.65f, 1f, 0.45f);
        Gizmos.DrawMesh(preview, Vector3.up * 0.05f);
    }
}
