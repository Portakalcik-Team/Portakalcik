using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(M3Hazard))]
public class M3Enemy : MonoBehaviour
{
    [SerializeField, Min(0)] private float sightRange = 8f;
    [SerializeField, Min(0)] private float loseRange = 12f;
    [SerializeField, Min(0)] private float guardSight = 5f;
    [SerializeField, Min(0)] private float guardLose = 7f;

    private NavMeshAgent agent;
    private Transform[] patrolPoints;
    private M3PlayerCarry player;
    private int lastPoint = -1;
    private float nextCheck;
    private bool chasing;
    private bool guard;
    private Vector3 gate;
    private Vector3 checkpoint;

    void Awake() => agent = GetComponent<NavMeshAgent>();

    public void Setup(Transform[] points, float speed, M3PlayerCarry target, bool isGuard)
    {
        patrolPoints = points;
        player = target;
        agent.speed = speed;
        guard = isGuard;
        if (guard)
        {
            gate = transform.position - Vector3.up * agent.baseOffset;
            checkpoint = NearestCheckpoint();
            ShowGuard();
        }
        Patrol();
    }

    // Labirentte kuş uçuşu yakın olan nokta duvarın öbür tarafında olabilir.
    private Vector3 NearestCheckpoint()
    {
        var path = new NavMeshPath();
        float shortest = float.PositiveInfinity;
        Vector3 nearest = gate;
        foreach (var point in patrolPoints)
        {
            if (!agent.CalculatePath(point.position, path) ||
                path.status != NavMeshPathStatus.PathComplete) continue;
            Vector3[] corners = path.corners;
            float length = 0f;
            for (int i = 1; i < corners.Length; i++)
                length += Vector3.Distance(corners[i - 1], corners[i]);
            if (length < 1f || length >= shortest) continue;
            nearest = point.position;
            shortest = length;
        }
        return nearest;
    }

    private void ShowGuard()
    {
        gameObject.name = "Map3_Nobetci";
        var colors = new MaterialPropertyBlock();
        Color teal = new Color32(0, 151, 151, 255);
        colors.SetColor("_BaseColor", teal);
        colors.SetColor("_EmissionColor", teal * 0.3f);
        GetComponent<Renderer>().SetPropertyBlock(colors);

        Transform visor = transform.Find("Visor");
        visor.localScale = new Vector3(0.74f, 0.13f, 0.3f);
        Transform stripe = Instantiate(visor, transform);
        stripe.name = "GuardStripe";
        stripe.localPosition = visor.localPosition + Vector3.down * 0.24f;
    }

    [Header("Saldırı (Map4'teki can sistemi; tasarım dökümanı 3.4, Orman Tilkisi Sv.3)")]
    [SerializeField] private int damage = 10;               // bir vuruşun hasarı
    [SerializeField] private float attackInterval = 1.5f;   // iki vuruş arası saniye
    [SerializeField] private float attackRange = 1.6f;      // bu kadar yakındaysa vurur
    private float nextAttack;

    void Update()
    {
        if (Time.timeScale == 0f) return;
        // yakındaysa vur (oyuncunun canı M3LevelFlow'da)
        if (player && Time.time >= nextAttack && M3LevelFlow.Running
            && (player.transform.position - transform.position).sqrMagnitude <= attackRange * attackRange)
        {
            nextAttack = Time.time + attackInterval;
            M3LevelFlow.Damage(damage);
        }
        if (Time.time < nextCheck || !agent.isOnNavMesh) return;
        nextCheck = Time.time + 0.1f;

        if (player && player.IsCarrying())
        {
            Vector3 target = player.transform.position;
            float range = guard ? (chasing ? guardLose : guardSight) : (chasing ? loseRange : sightRange);
            if ((target - transform.position).sqrMagnitude < range * range)
            {
                if (CanSee(target) && NavMesh.SamplePosition(target, out var hit, 2f, agent.areaMask))
                {
                    chasing = true;
                    agent.SetDestination(hit.position);
                    return;
                }
                // Köşeyi dönen oyuncunun yalnızca son görüldüğü yere git.
                if (!guard && chasing && !Arrived()) return;
            }
        }

        if (chasing || Arrived()) Patrol();
    }

    bool CanSee(Vector3 target)
    {
        return !Physics.Linecast(transform.position, target, out var hit,
                   Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
               || hit.collider.GetComponentInParent<M3PlayerCarry>() == player;
    }

    bool Arrived() => !agent.pathPending &&
        (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete || agent.remainingDistance < 0.5f);

    void Patrol()
    {
        bool returning = chasing;
        chasing = false;
        if (!agent.isOnNavMesh || patrolPoints == null || patrolPoints.Length == 0) return;
        if (guard)
        {
            // Takip bitince önce kendi kapısına dön.
            bool headingToGate = returning || lastPoint == 1;
            lastPoint = headingToGate ? 0 : 1;
            agent.SetDestination(headingToGate ? gate : checkpoint);
            return;
        }
        // Aynı hedefi üst üste seçme.
        int count = patrolPoints.Length;
        int index = Random.Range(0, lastPoint < 0 || count == 1 ? count : count - 1);
        if (count > 1 && lastPoint >= 0 && index >= lastPoint) index++;
        lastPoint = index;
        agent.SetDestination(patrolPoints[index].position);
    }
}
