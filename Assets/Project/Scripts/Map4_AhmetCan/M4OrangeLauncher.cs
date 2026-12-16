using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Portakal bazukası (tasarım dökümanı 2.1): sol tık bir portakal fırlatır, stoktan (M4Session) bir eksilir.
// Portakal ekranın ortasındaki nişangâha doğru ~15 m/s çıkar; isabette 3 hasar, ıskalanan portakal kaybolur.
// Bazuka kameraya (Head) bağlı durur, omuzda bazuka gibi. Şeffaf haznedeki 4 portakal stoğu gösterir.
// AI NOTU: Kendi haritan için kopyala. Stok M4Session'dadır (UseOrange). Birinci şahısta silahı
//          kameraya bağla ve M4WeaponCamera gibi ayrı kamerayla çiz; üçüncü şahısta ele (Grip_Primary_Transform) bağla.
public class M4OrangeLauncher : MonoBehaviour                               // Oyuncuya eklenir
{
    [SerializeField] private Transform bazooka;                             // Head altındaki bazuka modeli
    [SerializeField] private Transform muzzle;                              // Muzzle_Transform: namlu ucu
    [SerializeField] private Transform[] chamber;                           // Haznedeki portakallar (Chamber_Orange_01..04)
    [SerializeField] private GameObject muzzleOrange;                       // Namlu ağzında bekleyen portakal
    [SerializeField] private M4OrangeProjectile projectilePrefab;
    [SerializeField] private float speed = 15f;                             // Fırlatma hızı (m/s)
    [SerializeField] private int damage = 3;                                // Her isabet
    [SerializeField] private float cooldown = 0.55f;                        // İki atış arası saniye
    [SerializeField] private float aimDistance = 40f;                       // Nişangâhın baktığı en uzak nokta

    [Header("Sesler")]
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip fireSound;
    [SerializeField] private AudioClip emptySound;

    private InputAction attack;
    private Camera cam;
    private float nextShot, kick;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private Collider[] own;
    private readonly RaycastHit[] aimHits = new RaycastHit[16];
    private bool wasLocked;                                                 // İmleci kilitleyen ilk tık atış saymasın

    IEnumerator Start()
    {
        attack = InputSystem.actions != null ? InputSystem.actions.FindAction("Attack") : null;
        cam = Camera.main;
        own = GetComponentsInChildren<Collider>();
        if (bazooka != null) { restPosition = bazooka.localPosition; restRotation = bazooka.localRotation; }
        MakeCrosshair();

        // M4FirstPersonLook başlangıçta oyuncunun bütün görsellerini "sadece gölge" yapar. Silah katmanındaki bazuka
        // görünsün (silah kamerası çizer); "Golge" kopyası ise ana sahnede yalnızca gölge düşürsün.
        yield return null;
        if (bazooka != null)
            foreach (Renderer r in bazooka.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = r.gameObject.layer == bazooka.gameObject.layer
                    ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
    }

    void Update()
    {
        M4Level level = M4Level.Current;
        bool canPlay = level != null && level.Running && Time.timeScale > 0f && wasLocked;
        bool pressed = attack != null ? attack.WasPressedThisFrame() : Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        if (canPlay && pressed && Time.time >= nextShot) Fire();

        ShowAmmo();
        Recoil();
        wasLocked = Cursor.lockState == CursorLockMode.Locked;
    }

    private void Fire()
    {
        nextShot = Time.time + cooldown;
        if (!M4Session.UseOrange())
        {
            if (source != null && emptySound != null) source.PlayOneShot(emptySound, 0.8f);
            M4Level.Current.GetComponent<M4GameHUD>()?.ShowPrompt("Portakal yok! Ağaçlardan topla", 0f);
            CancelInvoke(nameof(HidePrompt));
            Invoke(nameof(HidePrompt), 1.2f);
            return;
        }

        // nişangâh: kameranın tam ortasından bakılan nokta; portakal namludan oraya doğru çıkar
        // (canavarların isabet bölgeleri tetikleyicidir: nişan onları da görür, diğer tetikleyicileri görmez)
        Vector3 target = cam.transform.position + cam.transform.forward * aimDistance;
        float nearest = aimDistance;
        int n = Physics.RaycastNonAlloc(cam.transform.position, cam.transform.forward, aimHits, aimDistance, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < n; i++)
        {
            RaycastHit h = aimHits[i];
            if (h.distance >= nearest || h.transform.IsChildOf(transform)) continue;
            if (h.collider.isTrigger && h.collider.GetComponent<M4HitZone>() == null) continue;
            nearest = h.distance;
            target = h.point;
        }
        Vector3 from = muzzle.position;
        // namlu duvarın içinde kaldıysa (silah kamerası bunu gizler) portakal gözle namlu arasındaki duvar yüzünden çıkar
        if (Physics.Linecast(cam.transform.position, from, out RaycastHit block, ~0, QueryTriggerInteraction.Ignore)
            && !block.transform.IsChildOf(transform))
            from = block.point - (from - cam.transform.position).normalized * 0.12f;
        Vector3 direction = (target - from).normalized;
        if (Vector3.Dot(direction, cam.transform.forward) < 0.5f) direction = cam.transform.forward;   // hedef namlunun arkasında kaldıysa

        M4OrangeProjectile p = Instantiate(projectilePrefab, from, Quaternion.LookRotation(direction));
        p.Launch(direction * speed, damage, own);
        if (source != null && fireSound != null) source.PlayOneShot(fireSound, 1f);
        kick = 1f;
    }

    private void HidePrompt() => M4Level.Current?.GetComponent<M4GameHUD>()?.HidePrompt();

    // Haznede stok kadar portakal (en fazla 4), namlu ağzında da bir tane (stok varsa).
    private void ShowAmmo()
    {
        int stock = M4Session.Oranges;
        if (chamber != null)
            for (int i = 0; i < chamber.Length; i++)
                if (chamber[i] != null) chamber[i].gameObject.SetActive(i < stock - 1);
        if (muzzleOrange != null) muzzleOrange.SetActive(stock > 0 && Time.time >= nextShot - cooldown * 0.4f);
    }

    // Atışta bazuka geriye ve yukarı teper, sonra yerine döner.
    private void Recoil()
    {
        if (bazooka == null) return;
        kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * 4f);
        float k = kick * kick;
        bazooka.localPosition = restPosition + new Vector3(0f, 0.02f, -0.12f) * k;
        bazooka.localRotation = restRotation * Quaternion.Euler(-8f * k, 0f, 0f);
    }

    // Ekranın ortasında küçük bir nişangâh (HUD tuvaline eklenir).
    private void MakeCrosshair()
    {
        M4Level level = M4Level.Current;
        Canvas canvas = level != null ? level.GetComponentInChildren<Canvas>() : null;
        if (canvas == null || canvas.transform.Find("Nisangah") != null) return;
        GameObject go = new GameObject("Nisangah", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(canvas.transform, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(8f, 8f);
        Image img = go.GetComponent<Image>();
        img.color = new Color(1f, 0.62f, 0.15f, 0.9f);
        img.raycastTarget = false;
    }
}
