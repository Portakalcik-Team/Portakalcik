using UnityEngine;

public class Map10MandarinBullet : MonoBehaviour
{
    [SerializeField] private float speed = 34f;
    [SerializeField] private float lifetime = 4f;
    [SerializeField] private int damage = 1;

    private Rigidbody rb;
    private bool hasHit = false;
    private float gravityDelay = 0.24f;
    private float elapsed = 0f;
    private bool isHeavy = false;

    public void Launch(Vector3 direction, int customDamage = 1, float customSpeed = 34f, float straightDuration = 0.24f, bool heavy = false)
    {
        damage = customDamage;
        speed = customSpeed;
        gravityDelay = straightDuration;
        isHeavy = heavy;

        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }

        // Yakın ve orta mesafede nişangaha dümdüz gitmesi için kısa süre yerçekimsiz uçar, sonra alçalır
        rb.useGravity = false;
        rb.mass = isHeavy ? 0.8f : 0.3f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        SphereCollider sc = GetComponent<SphereCollider>();
        if (sc != null)
        {
            sc.radius = 0.72f;
        }

        Vector3 launchDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
        rb.linearVelocity = launchDir * speed;
        rb.angularVelocity = Random.insideUnitSphere * 15f;

        // Başlangıç noktasında hemen düşman var mı kontrol et
        Collider[] overlaps = Physics.OverlapSphere(transform.position, isHeavy ? 0.65f : 0.45f);
        foreach (Collider col in overlaps)
        {
            if (col.gameObject != gameObject && !col.CompareTag("Player"))
            {
                Map10Enemy enemy = col.GetComponentInParent<Map10Enemy>();
                if (enemy != null)
                {
                    HandleHit(col.gameObject);
                    return;
                }
            }
        }

        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        if (rb == null || hasHit) return;

        elapsed += Time.deltaTime;
        if (!rb.useGravity && elapsed >= gravityDelay)
        {
            rb.useGravity = true;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        HandleHit(collision.gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || other.GetComponent<Map10MandarinBullet>() != null)
            return;

        if (other.isTrigger &&
            other.GetComponentInParent<Map10Enemy>() == null &&
            other.GetComponent<M10Door>() == null)
            return;

        HandleHit(other.gameObject);
    }

    private void HandleHit(GameObject hitObj)
    {
        if (hasHit) return;

        Map10Enemy enemy = hitObj.GetComponentInParent<Map10Enemy>();
        if (enemy != null)
        {
            hasHit = true;
            enemy.TakeDamage(damage, transform.position);
            if (Map10CameraFollow.Instance != null)
            {
                Map10CameraFollow.Instance.TriggerHitMarker();
            }
            SpawnSplashEffect();
            Destroy(gameObject);
            return;
        }

        if (!hitObj.CompareTag("Player"))
        {
            hasHit = true;
            SpawnSplashEffect();
            Destroy(gameObject);
        }
    }

    private void SpawnSplashEffect()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Color juiceColor = isHeavy ? new Color(1f, 0.75f, 0.1f) : new Color(1f, 0.45f, 0f);
        Material orangeMat = new Material(shader) { color = juiceColor };
        int count = isHeavy ? 12 : 6;

        for (int i = 0; i < count; i++)
        {
            GameObject splash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            splash.name = "MandarinJuice";
            splash.transform.position = transform.position + Random.insideUnitSphere * (isHeavy ? 0.3f : 0.15f);
            splash.transform.localScale = Vector3.one * Random.Range(isHeavy ? 0.14f : 0.08f, isHeavy ? 0.24f : 0.14f);

            Collider c = splash.GetComponent<Collider>();
            if (c != null) Destroy(c);

            splash.GetComponent<Renderer>().material = orangeMat;

            Rigidbody sRb = splash.AddComponent<Rigidbody>();
            sRb.mass = 0.05f;
            sRb.linearVelocity = (Random.onUnitSphere + Vector3.up * 0.8f) * Random.Range(2f, isHeavy ? 6f : 4.5f);

            Destroy(splash, 0.6f);
        }
    }
}
