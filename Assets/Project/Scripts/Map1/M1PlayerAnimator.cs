using UnityEngine;

// PLAYER'a ekle. Kameranın altındaki "El" objesinin Animator'ünü sürer.
// MoveSpeed: yürüme hızı -> idle / yürüme geçişi. Jump, Throw, Hit: tek seferlik tetikler.
public class M1PlayerAnimator : MonoBehaviour
{
    // El objesindeki Animator (Camera > El). Elle sürükle.
    [SerializeField] private Animator animator;

    private Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (animator == null) return;

        // Yatay hız: düşme ve zıplama yürüme sayılmaz
        float speed = 0f;
        if (!M1PlayerTrigger.Stopped)
        {
            Vector3 v = rb.linearVelocity;   // Unity 6 (eski sürümlerde rb.velocity)
            v.y = 0f;
            speed = v.magnitude;
        }
        animator.SetFloat("MoveSpeed", speed);
    }

    // M1PlayerJump zıpladığı anda çağırır
    public void Jumped() { if (animator != null) animator.SetTrigger("Jump"); }

    // M1PlayerThrow meyveyi fırlattığı anda çağırır
    public void Threw() { if (animator != null) animator.SetTrigger("Throw"); }

    // M1PlayerTrigger hasar aldığı anda çağırır
    public void Hit() { if (animator != null) animator.SetTrigger("Hit"); }
}
