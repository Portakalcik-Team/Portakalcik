using UnityEngine;
using UnityEngine.InputSystem;

// Seviye 9: oyuncu WASD / sol çubukla yürür — baktığı yöne göre (birinci şahıs)
// Yürüme 5 m/sn, Shift ile depar 8 m/sn (döküman 7)
public class Map9PlayerMove : MonoBehaviour
{
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintSpeed = 8f;
    [SerializeField] private float acceleration = 40f;

    private Rigidbody rb;
    private InputAction moveAction;
    private InputAction sprintAction;
    private Vector3 direction;   // gitmek istenen yön
    private float grip = 1f;     // 1 = normal zemin

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.sleepThreshold = 0f;   // hiç uyumasın: yanındaki canavarın tetikleyicisi her adımda haber alsın
        moveAction = InputSystem.actions.FindAction("Move");
        sprintAction = InputSystem.actions.FindAction("Sprint");
    }

    void Update()
    {
        // W/S = baktığın yön, A/D = yana kay
        Vector2 input = moveAction.ReadValue<Vector2>();
        direction = transform.right * input.x + transform.forward * input.y;
    }

    void FixedUpdate()
    {
        // istenen hız ve şu anki hız (yukarı/aşağı hariç)
        float maxSpeed = sprintAction != null && sprintAction.IsPressed() ? sprintSpeed : walkSpeed;
        Vector3 wanted = direction * maxSpeed;
        Vector3 v = rb.linearVelocity;
        Vector3 flat = new Vector3(v.x, 0f, v.z);

        // istenen hıza biraz daha yaklaş
        float step = acceleration * grip * Time.fixedDeltaTime;
        flat = Vector3.MoveTowards(flat, wanted, step);
        rb.linearVelocity = new Vector3(flat.x, v.y, flat.z);
    }

    // buz bunu çağırır
    public void SetGrip(float value)
    {
        grip = value;
    }
}
