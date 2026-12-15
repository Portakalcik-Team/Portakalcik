using UnityEngine;

// On the Player root: tells the hand-and-lantern Animator what the body is doing.
public class Map2_PlayerAnimator : MonoBehaviour
{
    // the Animator sits on CameraPivot/ViewModel/Visual - we drag it in
    [SerializeField] private Animator animator;
    private Rigidbody rb;   // the player's body, on this root

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (animator == null) Debug.LogError(name + ": the Animator slot is empty - drag ViewModel/Visual in");
    }

    void Update()
    {
        if (animator == null) return;   // not wired: Start already said so
        // how fast over the floor? leave out up and down
        Vector3 v = rb.linearVelocity;
        v.y = 0f;
        animator.SetFloat("MoveSpeed", v.magnitude);
    }

    // Map2_PlayerJump calls this at the moment of the kick
    public void Jumped()
    {
        if (animator == null) return;
        animator.SetTrigger("Jump");
    }

    // Map2_MonsterHit calls this when a monster touches us
    public void Hit()
    {
        if (animator == null) return;
        animator.SetTrigger("Hit");
    }
}
