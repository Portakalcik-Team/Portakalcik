using UnityEngine;

// Seviye 9: canavarın vurulabilir bölgesi (tetikleyici kutu) — hasar bölgeye göre (döküman 2.1)
//   Kafa 6 (+0.5 sn sersemletir) · Gövde 3 · Kol/Bacak 2
public class Map9HitZone : MonoBehaviour
{
    public enum Zone { Kafa, Govde, Uzuv }

    public Zone zone = Zone.Govde;
    public Map9Monster owner;

    public static int Damage(Zone zone)
    {
        if (zone == Zone.Kafa) return 6;
        if (zone == Zone.Uzuv) return 2;
        return 3;   // gövde: dökümanın temel değeri
    }
}
