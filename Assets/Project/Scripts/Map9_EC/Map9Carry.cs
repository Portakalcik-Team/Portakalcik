using UnityEngine;

// Seviye 9: oyuncunun eli, portakalı taşır
public class Map9Carry : MonoBehaviour
{
    // başın üstündeki nokta (CarryPoint)
    [SerializeField] private Transform carryPoint;
    [SerializeField] private AudioClip pickupSound;   // yeni (Hafta 10)

    private Map9Portakal carried;    // null = eller boş
    private Rigidbody rb;
    private float baseMass;          // portakalsız kütle
    private AudioSource voice;       // yeni: oyuncunun hoparlörü

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        baseMass = rb.mass;
        voice = GetComponent<AudioSource>();
    }

    public bool IsCarrying()
    {
        return carried != null;
    }

    // oyuncu bir tetikleyiciye girince
    void OnTriggerEnter(Collider other)
    {
        Map9Portakal portakal = other.GetComponent<Map9Portakal>();
        if (portakal == null) return;          // portakal değil
        if (IsCarrying()) return;              // eller dolu
        if (!portakal.CanBePickedUp()) return; // az önce düştü

        carried = portakal;
        portakal.PickUp(carryPoint);
        rb.mass = baseMass + portakal.Weight();   // ağır portakal zıplamayı düşürür
        voice.pitch = Random.Range(0.9f, 1.1f);    // yeni: 50. kerede de bıktırmasın
        voice.PlayOneShot(pickupSound);           // yeni: kısa bir blip
        Debug.Log("Portakal elinde — çıkışa götür!");
    }

    // canavarlar bunu çağırır
    public void DropPortakal()
    {
        if (!IsCarrying()) return;
        carried.Drop();
        carried = null;
        rb.mass = baseMass;
        Debug.Log("Portakal düştü! Geri al.");
    }

    // çıkış bunu çağırır: portakalı verir, eller boşalır
    public Map9Portakal HandOver()
    {
        Map9Portakal portakal = carried;
        carried = null;
        rb.mass = baseMass;
        return portakal;
    }
}