using UnityEditor;
using UnityEngine;

// AI NOTU: Map4'e özel (ortak değil). Bazuka modeli Assets/Map4ACM/Modeller/PortakalBazuka; başka harita
//          kendi silahını yapar. Fırlatıcı örneği: M4OrangeLauncher, M4OrangeProjectile, Editor/M4BazookaSetup.
/// <summary>
/// Map4'ün portakal bazukası (Map4ACM/Modeller/PortakalBazuka, PortakalSavascisi_Bazuka.glb'den).
/// Prefab'ı M4GlbPrefabBuilder kurar (OBJ + JSON hiyerarşi). Önemli düğümler:
///   Unity_Anchor_Points/Muzzle_Transform        : portakalın çıktığı namlu ucu (+Z ileri)
///   Unity_Anchor_Points/Grip_Primary_Transform  : arka tutma (sağ el)
///   Unity_Anchor_Points/Grip_Support_Transform  : ön tutma (sol el)
///   Chamber_Oranges_4x/Chamber_Orange_01..04    : şeffaf haznede görünen portakallar (stok göstergesi)
///   Projectile_Orange                           : namlu ağzındaki sıradaki portakal
/// Tekrar çalıştırılabilir.
/// </summary>
public static class M4BazookaModelSetup
{
    private const string Dir = "Assets/Map4ACM/Modeller/PortakalBazuka/";
    public const string PrefabPath = "Assets/Map4ACM/Prefablar/M4_PortakalBazuka.prefab";

    [MenuItem("Tools/Map4/Portakal Bazukası Prefab'ını Kur")]
    public static GameObject BuildPrefab() => M4GlbPrefabBuilder.Build(Dir, "PortakalBazuka", PrefabPath, "PB", "PortakalBazuka");
}
