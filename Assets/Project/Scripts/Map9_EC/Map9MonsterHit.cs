using UnityEngine;

// Seviye 9: canavar yanındaki oyuncuya vurur — hasarı ve iki vuruş arası süre türüne göre (döküman 3.1, 3.4)
// Yaklaşır yaklaşmaz değil: kısa bir hazırlık var; kafasından vurulup sersemlerse saldırısı boşa gider
public class Map9MonsterHit : MonoBehaviour
{
    [SerializeField] private int damage = 12;            // tür bilgisi yoksa (eski canavar) bu kullanılır
    [SerializeField] private float interval = 1.5f;
    [SerializeField] private float windUp = 0.3f;        // yaklaşınca ilk vuruşa kadar

    private Map9Monster monster;
    private float nextAttack;

    void Start()
    {
        monster = GetComponent<Map9Monster>();
        if (monster != null)
        {
            damage = Map9MonsterStats.Damage(monster.Kind);
            interval = Map9MonsterStats.AttackInterval(monster.Kind);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<Map9Health>() == null) return;
        nextAttack = Mathf.Max(nextAttack, Time.time + windUp);   // önce kolunu kaldırır
    }

    void OnTriggerStay(Collider other)
    {
        // Who? sadece canı olan: oyuncu
        Map9Health health = other.GetComponent<Map9Health>();
        if (health == null) return;
        if (monster != null && monster.Dead) return;
        if (monster != null && monster.Stunned)
        {
            nextAttack = monster.StunnedUntil + windUp;   // sersemken başladığı vuruş boşa gitti
            return;
        }
        if (Time.time < nextAttack) return;

        // Act: vur, sonraki vuruşu türünün hızına göre planla
        health.TakeDamage(damage);
        nextAttack = Time.time + interval;
    }
}
