using UnityEngine;

// Map3 W09: oyuncunun hizini Animator'a yazar, ziplamayi ve inisi haber verir.
public class M3PlayerAnimator : MonoBehaviour
{
    // Animator, Visual cocugunda durur
    [SerializeField] private Animator animator;

    private Rigidbody rb;         // oyuncunun govdesi, bu kokte
    private M3PlayerCarry carry;  // kargo tasiyor mu?
    private M3PlayerJump jump;    // yerde mi?
    private bool wasGrounded = true;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        carry = GetComponent<M3PlayerCarry>();
        jump = GetComponent<M3PlayerJump>();
    }

    void Update()
    {
        // yerde ne kadar hizli? yukari/asagi haric
        Vector3 v = rb.linearVelocity;
        v.y = 0f;
        animator.SetFloat("MoveSpeed", v.magnitude);

        // kargo varken daha agir yurur
        animator.SetBool("Carrying", carry != null && carry.IsCarrying());

        // havadan yere degdigi an: basilma
        bool grounded = jump != null && jump.IsGrounded();
        if (grounded && !wasGrounded) animator.SetTrigger("Land");
        wasGrounded = grounded;
    }

    // M3PlayerJump ziplama aninda cagirir
    public void Jumped()
    {
        animator.SetTrigger("Jump");
    }
}
