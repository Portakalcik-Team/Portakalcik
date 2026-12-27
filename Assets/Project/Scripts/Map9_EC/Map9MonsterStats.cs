using UnityEngine;

// Seviye 9: beş canavar türü (tasarım dökümanı 3.1)
public enum Map9MonsterKind { Diken, Yarasa, Tilki, Golem, Muhafiz }

// Seviye 9: canavar değerleri — dökümanın formülleriyle, seviye = 9 (3.2 can, 3.4 hasar, 3.1 hız ve saldırı aralığı)
public static class Map9MonsterStats
{
    public const int Level = 9;
    public const float PlayerSpeed = 5f;   // yürüme 5 m/sn (döküman 7): canavar hızları buna oranla

    // can = TypeBase + (seviye − 1) × TypeGrowth  → Diken 14 · Yarasa 17 · Tilki 28 · Golem 34 · Muhafız 48
    public static int Health(Map9MonsterKind kind)
    {
        switch (kind)
        {
            case Map9MonsterKind.Diken: return 6 + (Level - 1) * 1;
            case Map9MonsterKind.Yarasa: return 9 + (Level - 1) * 1;
            case Map9MonsterKind.Tilki: return 12 + (Level - 1) * 2;
            case Map9MonsterKind.Golem: return 18 + (Level - 1) * 2;
            default: return 24 + (Level - 1) * 3;
        }
    }

    // oyuncuya vuruş = TypeBaseDMG + (seviye − 1) × TypeDMGGrowth  → 12 · 14 · 19 · 26 · 28
    public static int Damage(Map9MonsterKind kind)
    {
        switch (kind)
        {
            case Map9MonsterKind.Diken: return 4 + (Level - 1) * 1;
            case Map9MonsterKind.Yarasa: return 6 + (Level - 1) * 1;
            case Map9MonsterKind.Tilki: return Mathf.RoundToInt(7 + (Level - 1) * 1.5f);
            case Map9MonsterKind.Golem: return 10 + (Level - 1) * 2;
            default: return 12 + (Level - 1) * 2;
        }
    }

    // kovalarken hız: oyuncu = 1.0 → Diken 2 · Yarasa 6 · Tilki 4.5 · Golem 1.5 · Muhafız 3.5 m/sn
    public static float Speed(Map9MonsterKind kind)
    {
        switch (kind)
        {
            case Map9MonsterKind.Diken: return 0.4f * PlayerSpeed;
            case Map9MonsterKind.Yarasa: return 1.2f * PlayerSpeed;
            case Map9MonsterKind.Tilki: return 0.9f * PlayerSpeed;
            case Map9MonsterKind.Golem: return 0.3f * PlayerSpeed;
            default: return 0.7f * PlayerSpeed;
        }
    }

    // iki vuruş arası saniye
    public static float AttackInterval(Map9MonsterKind kind)
    {
        switch (kind)
        {
            case Map9MonsterKind.Diken: return 2.0f;
            case Map9MonsterKind.Yarasa: return 1.0f;
            case Map9MonsterKind.Tilki: return 1.5f;
            case Map9MonsterKind.Golem: return 2.5f;
            default: return 1.8f;
        }
    }

    // öldürmek için gereken portakal (gövdeye 3 hasarla): HP ÷ 3, yukarı yuvarlanır — korunan ağacın verimi bundan + 2
    public static int OrangesToKill(Map9MonsterKind kind)
    {
        return Mathf.CeilToInt(Health(kind) / 3f);
    }

    public static string DisplayName(Map9MonsterKind kind)
    {
        switch (kind)
        {
            case Map9MonsterKind.Diken: return "Diken Böceği";
            case Map9MonsterKind.Yarasa: return "Gölge Yarasa";
            case Map9MonsterKind.Tilki: return "Orman Tilkisi";
            case Map9MonsterKind.Golem: return "Kök Golemi";
            default: return "Labirent Muhafızı";
        }
    }
}
