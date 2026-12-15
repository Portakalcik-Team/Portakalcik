using UnityEngine;

// PLAYER'a ekle (M1PlayerTrigger ile aynı objede). 3. şahıs kamerada (V tuşu) görünen basit insan figürü:
// vücut, kafa, saç, gözler, kollar, bacaklar. Sağ elinde SEÇİLİ MEYVE durur (1 / 2 / 3 tuşuyla değişir, bitince kaybolur).
// Yürürken kol ve bacaklar sallanır, fırlatırken sağ kol savrulur. Model, kodla ilkel şekillerden kurulur: ayrıca model gerekmez.
public class M1PlayerBody : MonoBehaviour
{
    [SerializeField] private Color shirtColor = new Color(1f, 0.45f, 0.7f);   // pembe tişört
    [SerializeField] private Color pantsColor = new Color(0.2f, 0.25f, 0.5f);
    [SerializeField] private Color skinColor = new Color(1f, 0.8f, 0.65f);
    [SerializeField] private Color hairColor = new Color(0.25f, 0.15f, 0.1f);
    [SerializeField] private float turnSpeed = 12f;   // bakılan yöne dönme hızı

    // meyve renkleri M1PlayerThrow ile aynı: mandalina, portakal, limon
    static readonly Color[] FruitColors =
    {
        new Color(1f, 0.65f, 0.1f),
        new Color(1f, 0.4f, 0f),
        new Color(1f, 0.92f, 0.1f)
    };

    const float ThrowTime = 0.25f;
    const float HoldAngle = -70f;      // sağ kol öne kalkık: elde meyve görünür

    Transform root, armL, armR, legL, legR, fruit;
    Material fruitMat;
    M1PlayerTrigger inv;
    Rigidbody rb;
    Collider col;
    float phase, throwTimer;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        inv = GetComponent<M1PlayerTrigger>();

        // Player'ın kendi kapsülü (varsa) görünmesin: yerine insan figürü gelir
        var mr = GetComponent<Renderer>();
        if (mr != null) mr.enabled = false;

        Build();
    }

    // M1PlayerThrow fırlatınca çağırır
    public void Threw()
    {
        throwTimer = ThrowTime;
    }

    // Boyu 1.8 birim olan figür: ayak y=0, kafa tepesi y=1.8
    void Build()
    {
        // Player'ın çocuğu DEĞİL: Player'ın ölçeği figürü bozmasın. LateUpdate peşinden gider
        root = new GameObject("PlayerBody").transform;

        Part(PrimitiveType.Cube, root, new Vector3(0f, 1.15f, 0f), new Vector3(0.5f, 0.7f, 0.28f), shirtColor);    // gövde
        Part(PrimitiveType.Sphere, root, new Vector3(0f, 1.65f, 0f), new Vector3(0.3f, 0.3f, 0.3f), skinColor);    // kafa
        Part(PrimitiveType.Sphere, root, new Vector3(0f, 1.73f, -0.01f), new Vector3(0.32f, 0.2f, 0.32f), hairColor); // saç
        Part(PrimitiveType.Sphere, root, new Vector3(-0.07f, 1.67f, 0.13f), new Vector3(0.05f, 0.05f, 0.05f), Color.black); // gözler (yüz öne bakar)
        Part(PrimitiveType.Sphere, root, new Vector3(0.07f, 1.67f, 0.13f), new Vector3(0.05f, 0.05f, 0.05f), Color.black);

        armL = Pivot("ArmL", root, new Vector3(-0.33f, 1.45f, 0f));
        Part(PrimitiveType.Capsule, armL, new Vector3(0f, -0.28f, 0f), new Vector3(0.14f, 0.3f, 0.14f), shirtColor);
        Part(PrimitiveType.Sphere, armL, new Vector3(0f, -0.6f, 0f), new Vector3(0.13f, 0.13f, 0.13f), skinColor);

        armR = Pivot("ArmR", root, new Vector3(0.33f, 1.45f, 0f));
        Part(PrimitiveType.Capsule, armR, new Vector3(0f, -0.28f, 0f), new Vector3(0.14f, 0.3f, 0.14f), shirtColor);
        Part(PrimitiveType.Sphere, armR, new Vector3(0f, -0.6f, 0f), new Vector3(0.13f, 0.13f, 0.13f), skinColor);
        fruit = Part(PrimitiveType.Sphere, armR, new Vector3(0f, -0.68f, 0.02f), new Vector3(0.24f, 0.24f, 0.24f), FruitColors[0]);   // elde meyve
        fruitMat = fruit.GetComponent<Renderer>().material;

        legL = Pivot("LegL", root, new Vector3(-0.13f, 0.8f, 0f));
        Part(PrimitiveType.Capsule, legL, new Vector3(0f, -0.4f, 0f), new Vector3(0.17f, 0.4f, 0.17f), pantsColor);
        legR = Pivot("LegR", root, new Vector3(0.13f, 0.8f, 0f));
        Part(PrimitiveType.Capsule, legR, new Vector3(0f, -0.4f, 0f), new Vector3(0.17f, 0.4f, 0.17f), pantsColor);

        root.gameObject.SetActive(false);   // 1. şahısta görünmez
    }

    Transform Pivot(string pivotName, Transform parent, Vector3 localPos)
    {
        var t = new GameObject(pivotName).transform;
        t.SetParent(parent, false);
        t.localPosition = localPos;
        return t;
    }

    Transform Part(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Color color)
    {
        var g = GameObject.CreatePrimitive(type);
        var pc = g.GetComponent<Collider>();
        if (pc != null) Destroy(pc);                // çarpışma yapmasın: kamera ve yürüyüş bozulmasın
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = localScale;
        g.GetComponent<Renderer>().material.color = color;
        return g.transform;
    }

    void LateUpdate()
    {
        bool show = M1FirstPersonCamera.ThirdPerson;
        if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
        if (!show) return;

        // Player'ın collider'ına göre boy ve ayak yüksekliği
        float bottom = col != null ? col.bounds.min.y : transform.position.y - 1f;
        float height = col != null ? col.bounds.size.y : 2f;
        root.localScale = Vector3.one * (height / 1.8f);
        root.position = new Vector3(transform.position.x, bottom, transform.position.z);

        // kameranın baktığı yöne dön
        Quaternion target = Quaternion.Euler(0f, M1FirstPersonCamera.Yaw, 0f);
        root.rotation = Quaternion.Slerp(root.rotation, target, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));

        // yürüme hızı: yatay hız
        float speed = 0f;
        if (rb != null && !M1PlayerTrigger.Stopped)
        {
            Vector3 v = rb.linearVelocity;
            v.y = 0f;
            speed = v.magnitude;
        }
        phase += speed * 2f * Time.deltaTime;
        float amp = Mathf.Clamp01(speed / 5f);
        float swing = Mathf.Sin(phase);

        legL.localRotation = Quaternion.Euler(swing * 40f * amp, 0f, 0f);
        legR.localRotation = Quaternion.Euler(-swing * 40f * amp, 0f, 0f);
        armL.localRotation = Quaternion.Euler(-swing * 35f * amp, 0f, 0f);

        // sağ kol: öne kalkık, fırlatırken ileri savrulur
        float armAngle = HoldAngle + swing * 6f * amp;
        if (throwTimer > 0f)
        {
            throwTimer -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(throwTimer / ThrowTime);
            armAngle -= Mathf.Sin(t * Mathf.PI) * 50f;
        }
        armR.localRotation = Quaternion.Euler(armAngle, 0f, 0f);

        // elde seçili meyve: yoksa (sayısı 0) görünmez
        if (inv != null)
        {
            int type = Mathf.Clamp(inv.selectedFruit, 0, 2);
            fruit.gameObject.SetActive(inv.GetFruit(type) > 0);
            fruitMat.color = FruitColors[type];
        }
    }

    void OnDestroy()
    {
        if (root != null) Destroy(root.gameObject);
    }
}
