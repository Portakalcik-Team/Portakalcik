using UnityEngine;
using Unity.Cinemachine;   // W05: kamera sarsıntısı için

// Map5'in canavarı (Labirent Hayaleti, Quaternius Ghost modeli): iki nokta arasında devriye gezer ve hep oyuncuya bakar.
// Oyuncuya değerse kargosunu düşürür ve onu geri iter.
public class Map5Canavar : MonoBehaviour
{
    [SerializeField] private Transform pointB;        // devriyenin B noktası
    [SerializeField] private Transform player;        // bakacağı oyuncu
    [SerializeField] private float speed = 2.5f;      // saniyede kaç metre
    [SerializeField] private float pushForce = 10f;   // oyuncuyu ne kadar iter
    [SerializeField] private AudioClip hitSound;      // W10: çarpınca çalacak ses (boş kalabilir)
    [SerializeField] private int damage = 18;         // değince verdiği hasar (tasarım dökümanı 3.4, Kök Golemi Sv.5)
    [SerializeField] private float attackInterval = 2.5f;   // iki vuruş arası saniye
    private float nextAttack;

    private Vector3 pointA;          // A noktası = başladığı yer
    private bool goingToB = true;
    private CinemachineImpulseSource shake;   // W05: null = sarsıntı yok

    void Start()
    {
        pointA = transform.position;
        shake = GetComponent<CinemachineImpulseSource>();   // W05
    }

    void Update()
    {
        // A ile B arasında gidip gel
        Vector3 target = goingToB ? pointB.position : pointA;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
        if (transform.position == target) goingToB = !goingToB;

        // Hep oyuncuya bak (sadece yatayda dön)
        Vector3 look = player.position - transform.position;
        look.y = 0f;
        if (look != Vector3.zero) transform.rotation = Quaternion.LookRotation(look);
    }

    // Algıla: bir şey canavara değdi
    void OnTriggerEnter(Collider other)
    {
        // Kim? Sadece oyuncu (Map5PlayerCarry onda var)
        Map5PlayerCarry carry = other.GetComponent<Map5PlayerCarry>();
        if (carry == null) return;

        // Yap: can azalt (Map5LevelFlow), kargoyu düşür, oyuncuyu geriye ve biraz yukarı it
        if (Time.time >= nextAttack)
        {
            nextAttack = Time.time + attackInterval;
            Map5LevelFlow.Damage(damage);
        }
        carry.DropCargo();
        Vector3 push = other.transform.position - transform.position;
        push.y = 0f;
        other.attachedRigidbody.AddForce((push.normalized + Vector3.up * 0.5f) * pushForce, ForceMode.Impulse);
        Debug.Log("Canavar seni yakaladı!");

        // W05: kameraya kısa bir sarsıntı gönder
        if (shake != null) shake.GenerateImpulse();

        // W10: çarpma sesini oyuncunun hoparlörü çalar
        AudioSource voice = other.GetComponent<AudioSource>();
        if (voice != null && hitSound != null) voice.PlayOneShot(hitSound);
    }
}
