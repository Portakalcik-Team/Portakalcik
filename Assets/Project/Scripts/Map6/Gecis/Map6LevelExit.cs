using UnityEngine;

// Map6'e özel. Kurulum: Tools → Map6 → Çıkışı Kur (sahneye "Map6_Cikis" nesnesini koyar, tekrar çalıştırılabilir).
/// <summary>
/// Map6'in çıkışı: oyuncu bu tetikleyiciye girince Map6LevelFlow.ExitReached() çağrılır ve düşüşle sonraki haritaya geçilir.
/// Üstünde dönen turuncu bir halka ve ışık sütunu vardır (görünüş oyun başlayınca kodla kurulur).
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class Map6LevelExit : MonoBehaviour
{
    [SerializeField] private float spinSpeed = 90f;

    private Transform ring;

    void Reset()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(2.5f, 3f, 2.5f);
        box.center = new Vector3(0f, 1.5f, 0f);
    }

    void Start()
    {
        GetComponent<BoxCollider>().isTrigger = true;
        BuildLook();
    }

    void Update()
    {
        if (ring != null) ring.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }

    void OnTriggerEnter(Collider other)
    {
        Map6LevelFlow flow = Map6LevelFlow.Current;
        if (flow != null && flow.IsPlayer(other)) Map6LevelFlow.ExitReached();
    }

    void OnTriggerStay(Collider other)
    {
        OnTriggerEnter(other);   // oyuncu tetikleyicinin içinde doğduysa ya da akış o an hazır değildiyse
    }

    private void BuildLook()
    {
        ring = new GameObject("Halka").transform;
        ring.SetParent(transform, false);
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI * 2f / 12f;
            Part(PrimitiveType.Cube, ring, new Vector3(Mathf.Cos(a) * 1.1f, 0.05f, Mathf.Sin(a) * 1.1f),
                 new Vector3(0.35f, 0.08f, 0.2f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), new Color(1f, 0.55f, 0.1f), 2.5f);
        }
        Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.02f, 0f), new Vector3(1.9f, 0.01f, 1.9f), Quaternion.identity, Color.black, 0f);
        Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 1.5f, 0f), new Vector3(1.6f, 1.5f, 1.6f), Quaternion.identity,
             new Color(1f, 0.6f, 0.15f, 0.18f), 1.5f, true);
    }

    private static void Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Quaternion rot, Color color,
                             float glow, bool transparent = false)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        Renderer r = go.GetComponent<Renderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Material m = Map6FallingHuman.MakeMaterial(color);
        if (glow > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(color.r, color.g, color.b) * glow);
        }
        if (transparent && m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        r.material = m;
    }
}
