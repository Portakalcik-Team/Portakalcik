using UnityEngine;

// Map 7 oyuncu animasyon sürücüsü (W09):
// Kök Player objesinde durur, Rigidbody'nin yatay hızını ölçüp Visual üzerindeki Animator'a MoveSpeed yazar;
// zıplama anında Jump, düşman temas ettiğinde Hit trigger'ını ateşler.
public class Map7_PlayerAnimator : MonoBehaviour
{
    // Animator, ayak pivotlu Visual alt objesinde durur
    [SerializeField] private Animator animator;

    private Rigidbody rb;

    public void Configure(Animator anim)
    {
        animator = anim;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        EnsureAnimator();
    }

    void EnsureAnimator()
    {
        if (animator != null) return;
        Transform vis = transform.Find("Visual");
        if (vis != null) animator = vis.GetComponent<Animator>();
    }

    void Update()
    {
        EnsureAnimator();
        if (animator == null || animator.runtimeAnimatorController == null || rb == null) return;

        // Zemin üzerindeki yatay hız (düşme ve zıplama Y bileşeni hariç)
        Vector3 v = rb.linearVelocity;
        v.y = 0f;
        animator.SetFloat("MoveSpeed", v.magnitude);
    }

    // Map7_PlayerJump zıplama anında çağırır
    public void Jumped()
    {
        EnsureAnimator();
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetTrigger("Jump");
    }

    // Düşman oyuncuya çarptığında çağrılır (Slayt 47: seçmeli 4. klip — Hit flinch)
    public void Hit()
    {
        EnsureAnimator();
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetTrigger("Hit");
    }
}
