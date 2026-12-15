using UnityEngine;

// On the Player: one step sound for every few metres we walk.
public class Map2_Footsteps : MonoBehaviour
{
    [SerializeField] private AudioClip[] steps;          // a few different ones, or it sounds like a machine
    [SerializeField] private float walkStep = 2f;        // metres between two steps
    [SerializeField] private float sprintStep = 2.5f;    // longer steps when we run
    [SerializeField] private float volume = 0.35f;       // we hear them all the time: keep them soft

    private Rigidbody rb;
    private AudioSource voice;
    private Map2_PlayerMove move;
    private Map2_PlayerJump jump;
    private float walked;   // metres since the last step

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        voice = GetComponent<AudioSource>();
        move = GetComponent<Map2_PlayerMove>();
        jump = GetComponent<Map2_PlayerJump>();
    }

    void Update()
    {
        if (voice == null || steps.Length == 0) return;

        // no keys pressed, in the air, or sliding on ice: no steps
        if (move.MoveInput == Vector2.zero || !move.HasGrip || !jump.IsGrounded())
        {
            walked = 0f;
            return;
        }

        // count metres over the floor, not seconds: faster = more steps
        Vector3 v = rb.linearVelocity;
        v.y = 0f;
        walked += v.magnitude * Time.deltaTime;

        float stepLength = move.IsSprinting ? sprintStep : walkStep;
        if (walked < stepLength) return;

        walked = 0f;
        voice.PlayOneShot(steps[Random.Range(0, steps.Length)], volume);
    }
}
