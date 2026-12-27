using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

// Canavar beyni: doğduğu yerin çevresinde gezinir, oyuncuyu görünce peşine düşer, yanına gelince vurur.
//   Gezinme : eve en fazla wanderRadius hücre uzaklıktaki rastgele bir hücreye yürür, biraz bekler, tekrar.
//   Görme   : önündeki görüş açısında ve menzilde, arada duvar/kasa yoksa görür; çok yakındaysa arkasını da sezer.
//   Takip   : labirentte ızgara üzerinden yol bulur, oyuncu hızının 0.9 katıyla koşar; oyuncuyu uzun süre
//             göremezse vazgeçip alanına döner.
//   Saldırı : menzildeyse aralıklarla vurur; hasar oyuncunun canına (M4Session) gider.
// AI NOTU: Map4'e özel. Kendi haritan için kopyala (ör. M7MonsterAI), M4MapData yerine kendi ızgaranı/yol bulmanı ver;
//          değerleri (hız 0.9×, hasar, saldırı aralığı) tasarım dökümanından al. Ayrıntı: AGENTS.md.
public class M4MonsterAI : MonoBehaviour                                    // Canavarın kök nesnesine eklenir
{
    private enum State { Wander, Chase }

    [Header("Gezinme")]
    [SerializeField] private int wanderRadius = 3;                          // Gezinme alanı: evden kaç hücre uzağa gidebilir
    [SerializeField] private float wanderSpeed = 1.6f;                      // Gezinirken yürüme hızı (m/s)
    [SerializeField] private Vector2 waitRange = new Vector2(1f, 3f);       // Varınca kaç saniye bekler

    [Header("Görme ve takip")]
    [SerializeField] private float sightRange = 14f;                        // Kaç metreye kadar görür
    [SerializeField] private float sightAngle = 140f;                       // Görüş açısı (toplam)
    [SerializeField] private float senseRange = 3f;                         // Bu kadar yakındaysa arkasını da sezer
    [SerializeField] private float speedFactor = 0.9f;                      // Takip hızı = oyuncu hızı × bu
    [SerializeField] private float giveUpTime = 10f;                        // Bu kadar saniye göremezse vazgeçer
    [SerializeField] private float eyeHeight = 1.5f;                        // Gözün yerden yüksekliği

    [Header("Saldırı")]
    [SerializeField] private int damage = 7;                                // Bir vuruşun hasarı (tasarım dökümanı, seviyeye göre)
    [SerializeField] private float attackInterval = 2f;                     // İki vuruş arası saniye
    [SerializeField] private float attackRange = 1.8f;                      // Gövde merkezinden vurabildiği mesafe
    [SerializeField] private float hitDelay = 0.4f;                         // Saldırı başladıktan kaç saniye sonra hasar
    [SerializeField] private AudioClip hitSound;                            // Oyuncuda M4PlayerVoice yoksa bu çalar
    [SerializeField] private M4Popup popupPrefab;                           // Gözün önünde kırmızı "-7"

    private State state = State.Wander;
    private Vector2Int home;
    private List<Vector2Int> area;
    private List<Vector2Int> path;
    private int pathIndex;
    private float waitUntil, lastSeen, nextAttack, nextRepath, chaseSpeed;
    private Animator animator;
    private Transform model;                                                // Animasyonu olmayan modelde koddan sallanır / atılır
    private Vector3 modelRest;
    private bool hasAttackClip;
    private CinemachineImpulseSource shake;
    private float moveSpeed;                                                // Bu karedeki gerçek hız (animasyon için)
    private float lungeTime = -1f;
    private M4MonsterVoice voice;                                           // Hırıltı, fark etme ve saldırı sesleri (varsa)
    private float stunnedUntil;                                             // Kafaya portakal yedi: bu ana kadar sersem

    void Start()                                                            // Oyun başlayınca bir kez çalışır
    {
        home = M4MapData.CellOf(transform.position);
        area = M4MapData.Area(home, wanderRadius);
        animator = GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController == null) animator = null;   // controller yok: koddan hareket
        model = transform.Find("Model");
        if (model != null) modelRest = model.localPosition;
        hasAttackClip = animator != null && HasParameter(animator, "Attack");
        shake = GetComponent<CinemachineImpulseSource>();
        voice = GetComponent<M4MonsterVoice>();

        M4PlayerMove move = FindAnyObjectByType<M4PlayerMove>();
        float playerSpeed = move != null ? move.MaxSpeed : 5f;
        chaseSpeed = playerSpeed * speedFactor;
        waitUntil = Time.time + Random.Range(0f, waitRange.y);              // Hepsi aynı anda yola çıkmasın
    }

    void Update()                                                           // Her karede çalışır
    {
        moveSpeed = 0f;
        M4Level level = M4Level.Current;
        GameObject player = level != null ? level.Player : null;
        bool active = level != null && level.Running && player != null && player.activeInHierarchy && M4Session.Health > 0;

        if (active && CanSee(player.transform))
        {
            if (state != State.Chase && voice != null) voice.Spotted();    // Seni gördü: bağırır
            lastSeen = Time.time;
            state = State.Chase;
        }
        if (state == State.Chase && (!active || Time.time - lastSeen > giveUpTime)) { state = State.Wander; path = null; }

        if (Time.time < stunnedUntil) { Animate(); return; }                 // Sersem: yürümez, vurmaz
        if (state == State.Chase) Chase(player.transform);
        else Wander();

        Animate();
        if (voice != null && active) voice.Tick(state == State.Chase);
    }

    // Vuruldu: oyuncuyu görmese de peşine düşer (M4MonsterHealth çağırır).
    public void Alert()
    {
        if (state != State.Chase && voice != null) voice.Spotted();
        state = State.Chase;
        lastSeen = Time.time;
        path = null;
    }

    // Kafaya isabet: kısa süre olduğu yerde kalır, başlamış saldırısı boşa gider.
    public void Stun(float seconds)
    {
        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + seconds);
        CancelInvoke(nameof(Hit));
        nextAttack = Mathf.Max(nextAttack, stunnedUntil + 0.2f);
    }

    // ---------- Gezinme ----------

    private void Wander()
    {
        if (path == null || pathIndex >= path.Count)
        {
            if (path != null) { path = null; waitUntil = Time.time + Random.Range(waitRange.x, waitRange.y); }
            if (Time.time < waitUntil) return;
            Vector2Int here = M4MapData.CellOf(transform.position);
            Vector2Int target = area.Contains(here) ? area[Random.Range(0, area.Count)] : home;   // alan dışındaysa eve dön
            path = M4MapData.Path(here, target);
            pathIndex = 0;
            if (path == null || path.Count == 0) { path = null; waitUntil = Time.time + 1f; return; }
        }
        FollowPath(wanderSpeed);
    }

    // ---------- Takip ve saldırı ----------

    private void Chase(Transform player)
    {
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;

        if (distance <= attackRange)
        {
            Face(toPlayer);
            if (Time.time >= nextAttack) StartAttack();
            return;
        }

        // yakın ve görüyorsa dümdüz koş; değilse labirentte yol bul
        if (distance < M4MapData.Cell * 1.5f && Time.time - lastSeen < 0.2f)
        {
            path = null;
            Step(toPlayer.normalized, chaseSpeed, distance - attackRange * 0.9f);
            return;
        }
        if (path == null || Time.time >= nextRepath || pathIndex >= path.Count)
        {
            path = M4MapData.Path(M4MapData.CellOf(transform.position), M4MapData.CellOf(player.position));
            pathIndex = 0;
            nextRepath = Time.time + 0.4f;
        }
        if (path != null) FollowPath(chaseSpeed);
    }

    private void StartAttack()
    {
        nextAttack = Time.time + attackInterval;
        if (voice != null) voice.Attacked();
        if (hasAttackClip) animator.SetTrigger("Attack");
        else lungeTime = Time.time;                                         // Saldırı animasyonu yok: öne atıl
        Invoke(nameof(Hit), hitDelay);
    }

    private void Hit()
    {
        M4Level level = M4Level.Current;
        if (level == null || !level.Running || level.Player == null || !level.Player.activeInHierarchy) return;
        Vector3 offset = level.Player.transform.position - transform.position;
        offset.y = 0f;
        if (offset.magnitude > attackRange + 0.6f) return;                  // Oyuncu kaçtıysa boşa vurur

        M4Session.Damage(damage);
        if (shake != null) shake.GenerateImpulse();
        M4PlayerVoice hurt = level.Player.GetComponent<M4PlayerVoice>();     // Her darbede sıradaki acı sesi
        if (hurt == null || !hurt.PlayHurt())
        {
            AudioSource speaker = level.Player.GetComponent<AudioSource>();
            if (speaker != null && hitSound != null) speaker.PlayOneShot(hitSound);
        }
        if (popupPrefab != null)
        {
            M4Popup popup = Instantiate(popupPrefab, M4Popup.InFrontOfEyes(2.5f), Quaternion.identity);
            popup.Show("-" + damage, new Color(0.9f, 0.2f, 0.2f));
        }
        if (M4Session.Health <= 0) level.PlayerDied();
    }

    // ---------- Görme ----------

    private bool CanSee(Transform player)
    {
        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 target = player.position + Vector3.up * 0.5f;
        Vector3 to = target - eye;
        float distance = to.magnitude;
        if (distance > sightRange) return false;

        Vector3 flat = new Vector3(to.x, 0f, to.z);
        bool inFront = Vector3.Angle(transform.forward, flat) <= sightAngle * 0.5f;
        if (!inFront && distance > senseRange) return false;

        // arada duvar, kasa ya da ağaç var mı? (tetikleyiciler, ör. canavarlar, görüşü kesmez)
        if (Physics.Raycast(eye, to / distance, out RaycastHit hit, distance, ~0, QueryTriggerInteraction.Ignore))
            return hit.transform == player || hit.transform.IsChildOf(player);
        return true;
    }

    // ---------- Hareket ----------

    private void FollowPath(float speed)
    {
        Vector3 target = M4MapData.Center(path[pathIndex], transform.position.y);
        Vector3 to = target - transform.position;
        float distance = to.magnitude;
        if (distance < 0.15f) { pathIndex++; return; }
        Step(to / distance, speed, distance);
    }

    private void Step(Vector3 direction, float speed, float maxDistance)
    {
        float move = Mathf.Min(speed * Time.deltaTime, Mathf.Max(0f, maxDistance));
        transform.position += direction * move;
        moveSpeed = move / Mathf.Max(Time.deltaTime, 1e-5f);
        Face(direction);
    }

    private void Face(Vector3 direction)
    {
        if (direction.sqrMagnitude < 1e-4f) return;
        Quaternion want = Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.z));
        transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 360f * Time.deltaTime);
    }

    // ---------- Animasyon ----------

    private void Animate()
    {
        if (animator != null)
        {
            animator.SetFloat("Speed", moveSpeed);
            return;
        }
        if (model == null) return;

        // animasyonsuz model: yürürken sallan, saldırıda öne atıl
        float bob = moveSpeed > 0.1f ? Mathf.Abs(Mathf.Sin(Time.time * moveSpeed * 2.2f)) * 0.12f : 0f;
        float lunge = 0f;
        if (lungeTime >= 0f)
        {
            float t = (Time.time - lungeTime) / 0.45f;
            lunge = t < 1f ? Mathf.Sin(t * Mathf.PI) * 0.6f : 0f;
            if (t >= 1f) lungeTime = -1f;
        }
        model.localPosition = modelRest + Vector3.up * bob + Vector3.forward * lunge;
    }

    private static bool HasParameter(Animator a, string name)
    {
        foreach (AnimatorControllerParameter p in a.parameters) if (p.name == name) return true;
        return false;
    }

    void OnDrawGizmosSelected()                                             // Sahnede seçilince gezinme alanını ve görüşü çiz
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.35f);
        Vector2Int h = Application.isPlaying ? home : M4MapData.CellOf(transform.position);
        foreach (Vector2Int c in M4MapData.Area(h, wanderRadius))
            Gizmos.DrawCube(M4MapData.Center(c, 0.1f), new Vector3(M4MapData.Cell * 0.9f, 0.05f, M4MapData.Cell * 0.9f));
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * eyeHeight, sightRange);
    }
}
