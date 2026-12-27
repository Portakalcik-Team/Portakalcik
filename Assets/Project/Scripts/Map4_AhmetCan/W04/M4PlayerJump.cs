using UnityEngine;                                                          // Unity'nin temel sınıfları
using UnityEngine.InputSystem;                                              // Yeni Input System (InputAction) için gerekli

// Space / gamepad Güney tuşu: yerdeyken zıpla.
// yeni (W11) daha gerçekçi zıplama:
//   - Yükseklik metre cinsinden (jumpHeight); taşınan yük (kütle) arttıkça daha az zıplanır.
//     1.5 m: haritadaki kasa ve varillerin (en yükseği 1.2 m) üstüne çıkılır, oradan da tekrar zıplanır.
//   - İnişte yerçekimi daha güçlü: yükselip süzülmek yerine tok bir yay çizer.
//   - Tuşu erken bırakırsan kısa zıplarsın, basılı tutarsan tam yükseklik.
//   - Kenardan düştükten hemen sonra (coyote time) ve yere inmeden az önce basılan tuş (buffer) da sayılır.
//   - İnerken kamera düşüş hızına göre hafifçe çöker ve toparlanır; yere basma sesi çıkar.
// AI NOTU: Kendi zıplamanda 'inişte duraksama' varsa sebep sürtünmedir: oyuncu collider'ına sürtünmesi 0,
//          frictionCombine = Minimum olan bir fizik malzemesi ver. Kasa üstünde zıplamak için zemin kontrolünü taban genişliğinde yap.
public class M4PlayerJump : MonoBehaviour                                   // Oyuncuya eklenen zıplama scripti
{
    [SerializeField] private float jumpHeight = 1.5f;                       // Normal kütlede tepe yüksekliği (m)
    // hangi katmanlar zemin sayılır: zemin + üstüne çıkılabilen objeler (kasa, varil)
    [SerializeField] private LayerMask groundLayers = ~0;                   // Zemin sayılacak katmanlar
    // yeni (W10): sık duyulur, o yüzden kısık
    [SerializeField] private AudioClip jumpSound;                           // Zıplarken çalan ses (jump)
    [SerializeField] private float jumpVolume = 0.5f;                       // 50. seferde de sinir bozmasın: yarım ses

    [Header("Yeni (W11): his")]
    [SerializeField] private float fallMultiplier = 1.8f;                   // Düşerken yerçekimi bu kat
    [SerializeField] private float lowJumpMultiplier = 2.4f;                // Tuş bırakılınca yükselişte yerçekimi bu kat
    [SerializeField] private float coyoteTime = 0.12f;                      // Kenardan çıktıktan sonra hâlâ zıplanabilen süre
    [SerializeField] private float jumpBuffer = 0.12f;                      // Yere inmeden bu kadar önce basılırsa inince zıplar
    [SerializeField] private Transform head;                                // İnişte çöken kamera noktası (Head)
    [SerializeField] private float landingDip = 0.12f;                      // En sert inişte kamera kaç metre çöker

    public bool Grounded { get; private set; }                              // Yürüme scripti havadayken kontrolü azaltır

    private Rigidbody rb;                                                   // Oyuncunun fizik bedeni
    private InputAction jumpAction;                                         // "Jump" tuş eylemi
    private M4PlayerAnimator anim;   // yeni (W09): zıplamayı gösterir      // Gövdeye "zıpladın" diyecek script
    private AudioSource voice;       // yeni (W10): oyuncunun hoparlörü     // Aynı nesnedeki Audio Source; yoksa null
    private M4Footsteps steps;                                              // İnişte yere basma sesi
    private float baseMass, lastGrounded = -10f, pressedAt = -10f, jumpedAt = -10f;
    private float fallSpeed;                                                // Havadayken ulaşılan en büyük düşüş hızı
    private Vector3 headRest;
    private float dip, dipVelocity;                                         // Kamera çökmesi (yay)
    private readonly RaycastHit[] hits = new RaycastHit[8];
    private BoxCollider body;                                               // Oyuncunun gövde kutusu (taban izi)

    void Start()                                                            // Oyun başlayınca bir kez çalışır
    {
        rb = GetComponent<Rigidbody>();                                     // Kendi Rigidbody bileşenini bul ve sakla
        jumpAction = InputSystem.actions.FindAction("Jump");                // Input ayarlarından "Jump" eylemini bul
        anim = GetComponent<M4PlayerAnimator>();                            // Aynı nesnedeki animasyon scripti; yoksa null
        voice = GetComponent<AudioSource>();                                // Oyuncunun hoparlörünü bul
        steps = GetComponent<M4Footsteps>();
        body = GetComponent<BoxCollider>();
        baseMass = rb.mass;                                                 // Yük yokken kütle: zıplama buna göre ayarlı
        if (head != null) headRest = head.localPosition;
    }

    void Update()                                                           // Her karede çalışır
    {
        bool wasGrounded = Grounded;
        Grounded = IsGrounded();
        if (Grounded) lastGrounded = Time.time;
        if (!Grounded) fallSpeed = Mathf.Max(fallSpeed, -rb.linearVelocity.y);
        if (Grounded && !wasGrounded && Time.time - jumpedAt > 0.1f) Land();

        if (jumpAction.WasPressedThisFrame()) pressedAt = Time.time;        // Basışı hatırla (buffer)
        bool canJump = Time.time - lastGrounded <= coyoteTime && Time.time - jumpedAt > 0.25f;
        if (Time.time - pressedAt <= jumpBuffer && canJump) Jump();

        UpdateDip();
    }

    void FixedUpdate()                                                      // Yerçekimini zıplamanın evresine göre ayarla
    {
        float vy = rb.linearVelocity.y;
        float extra = 0f;
        if (vy < 0f) extra = fallMultiplier - 1f;                           // Düşüş: daha hızlı
        else if (vy > 0f && !jumpAction.IsPressed()) extra = lowJumpMultiplier - 1f;   // Tuş bırakıldı: kısa zıplama
        if (extra > 0f) rb.AddForce(Physics.gravity * extra, ForceMode.Acceleration);
    }

    private void Jump()
    {
        pressedAt = -10f;
        jumpedAt = Time.time;
        lastGrounded = -10f;                                                // Aynı coyote süresinde ikinci kez zıplanmasın
        fallSpeed = 0f;
        // tepe yüksekliğinden gereken kalkış hızı: v = √(2·g·h); yük taşırken kütle oranında azalır
        float v = Mathf.Sqrt(2f * -Physics.gravity.y * jumpHeight) * Mathf.Min(1f, baseMass / rb.mass);
        Vector3 velocity = rb.linearVelocity;
        rb.linearVelocity = new Vector3(velocity.x, v, velocity.z);         // Yatay hız korunur: koşarak zıplayınca ileri gider
        // yeni (W09): gövde de bunu göstersin
        if (anim != null) anim.Jumped();                                    // Animasyon scripti varsa Jump tetiğini ateşle
        if (voice != null) voice.PlayOneShot(jumpSound, jumpVolume);        // yeni (W10): kısa, yumuşak bir zıplama sesi
    }

    private void Land()
    {
        float hard = Mathf.Clamp01((fallSpeed - 2f) / 6f);                  // 2 m/s altı yumuşak, 8 m/s üstü en sert
        fallSpeed = 0f;
        dipVelocity -= Mathf.Lerp(0.3f, 1.6f, hard) * landingDip / 0.12f;   // Kamera aşağı itilir, yay geri toplar
        if (steps != null) steps.PlayStep(Mathf.Lerp(0.8f, 1.5f, hard));    // Yere basma sesi
    }

    // Kamera çökmesi: kritik sönümlü yay, yere çarpınca aşağı iner ve ~0.25 sn'de yerine döner.
    private void UpdateDip()
    {
        if (head == null) return;
        const float stiffness = 120f, damping = 22f;
        dipVelocity += (-stiffness * dip - damping * dipVelocity) * Time.deltaTime;
        dip = Mathf.Clamp(dip + dipVelocity * Time.deltaTime, -landingDip, 0.02f);
        head.localPosition = headRest + Vector3.up * dip;
    }

    // ayağımızın altında basılacak bir şey var mı? (zemin, kasa, varil)
    // Oyuncunun kutu çarpıştırıcısının taban izi kadar ince bir kutu aşağı süpürülür: kutunun köşesi kasanın
    // kenarına bassa bile yer sayılır (ortadan atılan ince ışın kenarda boşluğa düşüyordu).
    bool IsGrounded()                                                       // Yerde miyiz sorusunu cevaplar
    {
        Vector3 foot = body != null ? Vector3.Scale(body.size, transform.lossyScale) : new Vector3(1f, 2f, 1f);
        Vector3 center = body != null ? body.bounds.center : transform.position;
        Vector3 half = new Vector3(foot.x * 0.48f, 0.05f, foot.z * 0.48f);
        float reach = foot.y * 0.5f - 0.05f + 0.08f;                        // tabanın 8 cm altına kadar
        int n = Physics.BoxCastNonAlloc(center, half, Vector3.down, hits, transform.rotation,
                                        reach, groundLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            if (!hits[i].transform.IsChildOf(transform) && hits[i].normal.y > 0.5f) return true;   // dik duvar yüzü yer değil
        return false;
    }
}
