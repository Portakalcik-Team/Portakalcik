using UnityEngine;
using UnityEngine.InputSystem;

// Seviye 9: patates tabancası — sol tık bir portakal fırlatır (stoktan 1, ~15 m/sn)
// Portakal namludan çıkar ama ekranın ortasındaki nişangâha gider
public class Map9Launcher : MonoBehaviour
{
    [SerializeField] private Map9OrangeShot shotPrefab;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Transform muzzle;           // namlunun ucu
    [SerializeField] private Transform gun;              // tepme için
    [SerializeField] private float speed = 15f;          // döküman 7
    [SerializeField] private float cooldown = 0.35f;     // iki atış arası
    [SerializeField] private AudioClip shootSound;
    [SerializeField] private AudioClip emptySound;

    private InputAction attackAction;
    private AudioSource voice;
    private float ready;
    private Vector3 gunRest;
    private float kick;   // 1 = tam geri tepti

    void Start()
    {
        attackAction = InputSystem.actions.FindAction("Attack");
        voice = GetComponent<AudioSource>();
        if (gun != null) gunRest = gun.localPosition;
    }

    void Update()
    {
        // tepme: geri gidip yerine döner
        kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * 6f);
        if (gun != null) gun.localPosition = gunRest + Vector3.back * 0.08f * kick;

        if (Time.timeScale == 0f) return;                    // seviye bitti
        if (Cursor.lockState != CursorLockMode.Locked) return;   // menüdeyken tıklama atış değil
        if (!attackAction.WasPressedThisFrame() || Time.time < ready) return;
        ready = Time.time + cooldown;

        if (!Map9Session.UseOrange())
        {
            voice.pitch = 1f;
            voice.PlayOneShot(emptySound);   // tık: cephane yok
            if (Map9Hud.Current != null) Map9Hud.Current.FlashOranges();
            return;
        }
        Fire();
    }

    private void Fire()
    {
        // nişangâhın gösterdiği nokta: kameradan düz bir ışın (oyuncunun kendisi ve tetikleyiciler sayılmaz)
        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        Vector3 target = ray.GetPoint(40f);
        foreach (RaycastHit hit in Physics.RaycastAll(ray, 40f, ~0, QueryTriggerInteraction.Ignore))
            if (!hit.transform.IsChildOf(transform) && hit.distance < Vector3.Distance(ray.origin, target)) target = hit.point;

        Vector3 from = muzzle != null ? muzzle.position : cameraTransform.position + cameraTransform.forward * 0.5f;
        Map9OrangeShot shot = Instantiate(shotPrefab);
        shot.Launch(from, (target - from).normalized * speed, transform);

        kick = 1f;
        voice.pitch = Random.Range(0.95f, 1.08f);
        voice.PlayOneShot(shootSound);
    }
}
