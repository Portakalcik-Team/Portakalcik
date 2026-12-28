using UnityEngine;

public class Map8_Enemy : MonoBehaviour
{
    // Map4'teki can sistemi (tasarım dökümanı 3.4, Gölge Yarasa Sv.8): oyuncunun canı Map8_LevelFlow'da
    [SerializeField] private int damage = 13;
    [SerializeField] private float attackInterval = 1f;
    private float nextAttack;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Hit();
            if (Map8_GameManager.Instance != null)
            {
                Map8_GameManager.Instance.PuanEksilt(1);
            }
        }
    }

    // Oyuncu canavarın içinde kalırsa her aralıkta bir vurur
    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player")) Hit();
    }

    private void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player")) Hit();
    }

    private void Hit()
    {
        if (Time.time < nextAttack || !Map8_LevelFlow.Running) return;
        nextAttack = Time.time + attackInterval;
        Map8_LevelFlow.Damage(damage);
    }

    /*
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            if (Map8_GameManager.Instance != null)
            {
                Map8_GameManager.Instance.PuanEksilt(1);
            }
        }
    }
    */
}
