using UnityEngine;

public class Map0PlayerAnimator : MonoBehaviour
{
    // Animator çocuk Visual nesnesinde, burada referansı tutulur
    [SerializeField] private Animator animator;

    // animasyon parametrelerinin kısa yolları
    private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int CarryingHash = Animator.StringToHash("Carrying");

    private Rigidbody rb;
    private Map0PlayerMove move;

    void Start()
    {
        // bir kere bul
        rb = GetComponent<Rigidbody>();
        move = GetComponent<Map0PlayerMove>();
    }

    void Update()
    {
        // yatay hız (yukarı-aşağı hariç)
        Vector3 v = rb.linearVelocity;
        v.y = 0f;
        float speed = v.magnitude;

        // buzda girdi yokken kayarken yürüme animasyonu yalan söylemesin
        if (move != null && !move.IsSteering()) speed = 0f;

        animator.SetFloat(MoveSpeedHash, speed);
    }

    // zıplama anında gövde de göstersin
    public void Jumped()
    {
        animator.SetTrigger(JumpHash);
    }

    // kargo taşıma durumu
    public void SetCarrying(bool carrying)
    {
        animator.SetBool(CarryingHash, carrying);
    }
}
