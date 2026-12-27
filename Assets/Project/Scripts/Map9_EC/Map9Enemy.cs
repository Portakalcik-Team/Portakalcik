using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Seviye 9: canavarın beyni (Hafta 11'deki hırsızdan büyüdü) — seni görünce kovalar, kaybedince vazgeçer
// İki hâli var:
//   gezgin (Patrol Points dolu): devriye noktaları arasında NavMesh ile dolaşır — dalgalarla gelen yarasalar
//   yerinde (Patrol Points boş): kendi eski hareketini yapar (Patroller, Bobber, Sentry); kovalarken onları durdurur,
//                                vazgeçince yerine yürür ve eski hareketine döner — haritadaki canavarlar
// Gözleri seni fark edince kırmızıya döner (döküman: "gözleri kırmızıya dönerse seni fark etmiştir")
public class Map9Enemy : MonoBehaviour
{
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float sightRange = 10f;   // seni görür
    [SerializeField] private float loseRange = 16f;    // bu kadar uzaklaşırsan vazgeçer
    [SerializeField] private float forgetTime = 3f;    // bu kadar süre göremezse vazgeçer
    [SerializeField] private Renderer[] eyes;
    [SerializeField] private Color calmEyes = new Color32(0xFF, 0xD2, 0x3F, 255);    // sarı: seni görmedi
    [SerializeField] private Color angryEyes = new Color32(0xFF, 0x20, 0x20, 255);   // kırmızı: kovalıyor
    [SerializeField] private AudioClip alertSound;

    private NavMeshAgent agent;   // bacakları
    private Transform player;
    private Map9Monster monster;
    private AudioSource voice;    // 3D: nereden geldiğini duyarsın
    private readonly List<MonoBehaviour> idle = new List<MonoBehaviour>();   // eski hareket scriptleri
    private MaterialPropertyBlock block;
    private Vector3 home;
    private bool chasing;
    private bool returning;       // yerine dönüyor
    private float lastSeen;

    private bool Roams { get { return patrolPoints != null && patrolPoints.Length > 0; } }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        voice = GetComponent<AudioSource>();
        monster = GetComponent<Map9Monster>();
        block = new MaterialPropertyBlock();
        foreach (MonoBehaviour b in GetComponentsInChildren<MonoBehaviour>())
            if (b is Map9Patroller || b is Map9Bobber || b is Map9Sentry) idle.Add(b);
    }

    void Start()
    {
        Map9Health health = FindAnyObjectByType<Map9Health>();
        if (health != null) player = health.transform;
        home = transform.position;
        if (monster != null) agent.speed = Map9MonsterStats.Speed(monster.Kind);
        agent.enabled = Roams;   // yerinde bekleyen: bacakları kovalarken açılır
        ShowEyes();
        if (Roams) GoToRandomPoint();
    }

    // dalga yarasaları: kapıda doğunca devriye noktalarını alır
    public void Setup(Transform[] points)
    {
        patrolPoints = points;
    }

    // vurulunca: göremese de arar
    public void Alert()
    {
        if (!chasing) StartChase();
        lastSeen = Time.time;
    }

    void Update()
    {
        if (player == null || !player.gameObject.activeInHierarchy) return;
        if (agent.enabled && agent.isOnNavMesh) agent.isStopped = monster != null && monster.Stunned;

        float distance = Vector3.Distance(transform.position, player.position);
        bool sees = distance < sightRange && CanSee();
        if (sees) lastSeen = Time.time;

        if (!chasing && sees) StartChase();

        if (chasing)
        {
            if (distance > loseRange || Time.time - lastSeen > forgetTime) StopChase();
            else if (agent.isOnNavMesh) agent.SetDestination(player.position);
            return;
        }

        if (returning && Arrived())
        {
            // yerine döndü: bacaklar kapanır, eski hareket geri gelir
            returning = false;
            agent.enabled = false;
            foreach (MonoBehaviour b in idle) b.enabled = true;
        }
        else if (Roams && Arrived()) GoToRandomPoint();
    }

    private void StartChase()
    {
        chasing = true;
        returning = false;
        foreach (MonoBehaviour b in idle) b.enabled = false;   // patrol, süzülme, bakınma dursun
        if (!agent.enabled)
        {
            agent.enabled = true;
            agent.Warp(transform.position);
        }
        ShowEyes();
        if (voice != null && alertSound != null) voice.PlayOneShot(alertSound);   // "seni gördüm!"
    }

    private void StopChase()
    {
        chasing = false;
        ShowEyes();
        if (!agent.isOnNavMesh) return;
        if (Roams) GoToRandomPoint();
        else
        {
            returning = true;
            agent.SetDestination(home);
        }
    }

    private void GoToRandomPoint()
    {
        if (!agent.isOnNavMesh) return;
        int i = Random.Range(0, patrolPoints.Length);
        agent.SetDestination(patrolPoints[i].position);
    }

    private bool Arrived()
    {
        return agent.enabled && agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance < 0.5f;
    }

    // duvarın arkasını göremez: gözden oyuncunun göğsüne çizgi, tetikleyiciler sayılmaz
    private bool CanSee()
    {
        Vector3 eye = transform.position + Vector3.up * 1f;
        Vector3 target = player.position + Vector3.up * 1.2f;
        if (!Physics.Linecast(eye, target, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) return true;
        return hit.transform == player || hit.transform.IsChildOf(player);
    }

    private void ShowEyes()
    {
        if (eyes == null) return;
        Color c = chasing ? angryEyes : calmEyes;
        foreach (Renderer r in eyes)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c);
            block.SetColor("_EmissionColor", c * 1.5f);
            r.SetPropertyBlock(block);
        }
    }
}
