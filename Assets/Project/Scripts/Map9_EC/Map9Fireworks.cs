using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Seviye 9: kazanınca ekranda havai fişek — zaman durmuşken de uçar (Hafta 10)
// Neden Canvas'ta? Birinci şahısta labirent duvarları dünyadaki parçacıkları kapatır;
// ekrana çizilen kıvılcımları hiçbir duvar kapatamaz.
public class Map9Fireworks : MonoBehaviour
{
    [SerializeField] private Sprite sparkSprite;      // yuvarlak nokta
    [SerializeField] private AudioClip[] popSounds;   // patlama sesleri — her seferinde rastgele biri

    [SerializeField] private float rocketsPerSecond = 1.5f;
    [SerializeField] private int sparksPerRocket = 40;
    [SerializeField] private float sparkSpeed = 420f;   // piksel/sn (1920x1080 ölçeğinde)
    [SerializeField] private float gravity = 300f;
    [SerializeField] private float sparkLife = 1.4f;

    // portakal turuncusu önde, sonra şenlik renkleri
    private static readonly Color[] Colors =
    {
        new Color32(0xFF, 0x8C, 0x1A, 255), new Color32(0xFF, 0xD2, 0x3F, 255), new Color32(0xFF, 0x4D, 0x4D, 255),
        new Color32(0xFF, 0x6F, 0xD8, 255), new Color32(0x5C, 0xFF, 0x7A, 255), new Color32(0x4D, 0xC3, 0xFF, 255),
        Color.white
    };

    // ekrandaki her nokta: bir roket ya da patlamadan çıkan bir kıvılcım
    private class Spark
    {
        public RectTransform rt;
        public Image img;
        public Vector2 velocity;
        public float age;
        public float life;
        public bool rocket;   // true: yukarı çıkıyor, tepede patlayacak
        public Color color;
    }

    private readonly List<Spark> sparks = new List<Spark>();
    private RectTransform layer;   // bu obje: tüm ekranı kaplar, kartın arkasında durur
    private AudioSource speaker;   // kendi hoparlörü — fanfarın perdesini bozmasın
    private float timer;

    void Awake()
    {
        layer = (RectTransform)transform;
        speaker = GetComponent<AudioSource>();
    }

    void OnEnable()
    {
        timer = 0f;   // panel açılır açılmaz ilk roket
    }

    void Update()
    {
        // Round zamanı durdurdu (timeScale 0): gerçek saati kullan
        float dt = Time.unscaledDeltaTime;

        timer -= dt;
        if (timer <= 0f)
        {
            LaunchRocket();
            timer = Random.Range(0.6f, 1.4f) / rocketsPerSecond;
        }

        // sondan başa: silinen nokta sıradakini atlatmasın
        for (int i = sparks.Count - 1; i >= 0; i--)
        {
            Spark s = sparks[i];
            s.age += dt;
            s.velocity.y -= gravity * dt;
            s.rt.anchoredPosition += s.velocity * dt;

            if (s.rocket)
            {
                // tepeye vardı (artık yükselmiyor): patla
                if (s.velocity.y <= 0f)
                {
                    Explode(s.rt.anchoredPosition, s.color);
                    Remove(i);
                }
                continue;
            }

            // kıvılcım: solar ve küçülür, ömrü bitince silinir
            float k = 1f - s.age / s.life;
            if (k <= 0f) { Remove(i); continue; }
            Color c = s.color;
            c.a = k;
            s.img.color = c;
            s.rt.localScale = Vector3.one * (0.4f + 0.6f * k);
        }
    }

    void OnDisable()
    {
        // panel kapanırsa ekranda yarım fişek kalmasın
        for (int i = sparks.Count - 1; i >= 0; i--) Remove(i);
    }

    // alttan yukarı bir roket: tepesi ekranın üst yarısında bir yer
    void LaunchRocket()
    {
        Rect r = layer.rect;
        Vector2 start = new Vector2(Random.Range(-0.42f, 0.42f) * r.width, -r.height * 0.5f);
        float peakY = Random.Range(0.05f, 0.38f) * r.height;
        float rise = peakY - start.y;
        // v² = 2·g·h → tam tepede durur
        Vector2 velocity = new Vector2(Random.Range(-40f, 40f), Mathf.Sqrt(2f * gravity * rise));

        Color color = Colors[Random.Range(0, Colors.Length)];
        Spark rocket = Make(start, velocity, 99f, 10f, color);
        rocket.rocket = true;
    }

    // tepede: her yöne kıvılcım + bir patlama sesi
    void Explode(Vector2 at, Color color)
    {
        for (int i = 0; i < sparksPerRocket; i++)
        {
            float angle = (i + Random.value * 0.5f) / sparksPerRocket * Mathf.PI * 2f;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float speed = sparkSpeed * Random.Range(0.55f, 1f);
            // bazen ikinci bir renk karışsın
            Color c = Random.value < 0.25f ? Colors[Random.Range(0, Colors.Length)] : color;
            Make(at, dir * speed, sparkLife * Random.Range(0.7f, 1.1f), 14f, c);
        }

        if (speaker != null && popSounds.Length > 0)
        {
            speaker.pitch = Random.Range(0.9f, 1.1f);   // aynı patlama iki kez aynı duyulmasın
            speaker.PlayOneShot(popSounds[Random.Range(0, popSounds.Length)], 0.7f);
        }
    }

    Spark Make(Vector2 position, Vector2 velocity, float life, float size, Color color)
    {
        GameObject go = new GameObject("Spark", typeof(RectTransform), typeof(Image));
        go.layer = layer.gameObject.layer;
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(layer, false);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = position;

        Image img = go.GetComponent<Image>();
        img.sprite = sparkSprite;
        img.color = color;
        img.raycastTarget = false;   // "Tamam" tıklamasını engellemesin

        Spark s = new Spark { rt = rt, img = img, velocity = velocity, life = life, color = color };
        sparks.Add(s);
        return s;
    }

    void Remove(int i)
    {
        if (sparks[i].rt != null) Destroy(sparks[i].rt.gameObject);
        sparks.RemoveAt(i);
    }
}
