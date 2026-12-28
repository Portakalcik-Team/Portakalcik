using UnityEngine;

// Map2_LevelFlow'un Map2'ye bağlanan kısmı: oyuncu, portakal/puan/can nerede tutuluyor, çıkışta ne durdurulur.
// Çıkış: Map2_Round.ExitReached, ölüm: Map2_Round.PlayerDied bu akışı çağırır.
public partial class Map2_LevelFlow
{
    // Canı Map2'nin kendisi tutar (Map2_PlayerHealth)
    private bool UsesFlowHealth { get { return false; } }

    private GameObject FindPlayer()
    {
        Map2_FruitBag bag = FindAnyObjectByType<Map2_FruitBag>();
        return bag != null ? bag.gameObject : null;
    }

    // Düşen karakterin görünüşü: boş = basit insan
    private GameObject FallCharacter() { return null; }

    private void PushToMap()
    {
        Map2_FruitBag bag = player.GetComponent<Map2_FruitBag>();
        if (bag != null) bag.Add(Map2_FruitType.Orange, Oranges - bag.Count(Map2_FruitType.Orange));
        Map2_PlayerHealth hp = player.GetComponent<Map2_PlayerHealth>();
        if (hp != null) hp.Health = Health;
        Map2_Round round = FindAnyObjectByType<Map2_Round>();
        if (round != null) round.AddPoints(Score - round.Score);
    }

    private void PullFromMap()
    {
        Map2_FruitBag bag = player != null ? player.GetComponent<Map2_FruitBag>() : null;
        if (bag != null) Oranges = bag.Count(Map2_FruitType.Orange);
        Map2_PlayerHealth hp = player != null ? player.GetComponent<Map2_PlayerHealth>() : null;
        if (hp != null) Health = Mathf.Max(1, hp.Health);
        Map2_Round round = FindAnyObjectByType<Map2_Round>();
        if (round != null) Score = round.Score;
    }

    private void StopMap()
    {
        Map2_Round round = FindAnyObjectByType<Map2_Round>();
        if (round != null) round.enabled = false;
    }
}
