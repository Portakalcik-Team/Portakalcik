using UnityEngine;
using UnityEngine.Events;

// Map4 çıkışı: yerde dönen kum girdabı (DesertVortex_UnityPack'teki DesertVortexPull'dan uyarlandı).
//   Oyuncu yaklaşınca spiral çizerek içine çekilir; merkeze ulaşınca seviye biter ve düşüş başlar
//   (M4Level.ExitReached, siyah delik açmadan: girdabın kendisi delik).
// Neden uyarlandı: oyuncumuzun yürüme scripti (M4PlayerMove) her fizik adımında hızı istenen değere çeker, kuvvetle
//   (AddForce) yapılan çekimi sıfırlar. Bu yüzden çekim, Rigidbody'nin konumunu her adımda biraz kaydırarak uygulanır:
//   kenarda kaçılabilir (çekim < oyuncu hızı), merkeze yaklaştıkça kaçılamaz. Arada duvar varsa çekmez.
// AI NOTU: Kendi haritanda çıkış girdabı istersen bunu kopyala (önekini değiştir) ve swallow anında
//          M4Level.Current.ExitReached(false) çağır. Model/shader: Assets/Map4ACM/Girdap, kurulum: Editor/M4VortexSetup.
public class M4VortexPull : MonoBehaviour                                   // Girdap prefab'ının köküne eklenir
{
    [Header("Çekim Alanı Ayarları")]
    [Tooltip("Girdabın çekmeye başladığı dış yarıçap (metre).")]
    public float pullRadius = 5f;

    [Tooltip("Oyuncunun girdaba yutulduğu merkez yarıçap (metre).")]
    public float swallowRadius = 0.5f;

    [Tooltip("Dış kenarda merkeze çekme hızı (m/s). Oyuncu 5 m/s koşar: kenardan kaçabilir.")]
    public float edgePullSpeed = 1.2f;

    [Tooltip("Merkezin yakınında çekme hızı (m/s). Oyuncu hızından büyükse içeriden kaçılamaz.")]
    public float corePullSpeed = 6.5f;

    [Tooltip("Merkez etrafında döndürme hızı, çekme hızına oranla (spiral).")]
    public float swirlRatio = 0.55f;

    [Tooltip("Mesafe azalma eğrisi üssü (1 = Doğrusal, 2 = Karesel, 3 = Kübik).")]
    [Range(1f, 3f)]
    public float falloffPower = 2f;

    [Header("Hedef Filtreleme")]
    public LayerMask pullLayers = ~0;
    public string requiredTag = "Player";                                  // Boş bırakılırsa katmandaki her şeyi çeker
    public bool needsLineOfSight = true;                                    // Duvarın arkasındakini çekme

    [Header("Yutulma Tepkisi")]
    public UnityEvent<GameObject> onTargetSwallowed;

    [Header("Görsel Dönüş Animasyonu")]
    public Transform rotatingVisualRoot;                                    // VortexSpinRoot (huni)
    public float visualSpinDegreesPerSecond = 78f;
    public Transform debrisRoot;                                            // OrbitingDebrisRing (yörüngedeki kırıntılar)
    public float debrisSpinDegreesPerSecond = 120f;

    private readonly Collider[] _overlapBuffer = new Collider[24];
    private bool swallowed;

    private void Update()
    {
        if (rotatingVisualRoot != null) rotatingVisualRoot.Rotate(Vector3.up, visualSpinDegreesPerSecond * Time.deltaTime, Space.Self);
        if (debrisRoot != null) debrisRoot.Rotate(Vector3.up, debrisSpinDegreesPerSecond * Time.deltaTime, Space.Self);
    }

    private void FixedUpdate()
    {
        if (swallowed) return;
        Vector3 center = transform.position;
        int hitCount = Physics.OverlapSphereNonAlloc(center, pullRadius, _overlapBuffer, pullLayers, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hitCount; i++)
        {
            Collider col = _overlapBuffer[i];
            if (col == null || col.transform == transform || col.transform.IsChildOf(transform)) continue;
            Rigidbody rb = col.attachedRigidbody;
            GameObject target = rb != null ? rb.gameObject : col.gameObject;
            if (!string.IsNullOrEmpty(requiredTag) && !target.CompareTag(requiredTag)) continue;

            Vector3 targetPos = target.transform.position;
            Vector3 toCenter = center - targetPos;
            toCenter.y = 0f;                                                // Yerde duran yatay düzlem çekimi
            float distance = toCenter.magnitude;
            if (distance > pullRadius) continue;
            if (needsLineOfSight && Blocked(targetPos, target.transform)) continue;

            if (distance <= swallowRadius)
            {
                HandleSwallow(target);
                return;
            }

            float span = Mathf.Max(0.01f, pullRadius - swallowRadius);
            float proximity = Mathf.Clamp01((pullRadius - distance) / span);
            float speed = Mathf.Lerp(edgePullSpeed, corePullSpeed, Mathf.Pow(proximity, falloffPower));
            Vector3 inward = toCenter / Mathf.Max(distance, 0.001f);
            Vector3 swirl = Vector3.Cross(Vector3.up, inward);
            Vector3 step = (inward * speed + swirl * speed * swirlRatio) * Time.fixedDeltaTime;
            step = Vector3.ClampMagnitude(step, Mathf.Max(0f, distance - swallowRadius * 0.5f));   // Merkezi aşmasın

            if (rb != null && !rb.isKinematic) rb.MovePosition(rb.position + step);
            else if (target.TryGetComponent(out CharacterController controller)) controller.Move(step);
            else target.transform.position += step;
        }
    }

    // Girdap ağzı ile hedef arasında duvar var mı? (tetikleyiciler ve hedefin kendisi sayılmaz)
    private bool Blocked(Vector3 targetPos, Transform target)
    {
        Vector3 from = transform.position + Vector3.up * 0.8f;
        Vector3 to = targetPos + Vector3.up * 0.3f;
        if (!Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) return false;
        return !(hit.transform == target || hit.transform.IsChildOf(target) || hit.transform.IsChildOf(transform));
    }

    private void HandleSwallow(GameObject target)
    {
        swallowed = true;
        // oyuncuyu tam merkeze al: düşen kişi girdabın ortasından aşağı iner
        Vector3 c = transform.position;
        Vector3 p = target.transform.position;
        Rigidbody rb = target.GetComponent<Rigidbody>();
        Vector3 centered = new Vector3(c.x, p.y, c.z);
        if (rb != null) { rb.linearVelocity = Vector3.zero; rb.position = centered; }
        target.transform.position = centered;

        onTargetSwallowed?.Invoke(target);
        M4Level level = M4Level.Current;
        if (level != null && target == level.Player) level.ExitReached(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.88f, 0.55f, 0.22f, 0.75f);
        Gizmos.DrawWireSphere(transform.position, pullRadius);
        Gizmos.color = new Color(0.95f, 0.25f, 0.15f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, swallowRadius);
    }
}
