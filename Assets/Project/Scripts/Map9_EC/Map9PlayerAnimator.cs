using UnityEngine;

// Seviye 9: gövde ne yaptığını gösterir — durur, yürür, taşır, zıplar (Hafta 9)
public class Map9PlayerAnimator : MonoBehaviour
{
    // Animator, Visual çocuğunda
    [SerializeField] private Animator animator;

    private Rigidbody rb;       // oyuncunun gövdesi, bu kökte
    private Map9Carry carry;    // elinde portakal var mı?

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        carry = GetComponent<Map9Carry>();
    }

    void Update()
    {
        // zeminde ne kadar hızlı? yukarı-aşağıyı sayma
        Vector3 v = rb.linearVelocity;
        v.y = 0f;
        animator.SetFloat("MoveSpeed", v.magnitude);

        // portakal elindeyse ağır yürüyüş
        animator.SetBool("Carrying", carry != null && carry.IsCarrying());
    }

    // Map9PlayerJump tekme anında bunu çağırır
    public void Jumped()
    {
        animator.SetTrigger("Jump");
    }
}
