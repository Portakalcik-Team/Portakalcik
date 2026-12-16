using UnityEngine;
using TMPro;

public class Map0Popup : MonoBehaviour
{
    [SerializeField] private float riseSpeed = 1.5f;
    [SerializeField] private float lifetime = 1f;

    private TMP_Text text;
    private float age;

    void Awake()
    {
        text = GetComponent<TMP_Text>(); // Awake: Instantiate içinde, Show'dan önce çalışır
    }

    void Start()
    {
        if (Camera.main != null) transform.rotation = Camera.main.transform.rotation;
    }

    public void Show(string message)
    {
        text.text = message;
    }

    void Update()
    {
        age += Time.deltaTime;
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;
        text.alpha = 1f - age / lifetime;
        if (age >= lifetime) Destroy(gameObject);
    }
}
