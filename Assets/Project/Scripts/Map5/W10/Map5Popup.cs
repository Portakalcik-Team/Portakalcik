using UnityEngine;
using TMPro;

// W10: Teslim yerinde çıkan "+3" yazısı. Yükselir, solar ve kendini siler.
public class Map5Popup : MonoBehaviour
{
    // ne kadar hızlı yükselir, kaç saniye yaşar
    [SerializeField] private float riseSpeed = 1.5f;
    [SerializeField] private float lifetime = 1f;

    private TMP_Text text;
    private float age;   // ortaya çıktığından beri geçen saniye

    void Awake()
    {
        // Awake, Instantiate'in içinde çalışır: Show çağrılmadan önce yazı hazır olur
        text = GetComponent<TMP_Text>();
    }

    void Start()
    {
        // kameraya dön, yazı düz okunsun
        transform.rotation = Camera.main.transform.rotation;
    }

    // teslim alanı kopyayı yapar yapmaz bunu çağırır
    public void Show(string message)
    {
        text.text = message;
    }

    void Update()
    {
        age += Time.deltaTime;
        // yüksel, sol, sonra kendini sil
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;
        text.alpha = 1f - age / lifetime;
        if (age >= lifetime) Destroy(gameObject);
    }
}
