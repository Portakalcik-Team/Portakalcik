using UnityEngine;

// M1LevelFlow'un Map1'e bağlanan kısmı: oyuncu, portakal/puan/can nerede tutuluyor, çıkışta ne durdurulur.
// Çıkış: M1PlayerTrigger.TryExit, ölüm: M1PlayerTrigger.Hurt bu akışı çağırır.
public partial class M1LevelFlow
{
    // Canı Map1'in kendisi tutar (M1PlayerTrigger.hp)
    private bool UsesFlowHealth { get { return false; } }

    private M1PlayerTrigger Trigger()
    {
        return player != null ? player.GetComponent<M1PlayerTrigger>() : FindAnyObjectByType<M1PlayerTrigger>();
    }

    private GameObject FindPlayer()
    {
        M1PlayerTrigger t = FindAnyObjectByType<M1PlayerTrigger>();
        return t != null ? t.gameObject : null;
    }

    // Düşen karakterin görünüşü: boş = basit insan
    private GameObject FallCharacter() { return null; }

    // Açılışta gelen değerleri haritaya ver
    private void PushToMap()
    {
        M1PlayerTrigger t = Trigger();
        if (t != null)
        {
            t.portakal = Oranges;
            t.hp = Health;
        }
        if (M1Round.Instance != null) M1Round.Instance.AddPoints(Score - M1Round.Instance.Score);
    }

    // Çıkışta / ölümde haritadaki değerleri al
    private void PullFromMap()
    {
        M1PlayerTrigger t = Trigger();
        if (t != null)
        {
            Oranges = t.portakal;
            Health = Mathf.Max(1, t.hp);
        }
        if (M1Round.Instance != null) Score = M1Round.Instance.Score;
    }

    // Tur sayacı ve sonuç ekranı geçişi bozmasın
    private void StopMap()
    {
        M1PlayerTrigger.Stopped = true;
        if (M1Round.Instance != null) M1Round.Instance.enabled = false;
    }
}
