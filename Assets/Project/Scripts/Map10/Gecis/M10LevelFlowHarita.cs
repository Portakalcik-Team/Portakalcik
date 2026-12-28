using UnityEngine;

// M10LevelFlow'un Map10'a bağlanan kısmı. Map10 son seviye: çıkışın kendi sinematik bitişi (Map10Finish) korunur,
// bu akış yalnızca gökten düşerek gelişi, gelen değerleri ve ölüm kuralını (Seviye 9'a dönüş) yönetir.
// Gelen portakallar Map10'un mermisi olan mandalinaya eklenir; bitişte kalanlar Map10Finish'te puana çevrilir.
public partial class M10LevelFlow
{
    private bool UsesFlowHealth { get { return false; } }

    private GameObject FindPlayer()
    {
        Map10PlayerCarry carry = FindAnyObjectByType<Map10PlayerCarry>();
        return carry != null ? carry.gameObject : GameObject.FindWithTag("Player");
    }

    private GameObject FallCharacter() { return null; }

    private void PushToMap()
    {
        Map10PlayerCarry carry = player.GetComponent<Map10PlayerCarry>();
        if (carry != null && Oranges > 0) carry.AddMandarin(Oranges);
        M10PlayerHealth hp = player.GetComponent<M10PlayerHealth>();
        if (hp == null) hp = M10PlayerHealth.Instance;
        if (hp != null) hp.SetHealth(Health);
        if (M10Round.Instance != null) M10Round.Instance.AddPoints(Score - M10Round.Instance.Score);
    }

    private void PullFromMap()
    {
        Map10PlayerCarry carry = player != null ? player.GetComponent<Map10PlayerCarry>() : null;
        if (carry != null) Oranges = carry.MandarinCount;
        if (M10PlayerHealth.Instance != null) Health = Mathf.Max(1, M10PlayerHealth.Instance.CurrentHealth);
        if (M10Round.Instance != null) Score = M10Round.Instance.Score;
    }

    private void StopMap()
    {
        M10Round.Stopped = true;
        if (M10Round.Instance != null) M10Round.Instance.enabled = false;
    }
}
