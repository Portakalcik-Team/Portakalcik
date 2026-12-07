using UnityEngine;                                                          // Unity'nin temel sınıfları (Animator, Rigidbody)

// Gövdeyi Animator'a anlatır: ne kadar hızlı yürüyor, zıpladı mı, yük taşıyor mu.
// Fizik kökte (Player), görünüş çocukta (Visual): klipler sadece Visual'ı oynatır.
public class M4PlayerAnimator : MonoBehaviour                               // Oyuncunun köküne eklenen animasyon scripti
{
    // Animator çocuk nesne Visual'da durur: Inspector'dan sürüklenir
    [SerializeField] private Animator animator;                             // Visual'daki Animator

    private Rigidbody rb;   // oyuncunun bedeni, bu kökte                    // Hızı buradan okuyacağız

    void Start()                                                            // Oyun başlayınca bir kez çalışır
    {
        rb = GetComponent<Rigidbody>();                                     // Kendi Rigidbody bileşenini bul
    }

    void Update()                                                           // Her karede çalışır; Animator her karede taze sayı ister
    {
        // zeminde ne kadar hızlı? yukarı-aşağıyı sayma
        Vector3 v = rb.linearVelocity;                                      // Şu anki hızın bir kopyası (m/s)
        v.y = 0f;                                                           // Düşmek ya da zıplamak yürümek değildir
        animator.SetFloat("MoveSpeed", v.magnitude);                        // Hızın büyüklüğü → MoveSpeed parametresi
    }

    // M4PlayerJump tekme anında çağırır
    public void Jumped()                                                    // public: başka script çağırabilir
    {
        animator.SetTrigger("Jump");                                        // Jump tetiğini ateşle; Animator onu bir kez kullanır
    }

    // M4PlayerLoad yük alınca / bırakınca çağırır
    public void SetCarrying(bool carrying)                                  // true = elinde meyve var
    {
        animator.SetBool("Carrying", carrying);                             // Carrying kalır: değişene kadar ağır yürüyüş
    }
}
