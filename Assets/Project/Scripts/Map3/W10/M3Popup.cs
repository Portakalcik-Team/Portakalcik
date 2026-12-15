using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshPro))]
public class M3Popup : MonoBehaviour
{
    [SerializeField] private float riseSpeed = 1.5f;
    [SerializeField, Min(0.01f)] private float lifetime = 1f;
    private TMP_Text label;
    private Camera view;
    private float age;

    void Awake()
    {
        label = GetComponent<TextMeshPro>();
        view = Camera.main;
    }

    public void Show(int points)
    {
        label.text = "+" + points;
    }

    void LateUpdate()
    {
        // Son teslimde tur dursa bile efekt tamamlansin.
        age += Time.unscaledDeltaTime;
        if (view != null) transform.rotation = view.transform.rotation;
        transform.position += Vector3.up * (riseSpeed * Time.unscaledDeltaTime);
        label.alpha = Mathf.Clamp01(1f - age / lifetime);
        if (age >= lifetime) Destroy(gameObject);
    }
}
