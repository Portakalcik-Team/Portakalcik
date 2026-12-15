using UnityEngine;
using UnityEngine.InputSystem;
public class Map2_PlayerJump : MonoBehaviour
{
    [SerializeField] private float jumpForce = 4f;
    // which layers count as ground: set it to Ground!
    [SerializeField] private LayerMask groundLayers;
    [SerializeField] private AudioClip jumpSound;
    private Rigidbody rb;
    private InputAction jumpAction;
    private Map2_PlayerAnimator anim;   // shows the jump on the hand and lantern
    private AudioSource voice;         // the player's speaker
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        jumpAction = InputSystem.actions.FindAction("Jump");
        anim = GetComponent<Map2_PlayerAnimator>();   // null if there is none
        voice = GetComponent<AudioSource>();
    }
    void Update()
    {
        // the round is over (time stopped): no jumping
        if (Time.timeScale == 0f) return;
        // only in the frame Space / South button goes down
        if (!jumpAction.WasPressedThisFrame()) return;
        if (!IsGrounded()) return;   // no jumping in the air
        // one short kick upwards
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        // and the lantern shows it
        if (anim != null) anim.Jumped();
        // and we hear it
        if (voice != null && jumpSound != null) voice.PlayOneShot(jumpSound, 0.5f);
    }
    // is there Ground right under our feet? (public: Map2_CameraFeel asks it for the landing dip)
    public bool IsGrounded()
    {
        // from our middle, 1.1 m down: half our height + 0.1
        return Physics.Raycast(transform.position, Vector3.down, 1.1f, groundLayers);
    }
}
