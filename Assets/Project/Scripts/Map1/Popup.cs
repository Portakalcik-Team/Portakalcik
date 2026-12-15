using UnityEngine;
using TMPro;

// Popup prefab'ının üstünde. Dünyada yükselen, solan, sonra kendini silen yazı ("+2", "-3" ...).
// M1Feedback kopyasını yapar ve Show çağırır.
public class Popup : MonoBehaviour
{
    // ne kadar hızlı yükselir, ne kadar yaşar
    [SerializeField] private float riseSpeed = 1.5f;
    [SerializeField] private float lifetime = 1f;

    private TMP_Text text;
    private float age;      // göründüğünden beri geçen saniye
    private Color baseColor = Color.white;

    void Awake()
    {
        // Awake, Instantiate'in içinde çalışır: Show'dan önce
        text = GetComponent<TMP_Text>();
    }

    void Start()
    {
        // kameraya dön: kameraya tutulan bir tabela gibi
        if (Camera.main != null) transform.rotation = Camera.main.transform.rotation;
    }

    // M1Feedback, kopyayı yaptıktan hemen sonra çağırır
    public void Show(string message, Color color)
    {
        text.text = message;
        baseColor = color;
        text.color = color;
    }

    void Update()
    {
        age += Time.deltaTime;

        // yüksel, sol, sonra kendini sil
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;
        text.color = new Color(baseColor.r, baseColor.g, baseColor.b, 1f - age / lifetime);
        if (age >= lifetime) Destroy(gameObject);
    }
}
