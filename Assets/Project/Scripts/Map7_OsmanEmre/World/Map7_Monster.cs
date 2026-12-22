using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Tasarım dökümanındaki canavar (Bölüm 3): HP ve hasar seviyeye göre büyür, hız oyuncunun (5 m/s) katıdır.
// Alanında gezinir; oyuncuyu görünce kovalar, yaklaşınca saldırır. Portakalla vurulunca 3 hasar alır,
// ölünce HP × 10 puan verir. Görünüm ve animasyon Map7_EnemyLook'ta kalır; bu bileşen sadece davranış ekler.
public class Map7_Monster : MonoBehaviour
{
    public struct Stats
    {
        public int hpBase, hpGrowth;
        public float dmgBase, dmgGrowth;
        public float speedFactor;      // oyuncu hızının kaç katı
        public float attackInterval;   // saldırı hızı (sn)
        public float sight;            // görme mesafesi (m)
        public float attackRange;      // vurma mesafesi (m)
        public float roamRadius;       // alanında gezinme yarıçapı (m)
    }

    public const float PlayerSpeed = 5f;
    public static readonly List<Map7_Monster> All = new List<Map7_Monster>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        All.Clear();
    }

    public static Stats For(string key)
    {
        switch (key)
        {
            case "DikenBocegi": return new Stats { hpBase = 6, hpGrowth = 1, dmgBase = 4, dmgGrowth = 1, speedFactor = 0.4f, attackInterval = 2.0f, sight = 7.0f, attackRange = 1.7f, roamRadius = 3.2f };
            case "GolgeYarasa": return new Stats { hpBase = 9, hpGrowth = 1, dmgBase = 6, dmgGrowth = 1, speedFactor = 1.2f, attackInterval = 1.0f, sight = 10.0f, attackRange = 1.8f, roamRadius = 4.0f };
            case "OrmanTilkisi": return new Stats { hpBase = 12, hpGrowth = 2, dmgBase = 7, dmgGrowth = 1.5f, speedFactor = 0.9f, attackInterval = 1.5f, sight = 10.0f, attackRange = 1.8f, roamRadius = 4.2f };
            case "KokGolemi": return new Stats { hpBase = 18, hpGrowth = 2, dmgBase = 10, dmgGrowth = 2, speedFactor = 0.3f, attackInterval = 2.5f, sight = 8.0f, attackRange = 2.3f, roamRadius = 3.0f };
            default: return new Stats { hpBase = 24, hpGrowth = 3, dmgBase = 12, dmgGrowth = 2, speedFactor = 0.7f, attackInterval = 1.8f, sight = 11.0f, attackRange = 2.8f, roamRadius = 4.0f };
        }
    }

    public static int MaxHpFor(string key, int level)
    {
        Stats s = For(key);
        return s.hpBase + (level - 1) * s.hpGrowth;
    }

    public int Hp { get; private set; }
    public int MaxHp { get; private set; }
    public int Damage { get; private set; }
    public bool Dead { get; private set; }

    private Stats stats;
    private NavMeshAgent agent;
    private Transform player;
    private Vector3 home;
    private Vector3 baseScale;
    private bool chasing;
    private float attackTimer;
    private float roamWait;
    private float repathTimer;
    private float punch;
    private float deathTimer = -1f;

    // Map7_LevelSetup çağırır (NavMesh hazır olduktan sonra). Başarısızsa false.
    public bool Setup(int level)
    {
        string key = name.Split('_')[0];
        stats = For(key);
        MaxHp = MaxHpFor(key, level);
        Hp = MaxHp;
        Damage = Mathf.RoundToInt(stats.dmgBase + (level - 1) * stats.dmgGrowth);

        // Sabit çizgide gidip gelen / dönen / sallanan eski hareket scriptleri artık gerekmez
        foreach (MonoBehaviour m in GetComponents<MonoBehaviour>())
            if (m is Map7_Patroller || m is Map7_Spinner || m is Map7_Bobber || m is Map7_Enemy) Destroy(m);

        NavMeshHit hit;
        if (!NavMesh.SamplePosition(transform.position, out hit, 3f, NavMesh.AllAreas))
        {
            Debug.LogWarning("[Map7] Canavar NavMesh üzerinde değil: " + name);
            return false;
        }
        float above = Mathf.Clamp(transform.position.y - hit.position.y, 0.2f, 2f);

        agent = GetComponent<NavMeshAgent>();
        if (agent == null) agent = gameObject.AddComponent<NavMeshAgent>();
        agent.baseOffset = above;
        agent.radius = 0.4f;
        agent.height = 1.8f;
        agent.speed = PlayerSpeed * stats.speedFactor;
        agent.angularSpeed = 360f;
        agent.acceleration = 12f;
        agent.stoppingDistance = 0f;
        agent.Warp(hit.position);

        home = hit.position;
        baseScale = transform.localScale;
        attackTimer = 0.5f;
        All.Add(this);
        return true;
    }

    void OnDestroy()
    {
        All.Remove(this);
    }

    void Update()
    {
        if (deathTimer >= 0f)
        {
            deathTimer += Time.deltaTime;
            transform.localScale = baseScale * Mathf.Clamp01(1f - deathTimer / 0.4f);
            if (deathTimer >= 0.4f) Destroy(gameObject);
            return;
        }

        if (punch > 0f)
        {
            punch -= Time.deltaTime;
            transform.localScale = baseScale * (1f + Mathf.Max(0f, punch) * 1.2f);
        }

        if (agent == null || !agent.isOnNavMesh) return;

        if (!Map7_Level.IsRunning)
        {
            agent.isStopped = true;
            return;
        }

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            player = p.transform;
        }

        attackTimer -= Time.deltaTime;

        Vector3 diff = player.position - transform.position;
        diff.y = 0f;
        float distance = diff.magnitude;

        if (!chasing)
        {
            if (distance < stats.sight && CanSee()) chasing = true;
        }
        else if (distance > stats.sight * 1.7f)
        {
            chasing = false;
            roamWait = 0f;
        }

        if (!chasing)
        {
            agent.isStopped = false;
            Roam();
            return;
        }

        // Kovala: yaklaşınca dur ve vur
        if (distance <= stats.attackRange)
        {
            agent.isStopped = true;
            if (diff.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(diff), 540f * Time.deltaTime);
            if (attackTimer <= 0f)
            {
                attackTimer = stats.attackInterval;
                Map7_Level level = Map7_Level.Current;
                if (level != null) level.OnPlayerHit(Damage);
            }
        }
        else
        {
            agent.isStopped = false;
            repathTimer -= Time.deltaTime;
            if (repathTimer <= 0f)
            {
                repathTimer = 0.2f;
                agent.SetDestination(player.position);
            }
        }
    }

    // Duvarın arkasındakini görmesin
    bool CanSee()
    {
        Vector3 from = transform.position + Vector3.up * 0.8f;
        Vector3 to = player.position;
        RaycastHit hit;
        if (Physics.Linecast(from, to, out hit, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(player)) return true;
            if (hit.transform.IsChildOf(transform)) return true;
            return false;
        }
        return true;
    }

    void Roam()
    {
        bool arrived = !agent.pathPending && (!agent.hasPath || agent.remainingDistance < 0.6f);
        if (!arrived) return;

        roamWait -= Time.deltaTime;
        if (roamWait > 0f) return;
        roamWait = Random.Range(0.8f, 2.5f);

        NavMeshPath path = new NavMeshPath();
        for (int i = 0; i < 8; i++)
        {
            Vector2 o = Random.insideUnitCircle * stats.roamRadius;
            NavMeshHit hit;
            if (!NavMesh.SamplePosition(home + new Vector3(o.x, 0f, o.y), out hit, 2f, NavMesh.AllAreas)) continue;
            if (!NavMesh.CalculatePath(transform.position, hit.position, NavMesh.AllAreas, path)) continue;
            if (path.status != NavMeshPathStatus.PathComplete) continue;
            agent.SetDestination(hit.position);
            return;
        }
    }

    // Map7_OrangeShot çağırır
    public void TakeDamage(int amount, Vector3 hitPoint)
    {
        if (Dead) return;
        Hp -= amount;
        punch = 0.2f;
        chasing = true;
        Map7_AudioManager.PlaySplat();
        Map7_AudioManager.HitBurst(hitPoint);

        if (Hp > 0) return;

        Dead = true;
        deathTimer = 0f;
        if (agent != null) agent.enabled = false;
        foreach (Collider col in GetComponentsInChildren<Collider>()) col.enabled = false;

        int points = MaxHp * 10;   // canavar puanı = o seviyedeki HP × 10
        Map7_Session.AddScore(points);
        Map7_AudioManager.ShowText(transform.position + Vector3.up * 1.6f, "+" + points, new Color(1f, 0.84f, 0.15f));
        Map7_Level level = Map7_Level.Current;
        if (level != null) level.MonsterKilled(points);
    }
}
