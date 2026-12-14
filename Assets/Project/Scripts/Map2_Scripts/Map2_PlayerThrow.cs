using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

// On the Player: the Attack action (left mouse button) throws one tangerine where we look.
public class Map2_PlayerThrow : MonoBehaviour
{
    [SerializeField] private Map2_ThrownFruit fruitPrefab;
    [SerializeField] private float throwSpeed = 18f;   // metres per second
    [SerializeField] private float cooldown = 0.35f;   // seconds between two throws
    [SerializeField] private AudioClip throwSound;
    [SerializeField] private TMP_Text ammoText;        // on the HUD

    private InputAction attackAction;
    private Map2_FruitBag bag;
    private AudioSource voice;
    private Collider body;
    private float timer;   // seconds until we may throw again

    void Start()
    {
        attackAction = InputSystem.actions.FindAction("Attack");
        bag = GetComponent<Map2_FruitBag>();
        voice = GetComponent<AudioSource>();
        body = GetComponent<Collider>();
    }

    void Update()
    {
        // the round is over (time stopped): the mouse clicks buttons now
        if (Time.timeScale == 0f) return;

        ammoText.text = "Tangerines " + bag.Count(Map2_FruitType.Tangerine);

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        if (!attackAction.WasPressedThisFrame()) return;
        Throw();
    }

    public void Throw()
    {
        if (!bag.TakeOne(Map2_FruitType.Tangerine)) return;   // the bag is empty
        timer = cooldown;

        // starts inside our own body, so it can never start behind a wall
        Transform eyes = Camera.main.transform;
        Vector3 start = eyes.position + eyes.forward * 0.3f;
        Map2_ThrownFruit fruit = Instantiate(fruitPrefab, start, eyes.rotation);
        Physics.IgnoreCollision(fruit.GetComponent<Collider>(), body);
        fruit.GetComponent<Rigidbody>().linearVelocity = eyes.forward * throwSpeed;

        if (voice != null && throwSound != null) voice.PlayOneShot(throwSound);
    }
}
