using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[ExecuteAlways]
public class Map10Finish : MonoBehaviour
{
    public static bool IsLevelFinished { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsLevelFinished = false;
    }

    private static readonly string[] DefaultTeamMemberNames = new string[]
    {
        "Beyza",
        "Siret",
        "Ahmetcan",
        "Osman",
        "Emircan",
        "Haydar",
        "Hasan",
        "Yiğit Kaan",
        "Ali Toprak",
        "Emir"
    };

    [Header("Film Bitişi Jenerik Ayarları")]
    [SerializeField] private float creditsScrollSpeed = 52f;
    [SerializeField] private string[] teamMemberNames = new string[]
    {
        "Beyza",
        "Siret",
        "Ahmetcan",
        "Osman",
        "Emircan",
        "Haydar",
        "Hasan",
        "Yiğit Kaan",
        "Ali Toprak",
        "Emir"
    };

    private bool isFinished = false;
    private float finishTime = 0f;
    private int collectedMandarins = 0;
    private int finalScore = 0;
    private Transform visualContainer;
    private Transform portalRing;
    private Texture2D fadeTex;
    private Texture2D barTex;

    void Awake()
    {
        EnsureTeamNames();
        if (Application.isPlaying)
        {
            IsLevelFinished = false;
        }
    }

    void OnEnable()
    {
        EnsureTeamNames();
        SetupPortalVisuals();
    }

    private void EnsureTeamNames()
    {
        if (teamMemberNames == null || teamMemberNames.Length == 0)
        {
            teamMemberNames = (string[])DefaultTeamMemberNames.Clone();
            return;
        }

        for (int i = 0; i < teamMemberNames.Length; i++)
        {
            if (string.IsNullOrEmpty(teamMemberNames[i]) || teamMemberNames[i].Contains("İsim Soyisim"))
            {
                teamMemberNames = (string[])DefaultTeamMemberNames.Clone();
                return;
            }
        }
    }

    void Start()
    {
        SetupPortalVisuals();
    }

    private void SetupPortalVisuals()
    {
        Transform existing = transform.Find("ExitPortalVisuals");
        if (existing != null)
        {
            visualContainer = existing;
            portalRing = existing.Find("PortalRing");
            return;
        }

        BuildPortalVisuals();
    }

    private void BuildPortalVisuals()
    {
        GameObject container = new GameObject("ExitPortalVisuals");
        visualContainer = container.transform;
        visualContainer.SetParent(transform);
        visualContainer.localPosition = Vector3.zero;
        visualContainer.localRotation = Quaternion.identity;

        float sx = Mathf.Max(0.05f, Mathf.Abs(transform.localScale.x));
        float sy = Mathf.Max(0.05f, Mathf.Abs(transform.localScale.y));
        float sz = Mathf.Max(0.05f, Mathf.Abs(transform.localScale.z));
        visualContainer.localScale = new Vector3(1f / sx, 1f / sy, 1f / sz);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material goldMat = new Material(shader) { color = new Color(1f, 0.78f, 0.15f) };
        Material portalGlowMat = new Material(shader) { color = new Color(0.1f, 0.95f, 0.4f) };
        Material gemMat = new Material(shader) { color = new Color(0.2f, 0.8f, 1f) };

        // Sol Sütun
        GameObject leftPillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        leftPillar.name = "LeftPillar";
        leftPillar.transform.SetParent(visualContainer);
        leftPillar.transform.localPosition = new Vector3(-1.2f, 1.6f, 0f);
        leftPillar.transform.localScale = new Vector3(0.35f, 1.6f, 0.35f);
        StripCollider(leftPillar);
        leftPillar.GetComponent<Renderer>().material = goldMat;

        // Sağ Sütun
        GameObject rightPillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rightPillar.name = "RightPillar";
        rightPillar.transform.SetParent(visualContainer);
        rightPillar.transform.localPosition = new Vector3(1.2f, 1.6f, 0f);
        rightPillar.transform.localScale = new Vector3(0.35f, 1.6f, 0.35f);
        StripCollider(rightPillar);
        rightPillar.GetComponent<Renderer>().material = goldMat;

        // Üst Kemer / Kiriş
        GameObject arch = GameObject.CreatePrimitive(PrimitiveType.Cube);
        arch.name = "Arch";
        arch.transform.SetParent(visualContainer);
        arch.transform.localPosition = new Vector3(0f, 3.2f, 0f);
        arch.transform.localScale = new Vector3(2.8f, 0.35f, 0.5f);
        StripCollider(arch);
        arch.GetComponent<Renderer>().material = goldMat;

        // Ortada Dönen Enerji Portalı (Glow Ring)
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ring.name = "PortalRing";
        portalRing = ring.transform;
        portalRing.SetParent(visualContainer);
        portalRing.localPosition = new Vector3(0f, 1.7f, 0f);
        portalRing.localScale = new Vector3(1.7f, 2.3f, 0.25f);
        StripCollider(ring);
        ring.GetComponent<Renderer>().material = portalGlowMat;

        // Üst Mücevher / Kristal
        GameObject gem = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        gem.name = "ArchGem";
        gem.transform.SetParent(visualContainer);
        gem.transform.localPosition = new Vector3(0f, 3.65f, 0f);
        gem.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        StripCollider(gem);
        gem.GetComponent<Renderer>().material = gemMat;
    }

    private void StripCollider(GameObject obj)
    {
        Collider c = obj.GetComponent<Collider>();
        if (c != null)
        {
            if (Application.isPlaying) Destroy(c);
            else DestroyImmediate(c);
        }
    }

    void Update()
    {
        // Portal enerjisinin hafifçe dalgalanıp dönmesi
        if (portalRing != null)
        {
            portalRing.Rotate(Vector3.forward, 35f * Time.deltaTime, Space.Self);
            float pulse = 1f + Mathf.Sin(Time.time * 3f) * 0.08f;
            portalRing.localScale = new Vector3(1.7f * pulse, 2.3f * pulse, 0.25f);
        }

        if (Application.isPlaying && isFinished && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            RestartLevel();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (isFinished) return;

        if (other.CompareTag("Player") || other.GetComponent<M10PlayerMove>() != null)
        {
            TriggerFinish(other.gameObject);
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (isFinished) return;

        if (collision.gameObject.CompareTag("Player") || collision.gameObject.GetComponent<M10PlayerMove>() != null)
        {
            TriggerFinish(collision.gameObject);
        }
    }

    private void TriggerFinish(GameObject player)
    {
        isFinished = true;
        IsLevelFinished = true;
        finishTime = Time.unscaledTime;

        Debug.Log("[Map10] 🏆 LEVEL COMPLETED! Sinematik bitiş başlıyor!");

        // Oyuncu hareketini durdur
        Rigidbody playerRb = player.GetComponent<Rigidbody>();
        if (playerRb != null)
        {
            playerRb.linearVelocity = Vector3.zero;
            playerRb.angularVelocity = Vector3.zero;
        }

        // Kalan mandalinaları al
        Map10PlayerCarry carry = player.GetComponent<Map10PlayerCarry>();
        if (carry != null)
        {
            collectedMandarins = carry.MandarinCount;
        }

        // Tur sayacını ve HUD'u zafer için durdur (GameOver paneli açmadan)
        if (M10Round.Instance != null)
        {
            int bonus = 300 + Mathf.CeilToInt(M10Round.Instance.TimeLeft) * 3 + collectedMandarins * 20;
            M10Round.Instance.AddPoints(bonus);
            finalScore = M10Round.Instance.Score;
            M10Round.Instance.StopForVictory();
        }

        // Sahnedeki tüm sesleri sustur ve sadece M10bitiş müziğini çal
        M10AudioManager.EnsureInstance().PlayFinishAndSilenceAll();

        // Sinematik göğe yükselme kamerasını başlat + hafif kutlama sarsıntısı
        if (Map10CameraFollow.Instance != null)
        {
            Map10CameraFollow.Instance.StartFinishCinematic(player.transform.position);
            Map10CameraFollow.Instance.Shake(0.6f, 0.25f);
        }

        // Konfeti / Kutlama Parçacıkları Saç
        SpawnCelebrationParticles(player.transform.position);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void RestartLevel()
    {
        IsLevelFinished = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void SpawnCelebrationParticles(Vector3 origin)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Color[] colors = new Color[]
        {
            new Color(1f, 0.85f, 0.1f),
            new Color(1f, 0.45f, 0f),
            new Color(0.2f, 0.85f, 0.3f),
            new Color(0.9f, 0.2f, 0.4f),
            new Color(0.2f, 0.6f, 1f)
        };

        for (int i = 0; i < 25; i++)
        {
            GameObject confetti = GameObject.CreatePrimitive(PrimitiveType.Cube);
            confetti.name = "Confetti";
            confetti.transform.position = origin + Vector3.up * 1.5f + Random.insideUnitSphere * 0.5f;
            confetti.transform.localScale = new Vector3(0.12f, 0.12f, 0.04f);
            confetti.transform.rotation = Random.rotation;

            Collider c = confetti.GetComponent<Collider>();
            if (c != null) Destroy(c);

            Material mat = new Material(shader) { color = colors[i % colors.Length] };
            confetti.GetComponent<Renderer>().material = mat;

            Rigidbody rb = confetti.AddComponent<Rigidbody>();
            rb.mass = 0.02f;
            rb.linearVelocity = (Random.onUnitSphere + Vector3.up * 2f) * Random.Range(3f, 7f);
            rb.angularVelocity = Random.insideUnitSphere * 20f;

            Destroy(confetti, 3f);
        }
    }

    private void EnsureOverlayTextures()
    {
        if (fadeTex == null)
        {
            fadeTex = new Texture2D(1, 1);
            fadeTex.SetPixel(0, 0, Color.black);
            fadeTex.Apply();
        }
        if (barTex == null)
        {
            barTex = new Texture2D(1, 1);
            barTex.SetPixel(0, 0, Color.black);
            barTex.Apply();
        }
    }

    private void DrawCreditLine(float y, string text, GUIStyle style, float height = 40f)
    {
        if (y + height < 45f || y > Screen.height - 45f) return;

        GUIStyle shadow = new GUIStyle(style);
        shadow.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
        GUI.Label(new Rect(2f, y + 2f, Screen.width, height), text, shadow);
        GUI.Label(new Rect(0f, y, Screen.width, height), text, style);
    }

    void OnGUI()
    {
        if (!isFinished) return;

        EnsureTeamNames();
        EnsureOverlayTextures();

        float elapsed = Mathf.Max(0f, Time.unscaledTime - finishTime);

        // Yavaşça koyulaşan atmosferik perde (alttan yükselen labirent hala görünsün)
        float bgAlpha = Mathf.Lerp(0f, 0.56f, Mathf.Clamp01(elapsed / 2.8f));
        GUI.color = new Color(0f, 0f, 0f, bgAlpha);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), fadeTex);

        // Sinematik üst ve alt film şeritleri (Letterbox)
        float barHeight = 52f;
        GUI.color = new Color(0f, 0f, 0f, 0.92f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, barHeight), barTex);
        GUI.DrawTexture(new Rect(0, Screen.height - barHeight, Screen.width, barHeight), barTex);
        GUI.color = Color.white;

        // Yazı stilleri
        GUIStyle titleStyle = new GUIStyle
        {
            fontSize = 36,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        titleStyle.normal.textColor = new Color(1f, 0.82f, 0.2f);

        GUIStyle subtitleStyle = new GUIStyle
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        subtitleStyle.normal.textColor = new Color(1f, 0.58f, 0.15f);

        GUIStyle sectionStyle = new GUIStyle
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        sectionStyle.normal.textColor = new Color(0.85f, 0.9f, 1f);

        GUIStyle nameStyle = new GUIStyle
        {
            fontSize = 24,
            fontStyle = FontStyle.Normal,
            alignment = TextAnchor.MiddleCenter
        };
        nameStyle.normal.textColor = Color.white;

        GUIStyle statsStyle = new GUIStyle
        {
            fontSize = 19,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        statsStyle.normal.textColor = new Color(0.45f, 1f, 0.55f);

        GUIStyle thanksStyle = new GUIStyle
        {
            fontSize = 30,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        thanksStyle.normal.textColor = new Color(1f, 0.85f, 0.25f);

        // Alttan yukarı akan film jeneriği başlangıç Y konumu
        int count = teamMemberNames != null ? teamMemberNames.Length : 0;
        float creditsBlockHeight = 250f + count * 46f;
        float rawStartY = Screen.height - 40f - elapsed * creditsScrollSpeed;
        float finalStopY = (Screen.height * 0.5f) - creditsBlockHeight;
        float startY = Mathf.Max(finalStopY, rawStartY);

        float cursorY = startY;
        DrawCreditLine(cursorY, "🏆 PORTAKALCIK 🏆", titleStyle, 50f);
        cursorY += 54f;

        DrawCreditLine(cursorY, "MAP 10 — SON BÖLÜM TAMAMLANDI", subtitleStyle, 34f);
        cursorY += 68f;

        DrawCreditLine(cursorY, "— EMEĞİ GEÇENLER —", sectionStyle, 36f);
        cursorY += 52f;

        if (teamMemberNames != null)
        {
            for (int i = 0; i < teamMemberNames.Length; i++)
            {
                DrawCreditLine(cursorY, teamMemberNames[i], nameStyle, 40f);
                cursorY += 46f;
            }
        }

        cursorY += 32f;
        DrawCreditLine(cursorY, $"Toplam Skor: {finalScore}   |   Kalan Mandalina: {collectedMandarins}", statsStyle, 34f);
        cursorY += 54f;

        DrawCreditLine(cursorY, "OYNADIĞINIZ İÇİN TEŞEKKÜRLER!", thanksStyle, 48f);

        // Sağ alt köşede tekrar oyna butonu (4 saniye sonra görünür)
        if (elapsed > 3.5f)
        {
            float btnW = 165f;
            float btnH = 34f;
            if (GUI.Button(new Rect(Screen.width - btnW - 20f, Screen.height - barHeight + 9f, btnW, btnH), "Tekrar Oyna [R]"))
            {
                RestartLevel();
            }
        }
    }
}
