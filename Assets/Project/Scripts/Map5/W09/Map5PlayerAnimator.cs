using UnityEngine;

// W09: Oyuncunun Animator'una ne yaptığını söyler.
// Yürüyor mu (MoveSpeed), zıpladı mı (Jump)? Gerisine Animator karar verir.
public class Map5PlayerAnimator : MonoBehaviour
{
    // Animator, ayaktaki pivot nesnesinde (Map5_Week9_Visual) duruyor
    [SerializeField] private Animator animator;

    private Rigidbody rb;   // oyuncunun gövdesi, bu kök nesnede

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        // Yerde ne kadar hızlı gidiyoruz? Yukarı/aşağı hızı sayma
        Vector3 v = rb.linearVelocity;
        v.y = 0f;
        animator.SetFloat("MoveSpeed", v.magnitude);
    }

    // Map5PlayerJump zıpladığı anda bunu çağırır
    public void Jumped()
    {
        animator.SetTrigger("Jump");
    }
}
