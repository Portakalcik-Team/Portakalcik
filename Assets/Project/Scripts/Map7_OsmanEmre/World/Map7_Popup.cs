using UnityEngine;
using TMPro;

// Map 7 yükselen 3D puan yazısı (W10: Popup, örn. "+1" / "+3").
// Meyvenin koparıldığı dünya konumunda belirir, kameraya döner, yükselerek şeffaflaşır ve 1 sn sonra kendini siler.
public class Map7_Popup : MonoBehaviour
{
    [SerializeField] private float riseSpeed = 1.5f;
    [SerializeField] private float lifetime = 1f;

    private TMP_Text text;
    private float age;

    void Awake()
    {
        // Awake, Instantiate içinde çalışır: Show çağrılmadan önce TMP_Text hazır olur (Slayt 30)
        text = GetComponent<TMP_Text>();
    }

    void Start()
    {
        FaceCamera();
    }

    // Oluşturulduktan hemen sonra çağrılır
    public void Show(string message)
    {
        if (text == null) text = GetComponent<TMP_Text>();
        if (text != null) text.text = message;
    }

    public void Show(string message, Color color)
    {
        Show(message);
        if (text != null) text.color = color;
    }

    void Update()
    {
        age += Time.deltaTime;
        transform.position += Vector3.up * (riseSpeed * Time.deltaTime);
        FaceCamera();

        if (text != null) text.alpha = 1f - age / lifetime;
        if (age >= lifetime) Destroy(gameObject);
    }

    void FaceCamera()
    {
        Camera cam = Camera.main;
        if (cam != null) transform.rotation = cam.transform.rotation;
    }

    // Prefab atanmışsa onu kopyalar, atanmamışsa çalışma anında 3D TMP oluşturur
    public static Map7_Popup Spawn(Map7_Popup prefab, Vector3 spot, string message, Color color)
    {
        Map7_Popup popup;
        if (prefab != null)
        {
            popup = Instantiate(prefab, spot, Quaternion.identity);
        }
        else
        {
            GameObject go = new GameObject("Map7_Popup_Runtime");
            go.transform.position = spot;
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            tmp.fontSize = 8f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(4f, 2f);
            popup = go.AddComponent<Map7_Popup>();
        }
        popup.Show(message, color);
        return popup;
    }
}
