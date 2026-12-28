using UnityEngine;

// M3LevelFlow'un Map3'e bağlanan kısmı. Map3'te portakal yok: gelen portakallar olduğu gibi sonraki haritaya geçer.
// Can Map4'teki gibi bu akışta; M3Enemy vurunca azalır, bitince ölüm kuralı (Seviye 2'ye dönüş).
// Puan Map3'ün teslimat puanına eklenir. Çıkış: sahnedeki M3_Cikis (Tools → Map3 → Çıkışı Kur).
public partial class M3LevelFlow
{
    private bool UsesFlowHealth { get { return true; } }   // can Map4'teki gibi bu akışta (sol altta çubuk)

    private GameObject FindPlayer()
    {
        M3PlayerCarry carry = FindAnyObjectByType<M3PlayerCarry>();
        return carry != null ? carry.gameObject : null;
    }

    private GameObject FallCharacter() { return null; }

    private void PushToMap()
    {
        M3Round round = FindAnyObjectByType<M3Round>();
        if (round != null) round.AddPoints(Score - round.Score());
    }

    private void PullFromMap()
    {
        M3Round round = FindAnyObjectByType<M3Round>();
        if (round != null) Score = round.Score();
    }

    private void StopMap()
    {
        M3Round round = FindAnyObjectByType<M3Round>();
        if (round != null) round.enabled = false;
    }
}
