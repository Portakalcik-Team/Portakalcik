using UnityEngine;
using UnityEngine.AI;

// Seviye 9: Portakal Hırsızı — devriye gezer; elinde portakal varsa ve seni görürse kovalar (Hafta 11)
// Kural (oyuncunun okuyabileceği): "portakal taşıyan avlanır · eli boş olan güvende"
public class Map9Enemy : MonoBehaviour
{
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float sightRange = 8f;    // seni görür
    [SerializeField] private float loseRange = 12f;    // vazgeçer
    [SerializeField] private float restTime = 2f;      // vazgeçince kaç saniye seni rahat bırakır

    // yeni (Map9): durumu rengi ve sesiyle söyler — birinci şahısta arkandan gelir, duyman lazım
    [SerializeField] private Renderer body;
    [SerializeField] private Color patrolColor = new Color32(0x8E, 0x44, 0xAD, 255);   // mor: devriye
    [SerializeField] private Color chaseColor = new Color32(0xE7, 0x4C, 0x3C, 255);    // kırmızı: kovalıyor
    [SerializeField] private AudioClip alertSound;

    private NavMeshAgent agent;   // bacakları
    private Transform player;     // kovaladığı
    private Map9Carry carry;      // oyuncunun eli: portakal var mı?
    private AudioSource voice;    // 3D ses: nereden geldiğini duyarsın
    private bool chasing;         // false = devriye, true = kovalama
    private float restUntil;      // bu ana kadar kovalamaz

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();   // Setup'tan önce
        voice = GetComponent<AudioSource>();
    }

    void Start()
    {
        // dünyanın geri kalanı: oyuncuyu bul (Map9Carry sadece oyuncuda var)
        carry = FindAnyObjectByType<Map9Carry>();
        player = carry.transform;
        ShowState();
        GoToRandomPoint();
    }

    // dalga gönderici, kopyayı yapar yapmaz bunu çağırır
    public void Setup(Transform[] points, float speed)
    {
        patrolPoints = points;
        agent.speed = speed;
    }

    void Update()
    {
        // ne kadar uzaktasın — ve seni istiyor mu?
        float distance = Vector3.Distance(transform.position, player.position);
        bool wants = carry.IsCarrying() && Time.time >= restUntil;

        // Devriye → Kovala: istiyor, yakınsın ve duvar arkasında değilsin
        if (!chasing && wants && distance < sightRange && CanSee())
        {
            chasing = true;
            ShowState();
            voice.PlayOneShot(alertSound);   // "seni gördüm!"
        }

        // Kovala → Devriye: artık istemiyor ya da kaçtın
        if (chasing && (!wants || distance > loseRange))
        {
            chasing = false;
            restUntil = Time.time + restTime;   // portakalı düşürttü: hemen tekrar saldırmasın
            ShowState();
            GoToRandomPoint();
        }

        // kovalarken: peşinden · devriyede: sıradaki noktaya
        if (chasing) agent.SetDestination(player.position);
        else if (Arrived()) GoToRandomPoint();
    }

    // devriye noktalarından rastgele birine yürü
    void GoToRandomPoint()
    {
        int i = Random.Range(0, patrolPoints.Length);
        agent.SetDestination(patrolPoints[i].position);
    }

    // gittiği noktaya vardı mı?
    bool Arrived()
    {
        return !agent.pathPending && agent.remainingDistance < 0.5f;
    }

    // labirentte duvarın arkasını göremez (derste "stretch": Physics.Linecast)
    bool CanSee()
    {
        Vector3 eye = transform.position + Vector3.up * 0.5f;    // vizörün hizası
        Vector3 target = player.position + Vector3.up * 1f;      // oyuncunun göğsü
        // aradaki ilk katı şey oyuncunun kendisiyse görüyor (tetikleyiciler sayılmaz)
        if (!Physics.Linecast(eye, target, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) return true;
        return hit.transform == player;
    }

    // mor = devriye · kırmızı = kovalıyor
    void ShowState()
    {
        body.material.color = chasing ? chaseColor : patrolColor;
    }
}
