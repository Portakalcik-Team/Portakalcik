using UnityEngine;

// Map5LevelFlow'un Map5'e bağlanan kısmı. Map5'te portakal yok: gelen portakallar olduğu gibi sonraki haritaya geçer.
// Can Map4'teki gibi bu akışta tutulur (sol altta çubuk); Map5Enemy ve Map5Canavar vurunca Damage çağırır.
// Çıkış: Map5ExitZone.
public partial class Map5LevelFlow
{
    private bool UsesFlowHealth { get { return true; } }

    private GameObject FindPlayer()
    {
        Map5PlayerCarry carry = FindAnyObjectByType<Map5PlayerCarry>();
        return carry != null ? carry.gameObject : GameObject.FindWithTag("Player");
    }

    private GameObject FallCharacter() { return null; }

    private void PushToMap()
    {
        Map5Round round = FindAnyObjectByType<Map5Round>();
        if (round != null) round.AddPoints(Score - round.Score);
    }

    private void PullFromMap()
    {
        Map5Round round = FindAnyObjectByType<Map5Round>();
        if (round != null) Score = round.Score;
    }

    private void StopMap()
    {
        Map5Round round = FindAnyObjectByType<Map5Round>();
        if (round != null) round.enabled = false;
    }
}
