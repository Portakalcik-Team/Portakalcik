using UnityEngine;
using UnityEngine.InputSystem;

public class Map7_PlayerMove : MonoBehaviour
{
    // the three knobs of movement, shown in the Inspector
    [SerializeField] private float maxSpeed = 5f;
    [SerializeField] private float acceleration = 40f;
    [SerializeField] private float turnSpeed = 720f;

    private Rigidbody rb;
    private InputAction moveAction;
    private Vector3 direction;   // where the input points
    private float grip = 1f;     // 1 = normal ground
    private float speedMultiplier = 1f;   // 1 = normal; Altın (ağır) meyve taşıyınca düşer

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        moveAction = InputSystem.actions.FindAction("Move");
    }

    void Update()
    {
        // every frame: read WASD, arrows or the left stick
        Vector2 input = moveAction.ReadValue<Vector2>();
        // hareketi kameraya göre çevir: W kameranın baktığı yöne (yatayda), D kameranın sağına gider
        Transform cam = Camera.main != null ? Camera.main.transform : null;
        if (cam == null)
        {
            direction = new Vector3(input.x, 0f, input.y);
            return;
        }
        Vector3 forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
        direction = right * input.x + forward * input.y;
    }

    void FixedUpdate()
    {
        // Tasarım dökümanı Bölüm 7: yürüme 5 m/s, Shift ile depar 8 m/s
        float sprint = 1f;
        if (Map7_Session.Design && Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed)
            sprint = 8f / Mathf.Max(0.1f, maxSpeed);

        Vector3 wanted = direction * (maxSpeed * speedMultiplier * sprint);
        Vector3 v = rb.linearVelocity;
        Vector3 flat = new Vector3(v.x, 0f, v.z);

        // get a little closer to the wanted speed
        float step = acceleration * grip * Time.fixedDeltaTime;
        flat = Vector3.MoveTowards(flat, wanted, step);
        rb.linearVelocity = new Vector3(flat.x, v.y, flat.z);

        // turn towards the way we are going
        if (direction == Vector3.zero) return;
        Quaternion look = Quaternion.LookRotation(direction);
        float turn = turnSpeed * Time.fixedDeltaTime;
        look = Quaternion.RotateTowards(rb.rotation, look, turn);
        rb.MoveRotation(look);
    }

    // Map7_Score çağırır: ağır yük taşıyınca oyuncu yavaşlar
    public void SetSpeedMultiplier(float value)
    {
        speedMultiplier = value;
    }

    public void SetGrip(float value)
    {
        grip = value;
    }
}
