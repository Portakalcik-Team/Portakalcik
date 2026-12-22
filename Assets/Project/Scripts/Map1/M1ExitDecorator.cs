using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// HEDİYE KAPISI: Map_1'deki "Exit" küpünü yılbaşı çıkış kapısına çevirir.
// Şeker bastonu direkler, çelenkli kemer, dönen yıldız, altın ışıklı geçit, hediye kutuları.
// Elle bir şey eklemene gerek yok: sadece Map_1 açılınca kendini kurar. Exit objesinin adı ve collider'ı olduğu gibi kalır,
// bu yüzden çıkış kuralı (1 portakal) M1PlayerTrigger'da aynen çalışır.
public class M1ExitDecorator : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoInstall()
    {
        if (SceneManager.GetActiveScene().name != "Map_1") return;      // başka haritalara dokunma
        if (FindFirstObjectByType<M1ExitDecorator>() != null) return;
        new GameObject("ExitDecorator").AddComponent<M1ExitDecorator>();
    }

    static readonly Color Red   = new Color(0.82f, 0.08f, 0.12f);
    static readonly Color White = new Color(0.97f, 0.97f, 1f);
    static readonly Color Green = new Color(0.07f, 0.40f, 0.18f);
    static readonly Color Gold  = new Color(1f, 0.82f, 0.25f);

    IEnumerator Start()
    {
        yield return null;      // harita kurulsun diye bir kare bekle (ağaç süsleyicisi gibi)
        yield return null;

        foreach (var tr in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            string n = tr.name.ToLower();
            if (!n.StartsWith("exit") || tr.GetComponent<Collider>() == null) continue;
            Build(tr);
            break;      // tek çıkış
        }
    }

    void Build(Transform exit)
    {
        // Eski küp görünmesin ama collider kalsın (çıkış ona değince çalışır)
        var mr = exit.GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;

        Vector3 c = exit.position;

        // Zemin yüksekliği: çıkışın altındaki yol parçasının üstü (çıkış küpünün kendisini sayma)
        float ground = c.y - 1f;
        var hits = Physics.RaycastAll(c + Vector3.up * 6f, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var h in hits)
            if (h.collider.transform != exit && !h.collider.transform.IsChildOf(exit)) { ground = h.point.y; break; }

        // Kapının açık tarafı: en yakın yol parçasının yönü (ölçekleri kare ızgaraya yuvarla)
        Vector3 face = Vector3.left;
        float best = 1e9f;
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (!t.name.StartsWith("Path_") || t.name.StartsWith("Path_Exit")) continue;
            Vector3 d = t.position - c; d.y = 0f;
            float m = d.magnitude;
            if (m < 0.5f || m > 4.5f || m >= best) continue;
            best = m;
            face = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? new Vector3(Mathf.Sign(d.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(d.z));
        }

        var root = new GameObject("HediyeKapisi").transform;
        root.position = new Vector3(c.x, ground, c.z);
        Quaternion look = Quaternion.LookRotation(face, Vector3.up);
        root.rotation = look;     // artık root'un +Z'si oyuncuya doğru, +X'i yanlara

        float front = 1.15f;      // küpün önünde dur
        float half = 1.1f;        // direkler arası yarı genişlik
        float H = 2.9f;           // kemer yüksekliği

        // --- Şeker bastonu direkler (kırmızı-beyaz halkalar) ---
        for (int sgn = -1; sgn <= 1; sgn += 2)
        {
            for (int i = 0; i < 10; i++)
            {
                float segH = H / 10f;
                Prim(root, PrimitiveType.Cylinder, "Direk", new Vector3(sgn * half, segH * (i + 0.5f), front),
                     new Vector3(0.30f, segH * 0.5f, 0.30f), Quaternion.identity, i % 2 == 0 ? Red : White);
            }
            // direk başında kar
            Prim(root, PrimitiveType.Sphere, "Kar", new Vector3(sgn * half, H + 0.05f, front), new Vector3(0.42f, 0.30f, 0.42f), Quaternion.identity, White);
        }

        // --- Kemer (üstte yatay şeker bastonu) ---
        int segs = 11;
        float w = half * 2f / segs;
        for (int i = 0; i < segs; i++)
        {
            float x = -half + w * (i + 0.5f);
            Prim(root, PrimitiveType.Cylinder, "Kemer", new Vector3(x, H + 0.05f, front),
                 new Vector3(0.28f, w * 0.5f, 0.28f), Quaternion.Euler(0f, 0f, 90f), i % 2 == 0 ? Red : White);
        }

        // --- Geçidin ışıklı yüzü (altın parıltı) ---
        var glow = Prim(root, PrimitiveType.Cube, "Isik", new Vector3(0f, H * 0.48f, 1.02f),
                        new Vector3(half * 2f - 0.3f, H - 0.3f, 0.05f), Quaternion.identity, new Color(1f, 0.85f, 0.45f));
        Emit(glow, new Color(1f, 0.72f, 0.25f), 2.2f);

        // --- Çelenk: kemerin ortasında yeşil top halkası + kırmızı fiyonk ---
        Vector3 wc = new Vector3(0f, H - 0.55f, front + 0.12f);
        int leaves = 16;
        for (int i = 0; i < leaves; i++)
        {
            float a = i * Mathf.PI * 2f / leaves;
            Prim(root, PrimitiveType.Sphere, "Celenk", wc + new Vector3(Mathf.Cos(a) * 0.42f, Mathf.Sin(a) * 0.42f, 0f),
                 Vector3.one * 0.20f, Quaternion.identity, Green);
            if (i % 3 == 0)
                Prim(root, PrimitiveType.Sphere, "Meyve", wc + new Vector3(Mathf.Cos(a) * 0.42f, Mathf.Sin(a) * 0.42f, 0.12f),
                     Vector3.one * 0.12f, Quaternion.identity, new Color(1f, 0.5f, 0.1f));    // portakal rengi
        }
        Prim(root, PrimitiveType.Cube, "Fiyonk", wc + new Vector3(-0.14f, -0.42f, 0.1f), new Vector3(0.24f, 0.12f, 0.05f), Quaternion.Euler(0, 0, 25f), Red);
        Prim(root, PrimitiveType.Cube, "Fiyonk", wc + new Vector3(0.14f, -0.42f, 0.1f), new Vector3(0.24f, 0.12f, 0.05f), Quaternion.Euler(0, 0, -25f), Red);

        // --- Altın toplar: direklerin yanında ve kemer boyunca ---
        for (int i = 0; i < 5; i++)
        {
            float x = Mathf.Lerp(-half + 0.3f, half - 0.3f, i / 4f);
            if (Mathf.Abs(x) < 0.6f) continue;      // çelenkin olduğu yer boş kalsın
            var b = Prim(root, PrimitiveType.Sphere, "Top", new Vector3(x, H - 0.28f, front + 0.2f), Vector3.one * 0.16f, Quaternion.identity, Gold);
            Emit(b, Gold, 0.6f);
        }

        // --- Dönen yıldız ---
        var star = new GameObject("Yildiz").transform;
        star.SetParent(root, false);
        star.localPosition = new Vector3(0f, H + 0.75f, front);
        var s1 = Prim(star, PrimitiveType.Cube, "Y1", Vector3.zero, new Vector3(0.55f, 0.55f, 0.12f), Quaternion.Euler(0, 0, 0), Gold);
        var s2 = Prim(star, PrimitiveType.Cube, "Y2", Vector3.zero, new Vector3(0.55f, 0.55f, 0.12f), Quaternion.Euler(0, 0, 45f), Gold);
        Emit(s1, Gold, 1.8f); Emit(s2, Gold, 1.8f);
        star.gameObject.AddComponent<M1ExitSpin>();

        // --- Hediye kutuları (direklerin dibinde) ---
        Gift(root, new Vector3(-half - 0.55f, 0f, front + 0.2f), 0.55f, Red, Gold);
        Gift(root, new Vector3(-half - 0.45f, 0f, front + 0.85f), 0.40f, new Color(0.15f, 0.45f, 0.85f), White);
        Gift(root, new Vector3(half + 0.55f, 0f, front + 0.2f), 0.50f, Green, Red);
        Gift(root, new Vector3(half + 0.40f, 0f, front + 0.8f), 0.38f, Gold, Red);

        // --- Sıcak altın ışık: çıkışı uzaktan belli eder ---
        var lightGo = new GameObject("CikisIsigi");
        lightGo.transform.SetParent(root, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.6f, front + 1.0f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.78f, 0.4f);
        light.range = 9f;
        light.intensity = 3f;
        lightGo.AddComponent<M1ExitPulse>().light = light;
    }

    // Hediye kutusu: kutu + iki şerit + tepede fiyonk
    void Gift(Transform parent, Vector3 pos, float size, Color box, Color ribbon)
    {
        Prim(parent, PrimitiveType.Cube, "Hediye", pos + Vector3.up * size * 0.5f, Vector3.one * size, Quaternion.Euler(0, Random.Range(-20f, 20f), 0), box);
        Prim(parent, PrimitiveType.Cube, "Serit", pos + Vector3.up * size * 0.5f, new Vector3(size * 0.18f, size * 1.02f, size * 1.02f), Quaternion.identity, ribbon);
        Prim(parent, PrimitiveType.Cube, "Serit", pos + Vector3.up * size * 0.5f, new Vector3(size * 1.02f, size * 1.02f, size * 0.18f), Quaternion.identity, ribbon);
        Prim(parent, PrimitiveType.Sphere, "Fiyonk", pos + Vector3.up * (size + 0.04f), new Vector3(size * 0.3f, size * 0.18f, size * 0.3f), Quaternion.identity, ribbon);
    }

    // Parça oluştur: çarpışması YOK (oyuncu/meyve kapının içinden çıkışa ulaşabilsin)
    GameObject Prim(Transform parent, PrimitiveType type, string nm, Vector3 localPos, Vector3 scale, Quaternion rot, Color color)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = nm;
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        var t = go.transform;
        t.SetParent(parent, false);
        t.localPosition = localPos;
        t.localRotation = rot;
        t.localScale = scale;
        go.GetComponent<Renderer>().material.color = color;
        return go;
    }

    void Emit(GameObject go, Color color, float strength)
    {
        var m = go.GetComponent<Renderer>().material;
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", color * strength);
    }
}

// Yıldız yavaşça kendi etrafında döner ve hafifçe sallanır
public class M1ExitSpin : MonoBehaviour
{
    Vector3 start;
    void Start() { start = transform.localPosition; }
    void Update()
    {
        transform.Rotate(0f, 70f * Time.deltaTime, 0f, Space.Self);
        transform.localPosition = start + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.06f;
    }
}

// Işık nazikçe parlayıp söner
public class M1ExitPulse : MonoBehaviour
{
    public Light light;
    void Update()
    {
        if (light != null) light.intensity = 3f + Mathf.Sin(Time.time * 2.5f) * 0.8f;
    }
}
