using UnityEngine;
using UnityEngine.AI;

// W11: Kargo hırsızı. Devriye gezer; kargo taşıyan oyuncuyu yakında görürse kovalar.
// Dokununca kargoyu düşürme işini aynı nesnedeki Map5Hazard yapar.
public class Map5Enemy : MonoBehaviour
{
    [SerializeField] private Transform[] patrolPoints;   // devriye noktaları
    [SerializeField] private float sightRange = 8f;      // bu kadar yakında seni görür
    [SerializeField] private float loseRange = 12f;      // bu kadar uzakta vazgeçer

    private NavMeshAgent agent;      // bacakları
    private Transform player;        // kovaladığı oyuncu
    private Map5PlayerCarry carry;   // kargo sistemi yoksa null
    private bool chasing;            // false = devriye, true = kovalama

    void Awake()
    {
        // Awake, Instantiate'in içinde çalışır: Setup'tan önce hazır olur
        agent = GetComponent<NavMeshAgent>();
    }

    void Start()
    {
        player = GameObject.FindWithTag("Player").transform;
        carry = player.GetComponent<Map5PlayerCarry>();
        GoToRandomPoint();
    }

    // Dalga scripti kopyayı yapar yapmaz bunu çağırır
    public void Setup(Transform[] points, float speed)
    {
        patrolPoints = points;
        agent.speed = speed;
    }

    void Update()
    {
        float distance = Vector3.Distance(transform.position, player.position);
        // Ne istiyor? Kargoyu: oyuncunun elleri boşsa ilgilenmez
        bool wants = carry == null || carry.IsCarrying();

        // Yakında kargo var: kovalamaya başla
        if (!chasing && wants && distance < sightRange)
        {
            chasing = true;
        }

        // Kargo gitti ya da oyuncu uzaklaştı: devriyeye dön
        if (chasing && (!wants || distance > loseRange))
        {
            chasing = false;
            GoToRandomPoint();
        }

        if (chasing) agent.SetDestination(player.position);
        else if (Arrived()) GoToRandomPoint();
    }

    // Rastgele bir devriye noktasına yürü
    void GoToRandomPoint()
    {
        int i = Random.Range(0, patrolPoints.Length);
        agent.SetDestination(patrolPoints[i].position);
    }

    // Gittiği noktaya vardı mı?
    bool Arrived()
    {
        return !agent.pathPending && agent.remainingDistance < 0.5f;
    }
}
