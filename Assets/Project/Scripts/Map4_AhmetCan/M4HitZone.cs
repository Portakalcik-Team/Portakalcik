using UnityEngine;

// Canavarın vurulabilir bir bölgesi (tetikleyici collider). Portakalın hasarı bölgeye göre değişir:
//   Kafa ×2 (6), Gövde ×1 (3, tasarım dökümanının temel değeri), Kol/Bacak (2). Kafa isabeti kısa süre sersemletir.
public class M4HitZone : MonoBehaviour                                      // M4Hitboxes oyun başında kurar
{
    public enum Zone { Head, Body, Limb }

    public Zone zone = Zone.Body;
    public M4MonsterHealth owner;

    // Bölgeye göre hasar: temel (gövde) hasarından
    public static int Damage(Zone zone, int baseDamage)
    {
        switch (zone)
        {
            case Zone.Head: return baseDamage * 2;                          // 3 → 6
            case Zone.Limb: return Mathf.Max(1, Mathf.RoundToInt(baseDamage * 2f / 3f));   // 3 → 2
            default: return baseDamage;                                     // 3
        }
    }
}
