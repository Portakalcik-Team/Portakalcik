using UnityEngine;

// Hafta 9: Oyuncunun yatay hızına göre MoveSpeed parametresini ve zıplamada Jump tetikleyicisini günceller
public class Map6PlayerAnimator : MonoBehaviour
{
    [Header("Oyuncu Animatör Özelliği")]
    [SerializeField] private Animator animator = null;

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    void Update()
    {
        if (animator == null || rb == null) return;

        // Yalnızca zemin üzerindeki yatay hız (düşüş/zıplama yürüme sayılmaz)
        Vector3 v = rb.linearVelocity;
        v.y = 0f;
        animator.SetFloat("MoveSpeed", v.magnitude);
    }

    // Map6PlayerJump zıplama anında çağırır
    public void Jumped()
    {
        if (animator != null)
        {
            animator.SetTrigger("Jump");
        }
    }
}
