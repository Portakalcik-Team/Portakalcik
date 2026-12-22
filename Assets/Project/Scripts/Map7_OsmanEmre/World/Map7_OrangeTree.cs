using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Tasarım dökümanı 2.1 / 2.2: ağaçtan E'ye BASILI TUTARAK portakal toplanır; portakallar tek tek düşer.
// Verim ağaca göre değişir (Map7_LevelSetup korunan/serbest ağaç kuralıyla hesaplar). Boşalan ağaç boş kalır.
public class Map7_OrangeTree : MonoBehaviour
{
    private const float Range = 3.4f;       // oyuncu ağaca bu kadar yakınsa toplayabilir (m)
    private const float Interval = 0.35f;   // iki portakal arası (sn)

    public int Total { get; private set; }
    public int Left { get; private set; }

    private readonly List<Transform> fruits = new List<Transform>();
    private Transform player;
    private float timer;
    private bool inRange;

    public void Setup(int yield)
    {
        Total = yield;
        Left = yield;

        // Ağacın görsel meyveleri: toplandıkça azalsın
        Transform group = transform.Find("Visual/Crown/Fruits");
        if (group != null)
            foreach (Transform f in group)
                if (f.name != "FruitTemplate" && f.gameObject.activeSelf) fruits.Add(f);
        UpdateVisual();
    }

    void Update()
    {
        if (!Map7_Level.IsRunning) { inRange = false; return; }

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            player = p.transform;
        }

        Vector3 d = player.position - transform.position;
        d.y = 0f;
        inRange = d.magnitude <= Range;

        if (!inRange || Left <= 0 || Keyboard.current == null || !Keyboard.current.eKey.isPressed)
        {
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;
        if (timer >= Interval)
        {
            timer = 0f;
            TakeOne();
        }
    }

    void TakeOne()
    {
        Left--;
        Map7_Session.AddOranges(1);
        Map7_AudioManager.PlayPickup(false);
        Map7_AudioManager.CelebrateFruit(transform.position + Vector3.up * 2f, 1, false, Map7_ThrownFruit.FruitColor(Map7_FruitType.Portakal));
        UpdateVisual();

        Map7_Level level = Map7_Level.Current;
        if (level != null) level.OrangeHarvested(Left <= 0);
    }

    // Kalan orana göre görünen meyve sayısı
    void UpdateVisual()
    {
        if (fruits.Count == 0 || Total <= 0) return;
        int visible = Mathf.CeilToInt(fruits.Count * (Left / (float)Total));
        for (int i = 0; i < fruits.Count; i++)
            if (fruits[i] != null) fruits[i].gameObject.SetActive(i < visible);
    }

    void OnGUI()
    {
        if (!inRange || Time.timeScale == 0f || !Map7_Level.IsRunning) return;

        string text = Left <= 0
            ? "Bu ağaç boş."
            : "[E] BASILI TUT: portakal topla  (" + Left + " kaldı)";

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 22;
        style.fontStyle = FontStyle.Bold;
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = Left <= 0 ? new Color(1f, 1f, 1f, 0.7f) : new Color(1f, 0.6f, 0.15f);
        GUI.Label(new Rect(0, Screen.height * 0.62f, Screen.width, 36), text, style);
    }
}
