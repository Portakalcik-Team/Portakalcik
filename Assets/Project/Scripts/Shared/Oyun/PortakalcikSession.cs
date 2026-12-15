using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Haritalar arasında taşınan oyun durumu: portakal, puan, can.
/// Static olduğu için sahne değişince silinmez. Her harita buradan okur, buraya yazar.
/// Örnek: ağaçtan portakal alınca PortakalcikSession.AddOranges(3), canavar vurunca Damage(7).
/// </summary>
public static class PortakalcikSession
{
    public const int MaxHealth = 100;

    public static int Oranges { get; private set; }
    public static int Score { get; private set; }
    public static int Health { get; private set; } = MaxHealth;

    // Önceki harita düşüşle bittiyse yeni harita açılışta düşme animasyonunu oynatır.
    public static bool ArrivingByFall { get; set; }

    public static void AddOranges(int amount)
    {
        Oranges = Mathf.Max(0, Oranges + amount);
    }

    // Atış için bir portakal harca. Stok boşsa false döner.
    public static bool UseOrange()
    {
        if (Oranges <= 0) return false;
        Oranges--;
        return true;
    }

    public static void AddScore(int points)
    {
        Score = Mathf.Max(0, Score + points);
    }

    public static void Damage(int amount)
    {
        Health = Mathf.Clamp(Health - amount, 0, MaxHealth);
    }

    public static void RestoreHealth()
    {
        Health = MaxHealth;
    }

    // ---------- Ölüm kuralı (tasarım dökümanı 2.4) ----------

    // Her seviyeye girilirken portakal ve puan saklanır (PortakalcikLevel çağırır).
    private static readonly Dictionary<int, (int oranges, int score)> entries = new Dictionary<int, (int oranges, int score)>();

    public static void RecordEntry(int level)
    {
        entries[level] = (Oranges, Score);
    }

    // N. seviyede ölünce: N−1'in başından, o seviyeye girildiğindeki portakal ve puanla; puandan N × 50 düşülür.
    // Seviye 1'de (ve eğitimde) ölünce aynı seviyenin başı. Puan 0'ın altına inmez. Dönüş: yeniden başlanacak seviye.
    public static int ApplyDeath(int diedLevel)
    {
        int target = diedLevel <= 1 ? diedLevel : diedLevel - 1;
        // alt seviye hiç oynanmadıysa (ör. editörde doğrudan Map_4'ten başlandı) bu seviyenin girişi kullanılır
        if (!entries.TryGetValue(target, out (int oranges, int score) entry) && !entries.TryGetValue(diedLevel, out entry))
            entry = (0, 0);

        int penalty = diedLevel >= 1 ? diedLevel * 50 : 0;   // eğitimde ceza yok
        Oranges = entry.oranges;
        Score = Mathf.Max(0, entry.score - penalty);
        Health = MaxHealth;
        return target;
    }

    // Domain Reload kapalıysa static değerler Play'ler arasında kalır; her Play'de sıfırla.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        Oranges = 0;
        Score = 0;
        Health = MaxHealth;
        ArrivingByFall = false;
        entries.Clear();
    }
}
