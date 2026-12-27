using UnityEngine;
using UnityEngine.AI;

// Düşman: KARDAN ADAM çizer (üç kar topu, havuç burun, kömür göz, şapka, atkı), oyuncuyu görünce kovalar, canı biter ölür.
// Elle eklemene gerek yok: M1TreeDecorator (Player'da) Diken/Yarasa/Tilki/Golem/Muhafız adlı objelere ekler.
// Değerler Denge Sistemi Seviye 1: hp / hasar / saldırı aralığı / hız (oyuncu hızı 5 ile çarpılmış).
public class M1Enemy : MonoBehaviour
{
    public int hp;
    public int damage;
    public float attackInterval;      // oyuncuya vurma aralığı (M1PlayerTrigger okur)
    public float speed;               // birim / saniye
    public float detectRange = 9f;
    public float stopDistance = 0.8f;

    // W11: devriye + iki mesafe (Patrol <-> Chase)
    public bool patrol = true;          // kovalamazken labirentte dolaşsın mı?
    public float loseRange = 13f;       // kovalarken bu kadar uzaklaşırsan bırakır (detectRange'den büyük!)
    public float giveUpTime = 3f;       // bu kadar saniye göremezse bırakır
    public float wanderRadius = 6f;     // başladığı yerden en fazla bu kadar uzaklaşır

    [HideInInspector] public bool openedDoor;   // öldüğünde yanındaki kapıyı açtı mı

    Color bodyColor = new Color(0.35f, 0.75f, 0.25f);   // kardan adamın ATKI rengi: düşman türünü gösterir
    float bodyRadius = 0.55f;
    float bodyY;                      // gövde merkezi (objeye göre yukarı mesafe)
    Transform player;

    // W11: NavMesh. Bake edilmiş bir NavMesh varsa NavMeshAgent yol bulur, yoksa eski duvar kontrollü yürüyüş devreye girer.
    NavMeshAgent agent;
    float feetOffset;                 // ayakların kök objeye göre yüksekliği (agent baseOffset için)
    float repathTimer;

    // W11 durum makinesi
    bool chasing;                     // false = Patrol, true = Chase
    float lostTime;                   // oyuncuyu kaç saniyedir göremiyor
    Vector3 home;                     // devriyenin merkezi
    Vector3 wanderDir;                // şu an yürüdüğü yön
    float wanderTimer;                // bu yönde ne kadar daha yürüyecek

    static readonly string[] BlockPrefixes = { "wall", "duvar", "door", "kapi" };

    void Awake()
    {
        SetStats();
        BuildBody();
        home = transform.position;
        PickWanderDir();
        SetupAgent();
    }

    // ---------- Değerler ----------
    void SetStats()
    {
        string n = name.ToLower();
        int h, dmg; float interval, spd;

        if (n.StartsWith("yarasa"))       { h = 9;  dmg = 6;  interval = 1.0f; spd = 6.0f; bodyColor = new Color(0.45f, 0.30f, 0.65f); }
        else if (n.StartsWith("tilki"))   { h = 12; dmg = 7;  interval = 1.5f; spd = 4.5f; bodyColor = new Color(0.95f, 0.50f, 0.15f); }
        else if (n.StartsWith("golem"))   { h = 18; dmg = 10; interval = 2.5f; spd = 1.5f; bodyColor = new Color(0.45f, 0.32f, 0.22f); }
        else if (n.StartsWith("muhafiz")) { h = 24; dmg = 12; interval = 1.8f; spd = 3.5f; bodyColor = new Color(0.70f, 0.12f, 0.12f); }
        else                              { h = 6;  dmg = 4;  interval = 2.0f; spd = 2.0f; }   // Diken Böceği

        if (hp <= 0) hp = h;
        if (damage <= 0) damage = dmg;
        if (attackInterval <= 0) attackInterval = interval;
        if (speed <= 0) speed = spd;
    }

    // ---------- Görünüm ----------
    void BuildBody()
    {
        var box = GetComponent<BoxCollider>();
        float groundY = box != null ? box.bounds.min.y : transform.position.y - 0.25f;

        // Tür büyüklüğü: golem ve muhafız daha iri kardan adam
        string n = name.ToLower();
        float s = n.StartsWith("golem") ? 1.3f : n.StartsWith("muhafiz") ? 1.15f : n.StartsWith("yarasa") ? 0.85f : n.StartsWith("diken") ? 0.9f : 1f;

        // Kök ölçeğini 1 yap (eski küp ölçeği gövdeyi bozmasın), collider'ı boya uyduracağız
        transform.localScale = Vector3.one;
        bodyRadius = 0.5f * s;
        float feet = groundY - transform.position.y;     // ayakların objeye göre yüksekliği
        feetOffset = feet;
        bodyY = feet + bodyRadius;                       // alt kar topunun merkezi

        if (box != null)
        {
            box.isTrigger = true;
            box.size = new Vector3(1.1f * s, 2.1f * s, 1.1f * s);   // boydan boya: meyve başa da çarpsın
            box.center = new Vector3(0f, feet + 1.05f * s, 0f);
        }

        var mr = GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;                 // eski küp görünmesin

        // Meyvenin çarpması ve oyuncunun değmesi için sabit (kinematik) Rigidbody
        var rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        Color snow = new Color(0.96f, 0.98f, 1f);
        Color coal = new Color(0.08f, 0.08f, 0.10f);
        Color carrot = new Color(1f, 0.5f, 0.1f);
        Color wood = new Color(0.35f, 0.22f, 0.10f);

        // Üç kar topu (y ayaklardan yukarı, birim: s ile çarpılır). Yüz +Z yönüne bakar, kök oyuncuya döner
        Piece("Govde", PrimitiveType.Sphere, 0f, 0.50f, 0f, new Vector3(1.00f, 1.00f, 1.00f), Quaternion.identity, snow, feet, s);
        Piece("Orta", PrimitiveType.Sphere, 0f, 1.15f, 0f, new Vector3(0.75f, 0.75f, 0.75f), Quaternion.identity, snow, feet, s);
        Piece("Bas", PrimitiveType.Sphere, 0f, 1.65f, 0f, new Vector3(0.50f, 0.50f, 0.50f), Quaternion.identity, snow, feet, s);

        // Kömür gözler, havuç burun
        Piece("Goz", PrimitiveType.Sphere, -0.10f, 1.70f, 0.22f, Vector3.one * 0.07f, Quaternion.identity, coal, feet, s);
        Piece("Goz", PrimitiveType.Sphere, 0.10f, 1.70f, 0.22f, Vector3.one * 0.07f, Quaternion.identity, coal, feet, s);
        Piece("Burun", PrimitiveType.Capsule, 0f, 1.63f, 0.29f, new Vector3(0.06f, 0.12f, 0.06f), Quaternion.Euler(90f, 0f, 0f), carrot, feet, s);

        // Düğmeler
        for (int i = 0; i < 3; i++)
            Piece("Dugme", PrimitiveType.Sphere, 0f, 1.00f + i * 0.15f, 0.36f, Vector3.one * 0.08f, Quaternion.identity, coal, feet, s);

        // Atkı (türün rengi) ve sarkan ucu
        Piece("Atki", PrimitiveType.Cylinder, 0f, 1.46f, 0f, new Vector3(0.50f, 0.035f, 0.50f), Quaternion.identity, bodyColor, feet, s);
        Piece("Atki", PrimitiveType.Cube, 0.18f, 1.34f, 0.2f, new Vector3(0.10f, 0.28f, 0.04f), Quaternion.identity, bodyColor, feet, s);

        // Şapka
        Piece("Sapka", PrimitiveType.Cylinder, 0f, 1.88f, 0f, new Vector3(0.42f, 0.02f, 0.42f), Quaternion.identity, coal, feet, s);
        Piece("Sapka", PrimitiveType.Cylinder, 0f, 2.00f, 0f, new Vector3(0.27f, 0.13f, 0.27f), Quaternion.identity, coal, feet, s);

        // Dal kollar
        Piece("Kol", PrimitiveType.Capsule, 0.60f, 1.42f, 0f, new Vector3(0.05f, 0.30f, 0.05f), Quaternion.Euler(0f, 0f, -55f), wood, feet, s);
        Piece("Kol", PrimitiveType.Capsule, -0.60f, 1.42f, 0f, new Vector3(0.05f, 0.30f, 0.05f), Quaternion.Euler(0f, 0f, 55f), wood, feet, s);
    }

    // Kardan adamın bir parçası: konum ve boyutlar s ile büyür, y ayakların üstünden sayılır
    void Piece(string partName, PrimitiveType type, float x, float y, float z, Vector3 scale, Quaternion rot, Color color, float feet, float s)
    {
        Part(partName, type, new Vector3(x * s, feet + y * s, z * s), rot, scale * s, color);
    }

    void Part(string partName, PrimitiveType type, Vector3 localPos, Quaternion localRot, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = partName;
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);                       // parçalar çarpışma yapmasın

        var t = go.transform;
        t.SetParent(transform, false);
        t.localPosition = localPos;
        t.localRotation = localRot;
        t.localScale = scale;
        go.GetComponent<Renderer>().material.color = color;
    }

    // ---------- Davranış ----------
    void Update()
    {
        if (M1PlayerTrigger.Stopped) { if (agent != null && agent.isOnNavMesh) agent.ResetPath(); return; }

        if (player == null)
        {
            var p = FindFirstObjectByType<M1PlayerTrigger>();
            if (p == null) return;
            player = p.transform;
        }

        Vector3 to = player.position - transform.position;
        to.y = 0f;
        float d = to.magnitude;

        // İKİ MESAFE: görmeye başlama mesafesi (detectRange) küçük, bırakma mesafesi (loseRange) büyük.
        // Tek mesafe olsaydı tam sınırda düşman her karede açılıp kapanır, titrerdi.
        float range = chasing ? loseRange : detectRange;
        bool sees = d > 0.01f && d < range && HasLineOfSight();

        if (sees) lostTime = 0f; else lostTime += Time.deltaTime;

        // Patrol -> Chase: seni gördü
        if (!chasing && sees) chasing = true;

        // Chase -> Patrol: çok uzaklaştın ya da uzun süredir göremiyor
        if (chasing && (d > loseRange || lostTime > giveUpTime))
        {
            chasing = false;
            PickWanderDir();
        }

        if (chasing && sees) Chase(to, d);
        else if (patrol) Wander();
    }

    // Bake edilmiş NavMesh varsa agent ekle. Yoksa (paket/bake yok) hiçbir şey yapma: eski yürüyüş çalışır.
    void SetupAgent()
    {
        if (!NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2.5f, NavMesh.AllAreas)) return;

        agent = gameObject.AddComponent<NavMeshAgent>();
        agent.speed = speed;
        agent.acceleration = 30f;            // keskin dönüş: kardan adam duvarlara kayarak değil net yürüsün
        agent.angularSpeed = 360f;
        agent.radius = 0.45f;
        agent.height = 2f;
        agent.baseOffset = -feetOffset;      // kök küp merkezinde, ayaklar NavMesh'te
        agent.stoppingDistance = 0f;
        agent.updateRotation = false;        // dönüşü biz yapıyoruz (oyuncuya bak / yürüyüş yönüne bak)
        agent.Warp(hit.position);
    }

    // Kovala: oyuncuya doğru yürü, duvara çarparsa duvar boyunca kay
    void Chase(Vector3 to, float d)
    {
        Vector3 dir = to.normalized;
        transform.rotation = Quaternion.LookRotation(dir, Vector3.up);   // gözler oyuncuya baksın
        if (agent != null)
        {
            if (d <= stopDistance) { agent.ResetPath(); return; }   // yetişti, temas hasarını M1PlayerTrigger verir
            agent.speed = speed;
            repathTimer -= Time.deltaTime;
            if (repathTimer <= 0f) { agent.SetDestination(player.position); repathTimer = 0.2f; }   // her karede değil, 5 kez/sn
            return;
        }
        if (d <= stopDistance) return;

        float step = speed * Time.deltaTime;
        if (TryMove(dir * step)) return;
        if (TryMove(new Vector3(dir.x, 0f, 0f).normalized * step * Mathf.Abs(dir.x))) return;
        TryMove(new Vector3(0f, 0f, dir.z).normalized * step * Mathf.Abs(dir.z));
    }

    // Devriye: labirentte dört yönden birine yürü, duvara çarpınca ya da süre dolunca yön değiştir
    void Wander()
    {
        if (agent != null)
        {
            agent.speed = speed * 0.5f;
            wanderTimer -= Time.deltaTime;
            // hedefe vardıysa ya da süre dolduysa NavMesh üzerinde yakın rastgele bir nokta seç
            if (wanderTimer <= 0f || (!agent.pathPending && agent.remainingDistance < 0.4f))
            {
                wanderTimer = Random.Range(3f, 6f);
                Vector2 r = Random.insideUnitCircle * wanderRadius;
                Vector3 target = home + new Vector3(r.x, 0f, r.y);
                if (NavMesh.SamplePosition(target, out NavMeshHit hit, 3f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
            }
            Vector3 v = agent.velocity; v.y = 0f;
            if (v.sqrMagnitude > 0.05f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(v, Vector3.up), 8f * Time.deltaTime);
            return;
        }
        wanderTimer -= Time.deltaTime;
        float step = speed * 0.5f * Time.deltaTime;      // devriye kovalamadan yavaş
        if (wanderTimer <= 0f || !TryMove(wanderDir * step))
        {
            PickWanderDir();
            return;
        }
        transform.rotation = Quaternion.Slerp(transform.rotation,
            Quaternion.LookRotation(wanderDir, Vector3.up), 8f * Time.deltaTime);
    }

    void PickWanderDir()
    {
        wanderTimer = Random.Range(2f, 5f);

        // çok uzaklaştıysa çoğunlukla eve doğru dön (başladığı bölgeyi korusun)
        Vector3 toHome = home - transform.position;
        toHome.y = 0f;
        if (toHome.magnitude > wanderRadius && Random.value < 0.6f)
        {
            wanderDir = Mathf.Abs(toHome.x) > Mathf.Abs(toHome.z)
                ? new Vector3(Mathf.Sign(toHome.x), 0f, 0f)
                : new Vector3(0f, 0f, Mathf.Sign(toHome.z));
            return;
        }

        Vector3[] dirs = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
        wanderDir = dirs[Random.Range(0, dirs.Length)];
    }

    bool HasLineOfSight()
    {
        Vector3 from = transform.position + Vector3.up * bodyY;
        Vector3 target = player.position;
        if (Physics.Linecast(from, target, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.GetComponentInParent<M1PlayerTrigger>() != null) return true;
            return !IsBlocker(hit.collider.transform);
        }
        return true;
    }

    bool TryMove(Vector3 delta)
    {
        if (delta.sqrMagnitude < 1e-8f) return false;
        Vector3 center = transform.position + delta + Vector3.up * bodyY;
        foreach (var h in Physics.OverlapSphere(center, bodyRadius * 0.9f, ~0, QueryTriggerInteraction.Ignore))
            if (IsBlocker(h.transform)) return false;
        transform.position += delta;
        return true;
    }

    static bool IsBlocker(Transform t)
    {
        for (; t != null; t = t.parent)
        {
            string n = t.name.ToLower();
            foreach (var p in BlockPrefixes) if (n.StartsWith(p)) return true;
        }
        return false;
    }

    // ---------- Hasar / ölüm ----------
    // Öldüyse true döner
    public bool TakeDamage(int amount)
    {
        hp -= amount;
        if (hp <= 0)
        {
            openedDoor = OpenNearbyDoor();
            Destroy(gameObject);
            return true;
        }
        return false;
    }

    // Yanındaki kısayol kapısını açar (canavar ölünce kapı açılır)
    bool OpenNearbyDoor()
    {
        Transform best = null;
        float bestD = 4f;     // hücre boyu 3: komşu hücredeki kapı
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            string n = t.name.ToLower();
            if (!n.StartsWith("door") || n.StartsWith("doors")) continue;
            if (!t.gameObject.activeInHierarchy) continue;
            Vector3 d = t.position - transform.position;
            d.y = 0f;
            if (d.magnitude < bestD) { bestD = d.magnitude; best = t; }
        }
        if (best == null) return false;
        best.gameObject.SetActive(false);
        return true;
    }
}
