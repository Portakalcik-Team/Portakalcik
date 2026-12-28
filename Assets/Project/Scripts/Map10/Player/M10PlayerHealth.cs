using UnityEngine;

/// <summary>
/// Oyuncunun 100 HP can sistemi: kırmızı kanlı korku temalı parçalı can barı,
/// düşük canda ve darbe anında ekran kenarında kanlı vinyet flaşı ve 0 HP Game Over.
/// </summary>
public class M10PlayerHealth : MonoBehaviour
{
    public static M10PlayerHealth Instance { get; private set; }

    [Header("Oyuncu Can Ayarları")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private float hitInvulnerability = 0.35f;

    private int currentHealth;
    private float displayedHealth;
    private float invulnTimer = 0f;
    private float damageFlashAlpha = 0f;
    private bool isDead = false;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;

    // seviye geçişi (M10LevelFlow): önceki haritadan gelen can
    public void SetHealth(int value)
    {
        currentHealth = Mathf.Clamp(value, 1, maxHealth);
        displayedHealth = currentHealth;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    public static M10PlayerHealth EnsureOnPlayer()
    {
        if (Instance != null) return Instance;

        M10PlayerHealth existing = FindFirstObjectByType<M10PlayerHealth>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) return null;

        Instance = player.AddComponent<M10PlayerHealth>();
        return Instance;
    }

    void Awake()
    {
        Instance = this;
        currentHealth = maxHealth;
        displayedHealth = maxHealth;
        isDead = false;
    }

    void Update()
    {
        if (!Application.isPlaying) return;

        if (invulnTimer > 0f) invulnTimer -= Time.deltaTime;
        if (damageFlashAlpha > 0f) damageFlashAlpha = Mathf.Max(0f, damageFlashAlpha - Time.deltaTime * 1.9f);
        displayedHealth = Mathf.Lerp(displayedHealth, currentHealth, Time.deltaTime * 10f);
    }

    public void TakeDamage(int amount)
    {
        if (isDead || M10Round.Stopped || Map10Finish.IsLevelFinished || amount <= 0) return;
        if (invulnTimer > 0f) return;

        invulnTimer = hitInvulnerability;
        currentHealth = Mathf.Max(0, currentHealth - amount);
        damageFlashAlpha = 0.85f;

        if (currentHealth <= 0)
        {
            isDead = true;
            if (M10LevelFlow.Current != null) { M10LevelFlow.PlayerDied(); return; }   // ölüm kuralı: Seviye 9'a dön
            if (M10Round.Instance != null)
            {
                M10Round.Instance.EndRound("ÖLDÜN!\nCanın Tükendi!");
            }
        }
    }

    void OnGUI()
    {
        if (!Application.isPlaying) return;

        // Korku atmosferi kan vinyeti: sürekli hafif çevre + düşük canda nabız + darbede patlama
        if (!M10Round.Stopped && !Map10Finish.IsLevelFinished)
        {
            float baseHorror = 0.22f;
            float lowHpPulse = 0f;
            if (currentHealth <= 40)
            {
                float severity = 1f - (currentHealth / 40f);
                lowHpPulse = severity * (0.28f + 0.16f * Mathf.Sin(Time.time * 6.5f));
            }
            float totalBloodAlpha = Mathf.Clamp01(Mathf.Max(baseHorror + lowHpPulse, damageFlashAlpha * 0.72f));
            if (totalBloodAlpha > 0.01f)
            {
                Color prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, totalBloodAlpha);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), M10HudStyle.GetBloodVignette());
                GUI.color = prev;
            }
        }

        if (M10Round.Stopped || Map10Finish.IsLevelFinished || M10AudioManager.IsSettingsOpen) return;

        // Sol altta köşeleri kesik kırmızı korku temalı 10 bölmeli Can Barı
        float w = 286f;
        float h = 50f;
        float x = 20f;
        float y = Screen.height - 150f;

        Texture2D panelTex = M10HudStyle.GetChamferedPanel(
            "hp_panel", 286, 50, 14,
            new Color(0.14f, 0.03f, 0.05f, 0.90f),
            new Color(0.05f, 0.02f, 0.03f, 0.95f),
            new Color(0.78f, 0.12f, 0.14f, 0.95f),
            new Color(0.95f, 0.18f, 0.14f, 1f),
            true, true
        );
        GUI.DrawTexture(new Rect(x, y, w, h), panelTex);

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 11;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.normal.textColor = new Color(1f, 0.58f, 0.52f);
        GUI.Label(new Rect(x + 14f, y + 4f, 130f, 16f), "HAYAT / KAN", titleStyle);

        GUIStyle valStyle = new GUIStyle(titleStyle);
        valStyle.fontSize = 13;
        valStyle.alignment = TextAnchor.MiddleRight;
        valStyle.normal.textColor = currentHealth <= 30
            ? Color.Lerp(new Color(1f, 0.25f, 0.2f), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 10f))
            : new Color(1f, 0.92f, 0.88f);
        GUI.Label(new Rect(x + 140f, y + 3f, w - 156f, 18f), $"{currentHealth} / {maxHealth}", valStyle);

        // 10 parçalı segmentli kan barı
        int segments = 10;
        float barX = x + 14f;
        float barY = y + 24f;
        float barW = w - 28f;
        float barH = 15f;
        float gap = 3f;
        float segW = (barW - gap * (segments - 1)) / segments;

        float hpUnits = Mathf.Clamp(displayedHealth / Mathf.Max(1f, maxHealth) * segments, 0f, segments);
        Color oldCol = GUI.color;

        for (int i = 0; i < segments; i++)
        {
            float sx = barX + i * (segW + gap);
            GUI.color = new Color(0.18f, 0.04f, 0.06f, 0.95f);
            GUI.DrawTexture(new Rect(sx, barY, segW, barH), M10HudStyle.WhiteTex);

            float fill = Mathf.Clamp01(hpUnits - i);
            if (fill > 0.01f)
            {
                Color segCol = currentHealth <= 30
                    ? Color.Lerp(new Color(0.75f, 0.05f, 0.06f), new Color(1f, 0.24f, 0.16f), 0.5f + 0.5f * Mathf.Sin(Time.time * 10f))
                    : Color.Lerp(new Color(0.62f, 0.04f, 0.08f), new Color(0.95f, 0.22f, 0.12f), (float)i / (segments - 1));
                GUI.color = segCol;
                GUI.DrawTexture(new Rect(sx, barY, segW * fill, barH), M10HudStyle.WhiteTex);

                // Üst kenarda ince parlama çizgisi
                GUI.color = new Color(1f, 0.65f, 0.55f, 0.45f);
                GUI.DrawTexture(new Rect(sx, barY, segW * fill, 2f), M10HudStyle.WhiteTex);
            }
        }
        GUI.color = oldCol;
    }
}
