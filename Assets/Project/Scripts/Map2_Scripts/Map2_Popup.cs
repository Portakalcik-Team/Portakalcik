using UnityEngine;
using TMPro;

// The rising "+5" that a tree makes when we take its fruit.
public class Map2_Popup : MonoBehaviour
{
    // how fast it rises, how long it lives
    [SerializeField] private float riseSpeed = 0.4f;
    [SerializeField] private float lifetime = 1f;

    private TMP_Text text;
    private float age;   // seconds since it appeared

    void Awake()
    {
        // Awake runs inside Instantiate: before Show is called
        text = GetComponent<TMP_Text>();
    }

    // the tree calls this right after making the copy
    public void Show(string message)
    {
        text.text = message;
    }

    void Update()
    {
        // first person: we turn all the time, so it turns with us
        transform.rotation = Camera.main.transform.rotation;

        // rise, fade out, then remove itself
        age += Time.deltaTime;
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;
        text.alpha = 1f - age / lifetime;
        if (age >= lifetime) Destroy(gameObject);
    }
}
