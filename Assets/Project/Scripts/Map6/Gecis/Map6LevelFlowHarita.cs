using UnityEngine;

// Map6LevelFlow'un Map6'ya bağlanan kısmı. Map6'da portakal yok: gelen portakallar olduğu gibi sonraki haritaya geçer.
// Can Map6Health'te; can bitince Map6Health bu akışın ölüm kuralını çağırır.
// Çıkış: Map6_Cikis, teslim alanının arkasındaki platformda. Sahnede yoksa oyun başlarken burada kurulur
// (Tools → Map6 → Çıkışı Kur ile sahneye de konabilir; Cikis_Bitis işareti teslim alanıyla aynı yerde).
public partial class Map6LevelFlow
{
    private bool UsesFlowHealth { get { return false; } }

    private GameObject FindPlayer()
    {
        Map6Health h = FindAnyObjectByType<Map6Health>();
        return h != null ? h.gameObject : GameObject.FindWithTag("Player");
    }

    private GameObject FallCharacter() { return null; }

    static readonly Vector3 ExitPosition = new Vector3(58f, 1f, -44f);

    private void PushToMap()
    {
        if (FindAnyObjectByType<Map6LevelExit>() == null)
        {
            GameObject exit = new GameObject("Map6_Cikis");
            exit.transform.position = ExitPosition;
            BoxCollider box = exit.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2.5f, 3f, 2.5f);
            box.center = new Vector3(0f, 1.5f, 0f);
            exit.AddComponent<Map6LevelExit>();
        }

        Map6Health h = player.GetComponent<Map6Health>();
        if (h != null) h.SetHealth(Health);
        Map6Round round = FindAnyObjectByType<Map6Round>();
        if (round != null) round.AddPoints(Score - round.Score);
    }

    private void PullFromMap()
    {
        Map6Health h = player != null ? player.GetComponent<Map6Health>() : null;
        if (h != null) Health = Mathf.Max(1, h.CurrentHealth());
        Map6Round round = FindAnyObjectByType<Map6Round>();
        if (round != null) Score = round.Score;
    }

    private void StopMap()
    {
        Map6Round round = FindAnyObjectByType<Map6Round>();
        if (round != null) round.enabled = false;
    }
}
