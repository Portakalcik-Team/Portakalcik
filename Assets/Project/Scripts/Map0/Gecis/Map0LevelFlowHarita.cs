using UnityEngine;

// Map0LevelFlow'un Map0'a (eğitim) bağlanan kısmı. Eğitimde portakal, puan ve can taşınmaz: Seviye 1 her zaman
// 0 portakal, 0 puan, 100 canla başlar. Hırsız (Map0Enemy) vurunca can azalır; ölünce eğitim baştan başlar (ceza yok). Çıkış: sahnedeki Map0_Cikis (Map0 → Çıkışı Kur), yolun sonunda.
public partial class Map0LevelFlow
{
    private bool UsesFlowHealth { get { return true; } }   // can Map4'teki gibi bu akışta (sol altta çubuk)

    private GameObject FindPlayer()
    {
        Map0PlayerCarry carry = FindAnyObjectByType<Map0PlayerCarry>();
        return carry != null ? carry.gameObject : null;
    }

    private GameObject FallCharacter() { return null; }

    private void PushToMap() { }

    private void PullFromMap() { }

    private void StopMap()
    {
        Map0Round round = FindAnyObjectByType<Map0Round>();
        if (round != null) round.enabled = false;
    }
}
