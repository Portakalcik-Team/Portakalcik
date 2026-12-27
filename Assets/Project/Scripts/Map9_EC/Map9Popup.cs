using UnityEngine;
using TMPro;

// Seviye 9: teslimde yükselen "+1" / "+3" — dünyada duran 3D yazı (Hafta 10)
public class Map9Popup : MonoBehaviour
{
    // ne hızla yükselir, ne kadar yaşar
    [SerializeField] private float riseSpeed = 1f;
    [SerializeField] private float lifetime = 1f;

    private TMP_Text text;
    private float age;   // belireli kaç saniye oldu

    void Awake()
    {
        // Awake, Instantiate'in içinde çalışır: Show çağrılmadan önce
        text = GetComponent<TMP_Text>();
    }

    void Start()
    {
        FaceCamera();
    }

    // çıkış, kopyayı yapar yapmaz bunu çağırır
    public void Show(string message)
    {
        text.text = message;
    }

    // canavar hasarı / puanı: renkli (kafa sarı, gövde turuncu …)
    public void Show(string message, Color color)
    {
        text.text = message;
        text.color = color;
    }

    void Update()
    {
        age += Time.deltaTime;

        // yüksel, solup git, sonra kendini sil
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;
        FaceCamera();   // birinci şahıs: oyuncu başını çevirse de yazı ona baksın
        text.alpha = 1f - age / lifetime;
        if (age >= lifetime) Destroy(gameObject);
    }

    // kameraya tutulan bir tabela gibi: kameranın açısıyla aynı
    void FaceCamera()
    {
        transform.rotation = Camera.main.transform.rotation;
    }
}
