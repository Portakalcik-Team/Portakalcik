using UnityEngine;
using UnityEngine.AI;

// The brain of a monster: patrols, and chases when it sees you.
public class Map2_Enemy : MonoBehaviour
{
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float speed = 2f;        // metres per second (we walk 5)
    [SerializeField] private float sightRange = 8f;   // sees you
    [SerializeField] private float loseRange = 12f;   // gives up
    [SerializeField] private float stopRange = 1.3f;  // close enough to bite, never on top of you
    [SerializeField] private Map2_Popup popupPrefab;  // "!" when it sees you

    private NavMeshAgent agent;   // its legs
    private Transform player;     // the one it chases
    private bool chasing;         // false = patrol, true = chase
    private float boredTimer;     // it just gave up: does not look for you until this is 0

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = speed;
    }

    void Start()
    {
        player = GameObject.FindWithTag("Player").transform;
        GoToRandomPoint();
    }

    void Update()
    {
        float distance = Vector3.Distance(transform.position, player.position);

        boredTimer -= Time.deltaTime;
        // Patrol → Chase: you are close and no wall hides you
        if (!chasing && boredTimer <= 0f && distance < sightRange && SeesPlayer())
        {
            chasing = true;
            agent.stoppingDistance = stopRange;
            agent.SetDestination(player.position);
            Say("!");
        }
        // Chase → Patrol: you got away, or it can't reach you
        else if (chasing && (distance > loseRange || NoWayThere()))
        {
            chasing = false;
            boredTimer = 2f;
            agent.stoppingDistance = 0f;
            GoToRandomPoint();
        }

        // chase: follow you · patrol: on to the next point
        if (chasing)
        {
            agent.SetDestination(player.position);
            FacePlayer();
        }
        else if (Arrived()) GoToRandomPoint();
    }

    // walk to one of the patrol points, picked at random
    void GoToRandomPoint()
    {
        int i = Random.Range(0, patrolPoints.Length);
        agent.SetDestination(patrolPoints[i].position);
    }

    // has it reached the point it was walking to?
    bool Arrived()
    {
        return !agent.pathPending && agent.remainingDistance < 0.5f;
    }

    // the path ends before it reaches you (a door is in between)
    bool NoWayThere()
    {
        return !agent.pathPending && agent.pathStatus != NavMeshPathStatus.PathComplete;
    }

    // a straight line from it to you: is the first solid thing on it you?
    bool SeesPlayer()
    {
        if (!Physics.Linecast(transform.position, player.position, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            return true;
        return hit.collider.CompareTag("Player");
    }

    // the agent only turns while it walks: keep looking at you when it stands and bites
    void FacePlayer()
    {
        Vector3 line = player.position - transform.position;
        line.y = 0f;
        if (line.magnitude > stopRange + 1f || line == Vector3.zero) return;
        Quaternion look = Quaternion.LookRotation(line);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 360f * Time.deltaTime);
    }

    void Say(string message)
    {
        Map2_Popup popup = Instantiate(popupPrefab, transform.position + Vector3.up, Quaternion.identity);
        popup.transform.localScale = Vector3.one * 1.5f;
        popup.Show(message);
    }
}
