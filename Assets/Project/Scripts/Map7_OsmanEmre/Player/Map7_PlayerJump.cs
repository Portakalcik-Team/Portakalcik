using UnityEngine;
using UnityEngine.InputSystem;

public class Map7_PlayerJump : MonoBehaviour
{
    [SerializeField] private float jumpForce = 4f;
    // which layers count as ground: set it to Ground!
    [SerializeField] private LayerMask groundLayers;

    private Rigidbody rb;
    private InputAction jumpAction;
    private Map7_PlayerAnimator anim;      // W09: zıplama stretch/squash klibini ateşler
    private Map7_FruitLauncher launcher;   // First person kepçe tepkisi

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        jumpAction = InputSystem.actions.FindAction("Jump");
        anim = GetComponent<Map7_PlayerAnimator>();
        launcher = GetComponent<Map7_FruitLauncher>();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        // only in the frame Space / South button goes down
        if (!jumpAction.WasPressedThisFrame()) return;
        if (!IsGrounded()) return;   // no jumping in the air

        // one short kick upwards
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

        // W09 (Slayt 36): gövdeye zıplama klibini oynatmasını söyle + W10 zıplama sesi
        if (anim == null) anim = GetComponent<Map7_PlayerAnimator>();
        if (anim != null) anim.Jumped();
        if (launcher != null) launcher.OnJump();
        Map7_AudioManager.PlayJump();
    }

    // is there Ground right under our feet?
    bool IsGrounded()
    {
        // from our middle, 1.1 m down: half our height + 0.1
        return Physics.Raycast(transform.position, Vector3.down,
                               1.1f, groundLayers);
    }
}
