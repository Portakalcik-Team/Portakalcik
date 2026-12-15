using UnityEngine;
using TMPro;

// Hafta 10: Teslimat anında kargo konumunda beliren, yükselen ve solarak yok olan "+3" metni
public class Map6Popup : MonoBehaviour
{
    [Header("Yükselen Puan Metni Özelliği")]
    [SerializeField] private float riseSpeed = 1.5f;
    [SerializeField] private float lifetime = 1f;

    private TMP_Text text;
    private float age;

    void Awake()
    {
        // Awake, Instantiate içinde Show() çağrılmadan önce çalışır
        text = GetComponent<TMP_Text>();
    }

    void Start()
    {
        // Kameraya dönük durması için ana kameranın yönünü al
        if (Camera.main != null)
        {
            transform.rotation = Camera.main.transform.rotation;
        }
    }

    // Teslimat alanı kopyayı oluşturduktan hemen sonra çağırır
    public void Show(string message)
    {
        if (text != null)
        {
            text.text = message;
        }
    }

    void Update()
    {
        age += Time.deltaTime;

        transform.position += Vector3.up * riseSpeed * Time.deltaTime;
        if (text != null && lifetime > 0f)
        {
            text.alpha = 1f - age / lifetime;
        }

        if (age >= lifetime)
        {
            Destroy(gameObject);
        }
    }
}
