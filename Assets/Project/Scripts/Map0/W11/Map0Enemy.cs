using UnityEngine;
using UnityEngine.AI;

public class Map0Enemy : MonoBehaviour
{
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float sightRange = 8f;
    [SerializeField] private float loseRange = 12f;
    [SerializeField] private float restTime = 1.5f;
    [SerializeField] private GameObject alertMark;

    [Header("Saldırı (Map4'teki can sistemi; tasarım dökümanı 3.4, Diken Böceği Sv.1)")]
    [SerializeField] private int damage = 4;              // bir vuruşun hasarı
    [SerializeField] private float attackInterval = 2f;   // iki vuruş arası saniye
    [SerializeField] private float attackRange = 1.6f;    // bu kadar yakındaysa vurur
    private float nextAttack;

    private NavMeshAgent agent;
    private Transform player;
    private Map0PlayerCarry carry;
    private bool chasing;
    private float restUntil; // bu saate kadar kovalamaz

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (alertMark != null) alertMark.SetActive(false);
    }

    void Start()
    {
        player = GameObject.FindWithTag("Player").transform;
        carry = player.GetComponent<Map0PlayerCarry>();
        GoToRandomPoint();
    }

    public void Setup(Transform[] points, float speed)
    {
        patrolPoints = points;
        agent.speed = speed;
    }

    public bool IsChasing()
    {
        return chasing;
    }

    void Update()
    {
        if (player == null) return;

        float distance = Vector3.Distance(transform.position, player.position);
        bool wants = carry == null || carry.IsCarrying(); // kargo taşıyorsa hedef

        // yakındaysa vur (oyuncunun canı Map0LevelFlow'da)
        if (distance <= attackRange && Time.time >= nextAttack && Map0LevelFlow.Running)
        {
            nextAttack = Time.time + attackInterval;
            Map0LevelFlow.Damage(damage);
        }

        // devriyeden kovalamaya geç
        if (!chasing && wants && Time.time >= restUntil && distance < sightRange && CanSee())
        {
            SetChasing(true);
        }

        if (chasing)
        {
            if (!wants || distance > loseRange)
            {
                // kargo düştüyse biraz uzaklaşsın, oyuncu nefes alsın
                if (!wants) restUntil = Time.time + restTime;
                SetChasing(false);
                GoToRandomPoint();
            }
            else
            {
                agent.SetDestination(player.position);
            }
        }
        else if (Arrived())
        {
            GoToRandomPoint();
        }
    }

    void SetChasing(bool value)
    {
        chasing = value;
        if (alertMark != null) alertMark.SetActive(value);
    }

    bool CanSee()
    {
        // arada duvar yoksa ya da ilk çarpan oyuncunun kendisiyse görür
        if (!Physics.Linecast(transform.position, player.position, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return true;
        return hit.transform == player || hit.transform.IsChildOf(player);
    }

    void GoToRandomPoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;
        int i = Random.Range(0, patrolPoints.Length);
        agent.SetDestination(patrolPoints[i].position);
    }

    bool Arrived()
    {
        return !agent.pathPending && agent.remainingDistance < 0.5f;
    }
}
