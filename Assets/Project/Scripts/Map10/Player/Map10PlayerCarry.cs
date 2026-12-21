using System.Collections.Generic;
using UnityEngine;

public class Map10PlayerCarry : MonoBehaviour
{
    [Header("Mandalina Kemeri Ayarları")]
    [SerializeField] private float beltRadius = 0.42f;       // Belin etrafındaki yarıçap
    [SerializeField] private float beltHeight = -0.1f;       // Karakterin merkezine göre bel yüksekliği
    [SerializeField] private float orbScale = 0.16f;         // Beldeki mandalina bilyelerinin boyutu
    [SerializeField] private Color mandarinColor = new Color(1f, 0.5f, 0f); // Canlı turuncu renk
    [SerializeField] private int maxBeltCapacity = 16;       // Belde gösterilebilecek maksimum bilye

    [Header("Durum")]
    [SerializeField] private int mandarinCount = 0;
    [SerializeField] private int heavyMandarinCount = 0;
    private Texture2D hudBgTex;
    private Texture2D hudAccentTex;
    private Texture2D hudHeavyAccentTex;

    public int MandarinCount => mandarinCount;
    public int HeavyMandarinCount => heavyMandarinCount;

    // Belde oluşturulan mandalina objeleri
    private readonly List<GameObject> beltOrbs = new List<GameObject>();
    private Transform beltContainer;
    private Material mandarinMaterial;

    void Awake()
    {
        // Bel mandalinaları için container oluştur
        GameObject container = new GameObject("MandarinBelt");
        container.transform.SetParent(transform);
        container.transform.localPosition = new Vector3(0f, beltHeight, 0f);
        container.transform.localRotation = Quaternion.identity;
        beltContainer = container.transform;

        // Ortak mandalina materyali
        Shader standardShader = Shader.Find("Universal Render Pipeline/Lit");
        if (standardShader == null) standardShader = Shader.Find("Standard");

        if (standardShader != null)
        {
            mandarinMaterial = new Material(standardShader)
            {
                color = mandarinColor
            };
        }
    }

    private void UpdateBeltVisuals()
    {
        int visualCount = Mathf.Min(mandarinCount, maxBeltCapacity);

        // Eksik objeleri oluştur
        while (beltOrbs.Count < visualCount)
        {
            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = $"BeltMandarin_{beltOrbs.Count}";
            orb.transform.SetParent(beltContainer);
            orb.transform.localScale = Vector3.one * orbScale;

            // Collider'ını kaldır ki oyuncuya çarpmasın
            Collider col = orb.GetComponent<Collider>();
            if (col != null) Destroy(col);

            // Materyal ata
            if (mandarinMaterial != null)
            {
                Renderer rend = orb.GetComponent<Renderer>();
                if (rend != null) rend.material = mandarinMaterial;
            }

            beltOrbs.Add(orb);
        }

        // Fazla objeleri sil
        while (beltOrbs.Count > visualCount)
        {
            GameObject orb = beltOrbs[beltOrbs.Count - 1];
            beltOrbs.RemoveAt(beltOrbs.Count - 1);
            if (orb != null) Destroy(orb);
        }

        // Dairesel olarak belin etrafına yerleştir
        if (visualCount > 0)
        {
            float angleStep = 360f / visualCount;
            for (int i = 0; i < visualCount; i++)
            {
                float angle = i * angleStep * Mathf.Deg2Rad;
                float x = Mathf.Sin(angle) * beltRadius;
                float z = Mathf.Cos(angle) * beltRadius;

                beltOrbs[i].transform.localPosition = new Vector3(x, 0f, z);
            }
        }
    }

    void Update()
    {
        // Beldeki mandalinalar hafif canlılık katması için yavaşça dönebilir
        if (beltContainer != null && mandarinCount > 0)
        {
            beltContainer.Rotate(Vector3.up, 25f * Time.deltaTime);
        }
    }

    public void AddMandarin(int amount = 1)
    {
        if (amount <= 0) return;
        mandarinCount += amount;
        UpdateBeltVisuals();
        Debug.Log($"[Map10] +{amount} Mandalina toplandı! Beldeki Toplam: {mandarinCount}");
    }

    public bool UseMandarin(int amount = 1)
    {
        if (mandarinCount < amount) return false;

        mandarinCount -= amount;
        UpdateBeltVisuals();
        return true;
    }

    public void AddHeavyMandarin(int amount = 1)
    {
        if (amount <= 0) return;
        heavyMandarinCount += amount;
        Debug.Log($"[Map10] +{amount} HEAVY Mandalina alındı! Sağ Tık ile tek atabilirsin. Toplam Heavy: {heavyMandarinCount}");
    }

    public bool UseHeavyMandarin(int amount = 1)
    {
        if (heavyMandarinCount < amount) return false;
        heavyMandarinCount -= amount;
        return true;
    }

    public void DropCargo()
    {
        // Yakında toplanacak bir ağaç varsa drop yapmasın
        if (Map10Tree.IsPlayerNearAnyTree(transform.position, 3.2f))
        {
            return;
        }

        if (mandarinCount <= 0) return;

        mandarinCount--;
        UpdateBeltVisuals();
        Debug.Log($"[Map10] 1 Mandalina yere bırakıldı. Kalan: {mandarinCount}");

        GameObject dropped = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dropped.name = "DroppedMandarin";
        dropped.transform.position = transform.position + transform.forward * 0.7f + Vector3.up * 0.2f;
        dropped.transform.localScale = Vector3.one * 0.25f;

        if (mandarinMaterial != null)
        {
            Renderer rend = dropped.GetComponent<Renderer>();
            if (rend != null) rend.material = mandarinMaterial;
        }

        Rigidbody rb = dropped.AddComponent<Rigidbody>();
        rb.mass = 0.2f;
        rb.AddForce(transform.forward * 2f + Vector3.up * 2f, ForceMode.Impulse);
    }

    private void EnsureHudTextures()
    {
        if (hudBgTex == null)
        {
            hudBgTex = new Texture2D(1, 1);
            hudBgTex.SetPixel(0, 0, new Color(0.08f, 0.06f, 0.1f, 0.86f));
            hudBgTex.Apply();

            hudAccentTex = new Texture2D(1, 1);
            hudAccentTex.SetPixel(0, 0, new Color(1f, 0.52f, 0.08f, 1f));
            hudAccentTex.Apply();

            hudHeavyAccentTex = new Texture2D(1, 1);
            hudHeavyAccentTex.SetPixel(0, 0, new Color(1f, 0.82f, 0.18f, 1f));
            hudHeavyAccentTex.Apply();
        }
    }

    void OnGUI()
    {
        if (!Application.isPlaying || M10Round.Stopped || Map10Finish.IsLevelFinished || M10AudioManager.IsSettingsOpen) return;

        Texture2D cardTex = M10HudStyle.GetChamferedPanel(
            "carry_normal", 286, 32, 10,
            new Color(0.11f, 0.03f, 0.05f, 0.88f),
            new Color(0.05f, 0.02f, 0.03f, 0.94f),
            new Color(0.75f, 0.26f, 0.10f, 0.92f),
            new Color(1f, 0.48f, 0.08f, 1f),
            true, true
        );
        Texture2D heavyCardTex = M10HudStyle.GetChamferedPanel(
            "carry_heavy", 286, 32, 10,
            new Color(0.14f, 0.04f, 0.04f, 0.90f),
            new Color(0.06f, 0.02f, 0.03f, 0.95f),
            new Color(0.92f, 0.42f, 0.12f, 0.95f),
            new Color(1f, 0.78f, 0.16f, 1f),
            true, true
        );

        GUIStyle boxStyle = new GUIStyle(GUI.skin.label);
        boxStyle.fontSize = 12;
        boxStyle.fontStyle = FontStyle.Bold;
        boxStyle.alignment = TextAnchor.MiddleLeft;
        boxStyle.normal.textColor = new Color(1f, 0.92f, 0.86f);

        GUIStyle countStyle = new GUIStyle(boxStyle);
        countStyle.fontSize = 14;
        countStyle.alignment = TextAnchor.MiddleRight;

        float x = 20f;
        float w = 286f;
        float h = 32f;
        float y1 = Screen.height - 92f;
        float y2 = Screen.height - 54f;

        GUI.DrawTexture(new Rect(x, y1, w, h), cardTex);
        GUI.Label(new Rect(x + 14f, y1, 180f, h), "MANDALİNA [SOL TIK]", boxStyle);
        countStyle.normal.textColor = new Color(1f, 0.65f, 0.2f);
        GUI.Label(new Rect(x + 190f, y1, w - 206f, h), mandarinCount.ToString(), countStyle);

        GUI.DrawTexture(new Rect(x, y2, w, h), heavyMandarinCount > 0 ? heavyCardTex : cardTex);
        GUIStyle heavyLbl = new GUIStyle(boxStyle);
        heavyLbl.normal.textColor = heavyMandarinCount > 0 ? new Color(1f, 0.85f, 0.35f) : new Color(0.65f, 0.56f, 0.58f);
        GUI.Label(new Rect(x + 14f, y2, 180f, h), "HEAVY [SAĞ TIK]", heavyLbl);
        countStyle.normal.textColor = heavyMandarinCount > 0 ? new Color(1f, 0.88f, 0.28f) : new Color(0.65f, 0.56f, 0.58f);
        GUI.Label(new Rect(x + 190f, y2, w - 206f, h), heavyMandarinCount.ToString(), countStyle);
    }
}
