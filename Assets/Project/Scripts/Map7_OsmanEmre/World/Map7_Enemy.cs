using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Dalga düşmanının beyni (W11): NavMesh üzerinde rastgele devriye noktalarına yürür,
// oyuncu 8 m içindeyse ve görüyorsa kovalar, 12 m dışına çıkarsa pes edip devriyeye döner.
// İki menzil (8 / 12) düşmanın her karede kovala-bırak yapıp titremesini engeller.
// Kural (oyuncunun okuyabileceği): "Yakınından geçersen kovalar. Altın Portakal taşırsan seni daha uzaktan fark eder."
public class Map7_Enemy : MonoBehaviour
{
    [SerializeField] private float sightRange = 8f;       // bu mesafede görür
    [SerializeField] private float loseRange = 12f;       // bu mesafeden uzaksa pes eder
    [SerializeField] private float goldenFactor = 1.5f;   // Altın Portakal taşıyana menzil çarpanı

    private NavMeshAgent agent;
    private Transform player;
    private Map7_Score score;
    private List<Vector3> patrolPoints = new List<Vector3>();
    private bool chasing;
    private float repathTimer;

    // WaveSpawner kopyayı oluşturunca hemen çağırır (Start'tan önce)
    public void Setup(List<Vector3> points, float speed, float sight, float lose)
    {
        agent = GetComponent<NavMeshAgent>();
        patrolPoints = points;
        sightRange = sight;
        loseRange = lose;
        if (agent != null) agent.speed = speed;
    }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            score = p.GetComponent<Map7_Score>();
        }
        GoToRandomPoint();
    }

    // Meyve isabet edince Map7_EnemyLook bu bileşeni kapatır (dondurma / ölüm): bacaklar da dursun
    void OnEnable()
    {
        if (agent != null && agent.isOnNavMesh) agent.isStopped = false;
    }

    void OnDisable()
    {
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
    }

    void Update()
    {
        if (agent == null || !agent.isOnNavMesh || player == null) return;

        // Altın Portakal taşıyan oyuncuyu daha uzaktan fark eder (W06 "büyük ödülün bedeli")
        float mult = (score != null && score.Load() > 0f) ? goldenFactor : 1f;

        Vector3 diff = player.position - transform.position;
        diff.y = 0f;
        float distance = diff.magnitude;

        // Devriye -> Kovala: yakın ve duvar arkasında değil
        if (!chasing && distance < sightRange * mult && CanSee()) chasing = true;

        // Kovala -> Devriye: kaçıp uzaklaştı
        if (chasing && distance > loseRange * mult)
        {
            chasing = false;
            GoToRandomPoint();
        }

        if (chasing)
        {
            // Her karede değil, 0.2 sn'de bir yeni yol hesapla
            repathTimer -= Time.deltaTime;
            if (repathTimer <= 0f)
            {
                repathTimer = 0.2f;
                agent.SetDestination(player.position);
            }
        }
        else if (Arrived())
        {
            GoToRandomPoint();
        }
    }

    // Duvarın arkasındakini görmesin (W11 Stretch: Physics.Linecast)
    bool CanSee()
    {
        Vector3 from = transform.position + Vector3.up * 0.8f;
        Vector3 to = player.position;
        RaycastHit hit;
        if (Physics.Linecast(from, to, out hit, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(player)) return true;
            if (hit.transform.IsChildOf(transform)) return true;
            return false;
        }
        return true;
    }

    void GoToRandomPoint()
    {
        if (patrolPoints == null || patrolPoints.Count == 0 || agent == null || !agent.isOnNavMesh) return;
        int i = Random.Range(0, patrolPoints.Count);
        agent.SetDestination(patrolPoints[i]);
    }

    bool Arrived()
    {
        if (agent.pathPending) return false;
        if (agent.pathStatus != NavMeshPathStatus.PathComplete) return true;   // ulaşılamayan nokta: yenisini seç
        return agent.remainingDistance < 0.6f;
    }
}
