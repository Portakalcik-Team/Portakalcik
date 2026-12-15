using UnityEngine;
using UnityEngine.InputSystem;

// Seviye 9: Space ile zıplar — sadece yerdeyken
public class Map9PlayerJump : MonoBehaviour
{
    [SerializeField] private float jumpForce = 5f;
    // hangi katmanlar zemin sayılır: ground seç!
    [SerializeField] private LayerMask groundLayers;
    [SerializeField] private AudioClip jumpSound;   // yeni (Hafta 10)

    private Rigidbody rb;
    private InputAction jumpAction;
    private Map9PlayerAnimator anim;   // zıplamayı gösterir (Hafta 9)
    private AudioSource voice;         // yeni: oyuncunun hoparlörü (Hafta 10)

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        jumpAction = InputSystem.actions.FindAction("Jump");
        anim = GetComponent<Map9PlayerAnimator>();
        voice = GetComponent<AudioSource>();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;   // yeni: tur bitti — bitiş ekranında zıplama sesi çıkmasın
        // sadece tuşa basıldığı karede
        if (!jumpAction.WasPressedThisFrame()) return;
        if (!IsGrounded()) return;   // havada zıplama yok

        // yukarı tek bir tekme
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        // yeni: gövde de göstersin (Map9PlayerAnimator yoksa sessizce geç)
        if (anim != null) anim.Jumped();
        // yeni: yarım sesle — sık duyulan küçük bir eylem
        voice.pitch = 1f;
        voice.PlayOneShot(jumpSound, 0.5f);
    }

    // ayağımızın altında ground var mı?
    bool IsGrounded()
    {
        // pivot ayakta: 10 cm yukarıdan 20 cm aşağı bak
        Vector3 from = transform.position + Vector3.up * 0.1f;
        return Physics.Raycast(from, Vector3.down, 0.2f, groundLayers);
    }
}