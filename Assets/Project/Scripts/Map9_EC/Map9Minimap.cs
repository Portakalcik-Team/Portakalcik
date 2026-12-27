using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// Seviye 9: M tuşuyla açılan yuvarlak mini harita (döküman 2.5)
//   yalnızca gezdiğin yerler görünür, gerisi karanlık (fog of war)
//   harita oyuncuyla döner: baktığın yön hep yukarı
//   çıkışın yönü dairenin kenarında yeşil bir işaret
// Harita bir kez, oyun başında fizikten çıkarılır: her 0.5 m'de "burada duvar var mı?"
public class Map9Minimap : MonoBehaviour
{
    [SerializeField] private GameObject panel;           // açılıp kapanan daire
    [SerializeField] private RectTransform circle;       // maske
    [SerializeField] private RawImage mapImage;
    [SerializeField] private RectTransform exitMarker;
    [SerializeField] private Transform player;
    [SerializeField] private Transform exit;
    [SerializeField] private float halfSize = 50.7f;     // harita 101.4 m: merkezden kenara
    [SerializeField] private float metersPerPixel = 0.5f;
    [SerializeField] private float viewRadius = 25f;     // dairenin merkezden kenarına kaç metre
    [SerializeField] private float revealRadius = 7f;    // etrafında ne kadarını görüp haritaya işlersin
    [SerializeField] private Color hidden = new Color(0f, 0f, 0f, 0.85f);
    [SerializeField] private Color floor = new Color32(0xE8, 0xDC, 0xB8, 235);
    [SerializeField] private Color wall = new Color32(0x3A, 0x33, 0x2C, 255);
    [SerializeField] private Color exitColor = new Color32(0x3C, 0xD0, 0x5A, 255);

    private Texture2D texture;
    private Color32[] pixels;
    private bool[] isWall;
    private bool[] seen;
    private int size;
    private float nextReveal;

    void Start()
    {
        BuildMap();
        panel.SetActive(false);   // M ile açılır
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame && Time.timeScale > 0f)
            panel.SetActive(!panel.activeSelf);

        // gezdiğin yerler kapalıyken de işlenir
        if (Time.time >= nextReveal)
        {
            nextReveal = Time.time + 0.2f;
            Reveal();
        }
        if (panel.activeSelf) Place();
    }

    // her piksel: 0.5 m'lik bir kare — içinde duran, katı (tetikleyici değil, hareketsiz) bir şey var mı?
    private void BuildMap()
    {
        size = Mathf.CeilToInt(halfSize * 2f / metersPerPixel);
        texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        pixels = new Color32[size * size];
        isWall = new bool[size * size];
        seen = new bool[size * size];
        Vector3 half = new Vector3(metersPerPixel * 0.4f, 1f, metersPerPixel * 0.4f);
        Collider[] found = new Collider[8];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector3 center = PixelToWorld(x, y) + Vector3.up * 1.5f;
                int n = Physics.OverlapBoxNonAlloc(center, half, found, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                bool solid = false;
                for (int i = 0; i < n; i++)
                    if (found[i].attachedRigidbody == null) solid = true;   // oyuncu, portakal sayılmaz
                isWall[y * size + x] = solid;
                pixels[y * size + x] = hidden;
            }
        texture.SetPixels32(pixels);
        texture.Apply();
        mapImage.texture = texture;
        float pxPerMeter = circle.rect.width * 0.5f / viewRadius;
        mapImage.rectTransform.sizeDelta = Vector2.one * (halfSize * 2f * pxPerMeter);
    }

    private Vector3 PixelToWorld(int x, int y)
    {
        return new Vector3(-halfSize + (x + 0.5f) * metersPerPixel, 0f, -halfSize + (y + 0.5f) * metersPerPixel);
    }

    // oyuncunun etrafını haritaya işle
    private void Reveal()
    {
        if (player == null) return;
        Vector3 p = player.position;
        int cx = Mathf.FloorToInt((p.x + halfSize) / metersPerPixel);
        int cy = Mathf.FloorToInt((p.z + halfSize) / metersPerPixel);
        int r = Mathf.CeilToInt(revealRadius / metersPerPixel);
        bool changed = false;
        for (int y = Mathf.Max(0, cy - r); y <= Mathf.Min(size - 1, cy + r); y++)
            for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(size - 1, cx + r); x++)
            {
                int i = y * size + x;
                if (seen[i] || (x - cx) * (x - cx) + (y - cy) * (y - cy) > r * r) continue;
                seen[i] = true;
                pixels[i] = isWall[i] ? wall : floor;
                if (exit != null && Vector3.Distance(PixelToWorld(x, y), new Vector3(exit.position.x, 0f, exit.position.z)) < 1.6f)
                    pixels[i] = exitColor;
                changed = true;
            }
        if (!changed) return;
        texture.SetPixels32(pixels);
        texture.Apply();
    }

    // harita oyuncunun altında kayar ve döner: baktığın yön yukarı
    private void Place()
    {
        Vector3 p = player.position;
        RectTransform rt = mapImage.rectTransform;
        rt.pivot = new Vector2((p.x + halfSize) / (halfSize * 2f), (p.z + halfSize) / (halfSize * 2f));
        rt.anchoredPosition = Vector2.zero;
        float yaw = player.eulerAngles.y;
        rt.localEulerAngles = new Vector3(0f, 0f, yaw);

        // çıkış işareti: dairenin kenarında, çıkışın oyuncuya göre açısında (saat yönünde, yukarı = ileri)
        if (exit == null || exitMarker == null) return;
        Vector3 to = exit.position - p;
        to.y = 0f;
        float angle = Vector3.SignedAngle(player.forward, to, Vector3.up) * Mathf.Deg2Rad;
        float edge = circle.rect.width * 0.5f - 14f;
        exitMarker.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * edge;
    }
}
