using UnityEngine;
using UnityEngine.InputSystem;

public class Map10PlayerShooter : MonoBehaviour
{
    [Header("Atış Ayarları")]
    [SerializeField] private float shootCooldown = 0.22f;
    [SerializeField] private float bulletScale = 0.22f;
    [SerializeField] private float heavyBulletScale = 0.62f;

    private Map10PlayerCarry carry;
    private float nextShootTime = 0f;
    private Material bulletMaterial;
    private Material heavyBulletMaterial;
    private Material leafMaterial;

    void Start()
    {
        carry = GetComponent<Map10PlayerCarry>();

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        bulletMaterial = new Material(shader) { color = new Color(1f, 0.5f, 0f) };
        heavyBulletMaterial = new Material(shader) { color = new Color(1f, 0.78f, 0.08f) };
        heavyBulletMaterial.EnableKeyword("_EMISSION");
        heavyBulletMaterial.SetColor("_EmissionColor", new Color(0.7f, 0.35f, 0.02f));

        leafMaterial = new Material(shader) { color = new Color(0.2f, 0.75f, 0.2f) };
    }

    void Update()
    {
        if (M10Round.Stopped || Time.timeScale <= 0f || M10AudioManager.IsSettingsOpen || Map10Finish.IsLevelFinished) return;
        if (Time.time < nextShootTime) return;

        bool normalPressed = false;
        bool heavyPressed = false;

        if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame) normalPressed = true;
            if (Mouse.current.rightButton.wasPressedThisFrame) heavyPressed = true;
        }
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
        {
            normalPressed = true;
        }

        if (heavyPressed)
        {
            TryShootHeavyMandarin();
        }
        else if (normalPressed)
        {
            TryShootMandarin();
        }
    }

    private void TryShootMandarin()
    {
        if (carry == null) carry = GetComponent<Map10PlayerCarry>();

        if (carry == null || carry.MandarinCount <= 0)
        {
            Debug.Log("[Map10] Fırlatacak normal mandalina yok! Ağaçlardan veya Light pad'den topla.");
            return;
        }

        if (carry.UseMandarin(1))
        {
            nextShootTime = Time.time + shootCooldown;
            Shoot(false);
        }
    }

    private void TryShootHeavyMandarin()
    {
        if (carry == null) carry = GetComponent<Map10PlayerCarry>();

        if (carry == null || carry.HeavyMandarinCount <= 0)
        {
            Debug.Log("[Map10] Heavy mandalina yok! Heavy pad'den al.");
            return;
        }

        if (carry.UseHeavyMandarin(1))
        {
            nextShootTime = Time.time + shootCooldown * 1.3f;
            Shoot(true);
        }
    }

    private bool IsIgnoredRaycastCollider(Collider col)
    {
        if (col == null || col.CompareTag("Player")) return true;
        if (col.transform == transform || col.transform.IsChildOf(transform)) return true;
        if (col.GetComponent<Map10MandarinBullet>() != null) return true;
        if (col.isTrigger &&
            col.GetComponentInParent<Map10Enemy>() == null &&
            col.GetComponent<M10Door>() == null)
            return true;
        return false;
    }

    private bool HasLineOfSight(Vector3 origin, Vector3 targetPos, Map10Enemy targetEnemy)
    {
        Vector3 delta = targetPos - origin;
        float dist = delta.magnitude;
        if (dist <= 0.05f) return true;

        RaycastHit[] hits = Physics.RaycastAll(origin, delta / dist, dist);
        foreach (RaycastHit hit in hits)
        {
            if (IsIgnoredRaycastCollider(hit.collider)) continue;

            Map10Enemy hitEnemy = hit.collider.GetComponentInParent<Map10Enemy>();
            if (hitEnemy == targetEnemy) continue;

            // Başka bir katı duvar/engel öndeyse görüş hattı kapalı
            if (hit.distance < dist - 0.1f && Mathf.Abs(hit.normal.y) < 0.75f)
            {
                return false;
            }
        }
        return true;
    }

    private void HitEnemyImmediate(Map10Enemy enemy, Vector3 hitPos, int damage, bool isHeavy)
    {
        enemy.TakeDamage(damage, hitPos);
        if (Map10CameraFollow.Instance != null) Map10CameraFollow.Instance.TriggerHitMarker();
        SpawnInstantSplash(hitPos, isHeavy);
    }

    private Map10Enemy FindPointBlankEnemy(Vector3 aimOrigin, Vector3 aimDirection, out Vector3 hitPos)
    {
        hitPos = Vector3.zero;
        // Oyuncu havaya/tavana bakıyorsa alttaki canavara kilitleme
        if (aimDirection.y > 0.45f) return null;

        Vector3 flatForward = new Vector3(aimDirection.x, 0f, aimDirection.z);
        if (flatForward.sqrMagnitude < 0.001f)
        {
            flatForward = new Vector3(transform.forward.x, 0f, transform.forward.z);
        }
        if (flatForward.sqrMagnitude < 0.001f) return null;
        flatForward.Normalize();

        Map10Enemy[] enemies = Object.FindObjectsByType<Map10Enemy>(FindObjectsSortMode.None);
        Map10Enemy bestEnemy = null;
        float bestDist = float.MaxValue;
        Vector3 bestHitPos = Vector3.zero;

        Vector2 playerXZ = new Vector2(transform.position.x, transform.position.z);

        foreach (Map10Enemy enemy in enemies)
        {
            if (enemy == null || !enemy.gameObject.activeInHierarchy) continue;

            Vector3 enemyPos = enemy.transform.position;
            float flatDist = Vector2.Distance(playerXZ, new Vector2(enemyPos.x, enemyPos.z));
            if (flatDist > 3.6f) continue;

            float verticalDelta = Mathf.Abs(enemyPos.y - transform.position.y);
            if (verticalDelta > 2.8f) continue;

            Vector3 toEnemyFlat = new Vector3(enemyPos.x - transform.position.x, 0f, enemyPos.z - transform.position.z);
            float dot = toEnemyFlat.sqrMagnitude > 0.0001f
                ? Vector3.Dot(flatForward, toEnemyFlat.normalized)
                : 1f;

            // Dibimizdeki (<=1.55m) canavarlar için geniş açı, 3.6m'ye kadar ön koni kontrolü
            float minDot = flatDist <= 1.55f ? 0.30f : 0.72f;
            if (dot < minDot) continue;

            Collider enemyCol = enemy.GetComponentInChildren<Collider>();
            Vector3 centerPos = enemyCol != null ? enemyCol.bounds.center : enemyPos + Vector3.up * 0.55f;
            if (!HasLineOfSight(aimOrigin, centerPos, enemy)) continue;

            if (flatDist < bestDist)
            {
                bestDist = flatDist;
                bestEnemy = enemy;
                bestHitPos = enemyCol != null ? enemyCol.ClosestPoint(aimOrigin) : centerPos;
            }
        }

        hitPos = bestHitPos;
        return bestEnemy;
    }

    private Camera ResolveAimCamera()
    {
        if (Camera.main != null) return Camera.main;
        if (Map10CameraFollow.Instance != null)
        {
            Camera followCam = Map10CameraFollow.Instance.GetComponent<Camera>();
            if (followCam != null && followCam.isActiveAndEnabled) return followCam;
        }
        return Object.FindFirstObjectByType<Camera>();
    }

    private void Shoot(bool isHeavy)
    {
        Camera cam = ResolveAimCamera();
        Ray aimRay = cam != null
            ? cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
            : new Ray(transform.position + Vector3.up * 1.35f, transform.forward);

        Vector3 aimOrigin = aimRay.origin;
        Vector3 aimDirection = aimRay.direction.normalized;

        int damage = isHeavy ? 999 : 1;
        float speed = isHeavy ? 38f : 34f;
        float scale = isHeavy ? heavyBulletScale : bulletScale;

        // Silah tepmesi ve atış sesi
        if (Map10CameraFollow.Instance != null)
        {
            Map10CameraFollow.Instance.TriggerGunRecoil();
            if (isHeavy) Map10CameraFollow.Instance.Shake(0.16f, 0.18f);
        }
        M10AudioManager.EnsureInstance().PlayShoot();

        // 1. KESİN NİŞANGAH RAYCAST KONTROLÜ (Nişangah neredeyse tam orayı vur!)
        Vector3 targetPoint = aimOrigin + aimDirection * 40f;
        float firstHitDist = 40f;
        RaycastHit[] rayHits = Physics.RaycastAll(aimRay, 60f);
        System.Array.Sort(rayHits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit rh in rayHits)
        {
            if (IsIgnoredRaycastCollider(rh.collider)) continue;

            if (rh.distance > 0.02f)
            {
                targetPoint = rh.point;
                firstHitDist = rh.distance;

                // Yakın-orta mesafede (5.5m içi) tam nişangah altındaki canavarı anında ıskalamadan vur
                Map10Enemy directEnemy = rh.collider.GetComponentInParent<Map10Enemy>();
                if (directEnemy != null && rh.distance <= 5.5f)
                {
                    HitEnemyImmediate(directEnemy, rh.point, damage, isHeavy);
                    return;
                }
                break;
            }
        }

        // 2. YAKIN MESAFE AFFEDİCİ KÜRE KONTROLÜ (4.2m içi, zemin ışını kesmez)
        RaycastHit[] closeHits = Physics.SphereCastAll(aimRay, 0.42f, 4.2f);
        System.Array.Sort(closeHits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit ch in closeHits)
        {
            if (IsIgnoredRaycastCollider(ch.collider)) continue;

            Map10Enemy nearEnemy = ch.collider.GetComponentInParent<Map10Enemy>();
            if (nearEnemy != null)
            {
                Vector3 hitPos = ch.point != Vector3.zero ? ch.point : nearEnemy.transform.position + Vector3.up * 0.5f;
                if (HasLineOfSight(aimOrigin, hitPos, nearEnemy))
                {
                    HitEnemyImmediate(nearEnemy, hitPos, damage, isHeavy);
                    return;
                }
            }
            else if (Mathf.Abs(ch.normal.y) < 0.7f && ch.distance > 0.35f)
            {
                // Duvar daha yakınsa arkasındakini vurma
                break;
            }
        }

        // 3. DİP DİBE ÖN KONİ KONTROLÜ (Kamera yüksekteyken ayak dibindeki kısa canavarı kaçırmamak için)
        Map10Enemy pointBlankEnemy = FindPointBlankEnemy(aimOrigin, aimDirection, out Vector3 pointBlankHit);
        if (pointBlankEnemy != null)
        {
            HitEnemyImmediate(pointBlankEnemy, pointBlankHit, damage, isHeavy);
            return;
        }

        // 4. FİZİKSEL MERMİ FIRLATMA (Nişangahın hedef noktasına dümdüz gider, uzakta doğal alçalır)
        float spawnForward = Mathf.Min(0.45f, Mathf.Max(0.12f, firstHitDist * 0.45f));
        Vector3 spawnPos = aimOrigin + aimDirection * spawnForward;
        if (cam != null && firstHitDist > 1.2f)
        {
            spawnPos += cam.transform.right * 0.14f - cam.transform.up * 0.09f;
        }

        Vector3 shootDir = firstHitDist > 1.2f
            ? (targetPoint - spawnPos).normalized
            : aimDirection;

        GameObject bullet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bullet.name = isHeavy ? "HeavyMandarinBullet" : "MandarinBullet";
        bullet.transform.position = spawnPos;
        bullet.transform.localScale = Vector3.one * scale;

        Renderer rend = bullet.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.material = isHeavy && heavyBulletMaterial != null ? heavyBulletMaterial : bulletMaterial;
        }

        // Minik yaprak
        GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leaf.name = "Leaf";
        leaf.transform.SetParent(bullet.transform);
        leaf.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        leaf.transform.localScale = new Vector3(0.35f, 0.15f, 0.2f);
        Collider leafCol = leaf.GetComponent<Collider>();
        if (leafCol != null) Destroy(leafCol);
        Renderer leafRend = leaf.GetComponent<Renderer>();
        if (leafRend != null && leafMaterial != null)
        {
            leafRend.material = leafMaterial;
        }

        Collider bulletCol = bullet.GetComponent<Collider>();
        if (bulletCol != null)
        {
            foreach (Collider pCol in GetComponentsInChildren<Collider>())
            {
                if (pCol != null) Physics.IgnoreCollision(pCol, bulletCol);
            }
        }

        Map10MandarinBullet bulletScript = bullet.AddComponent<Map10MandarinBullet>();
        bulletScript.Launch(shootDir, damage, speed, 0.45f, isHeavy);
    }

    private void SpawnInstantSplash(Vector3 pos, bool isHeavy)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Color cColor = isHeavy ? new Color(1f, 0.75f, 0.1f) : new Color(1f, 0.45f, 0f);
        Material orangeMat = new Material(shader) { color = cColor };
        int count = isHeavy ? 12 : 6;

        for (int i = 0; i < count; i++)
        {
            GameObject splash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            splash.name = "MandarinJuice";
            splash.transform.position = pos + Random.insideUnitSphere * (isHeavy ? 0.28f : 0.15f);
            splash.transform.localScale = Vector3.one * Random.Range(isHeavy ? 0.14f : 0.08f, isHeavy ? 0.22f : 0.14f);
            Collider c = splash.GetComponent<Collider>();
            if (c != null) Destroy(c);
            splash.GetComponent<Renderer>().material = orangeMat;

            Rigidbody sRb = splash.AddComponent<Rigidbody>();
            sRb.mass = 0.05f;
            sRb.linearVelocity = (Random.onUnitSphere + Vector3.up * 0.8f) * Random.Range(2f, isHeavy ? 6f : 4f);
            Destroy(splash, 0.5f);
        }
    }
}
