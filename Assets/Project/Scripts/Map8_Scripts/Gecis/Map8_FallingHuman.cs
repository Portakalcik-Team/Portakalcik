using UnityEngine;

// Map8'e özel kopya (Map4'ün M4FallingHuman'ından). Harita geçişinde düşen karakter; Map8_FallFx kullanır.
/// <summary>
/// Harita geçişinde düşen karakter. Her harita kendi karakterini kullanır:
/// Map8_FallFx'e verilen görünüş (sahnedeki görünüş ya da bir prefab) kopyalanır,
/// scriptleri ve fiziği sökülür, sadece görünüşü kalır.
///   Humanoid modelde kollar ve bacaklar kemiklerden çırpınır.
///   Diğer modellerde gövde bütün olarak sallanır ve iner.
///   Karakter atanmamışsa ilkel şekillerden (küre, kapsül) basit bir insan kurulur.
/// Kök nesne gövdenin ortasındadır, ayaklar CenterHeight kadar aşağıdadır.
/// </summary>
public class Map8_FallingHuman : MonoBehaviour
{
    public enum Pose { Stand, Flail, Land }

    public Pose pose = Pose.Stand;
    [Range(0f, 1f)] public float tilt;          // 0 = dik, 1 = sırtüstü yatay (yüzü yukarıdaki kameraya bakar)
    [Range(0f, 1f)] public float squash;        // yere inişte basılma

    public float CenterHeight { get; private set; } = 0.95f;   // gövde ortası ile ayak arası (m)

    private Transform body;
    private Transform leftArm, rightArm, leftLeg, rightLeg;    // ilkel insan ya da humanoid kemikleri
    private Quaternion leftArmRest, rightArmRest, leftLegRest, rightLegRest;
    private Transform leftArmEnd, rightArmEnd, leftLegEnd, rightLegEnd;   // humanoid: dirsek ve diz (uzvun yönü için)
    private bool boneRig;                                       // humanoid kemikler mi (true) ilkel uzuvlar mı
    private float time;

    private static Shader litShader;

    public static Map8_FallingHuman Create(Vector3 feet, float yaw, GameObject model)
    {
        GameObject root = new GameObject("Map8_FallingHuman");
        root.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
        Map8_FallingHuman human = root.AddComponent<Map8_FallingHuman>();
        human.body = new GameObject("Body").transform;
        human.body.SetParent(root.transform, false);

        if (model == null || !human.BuildFrom(model, yaw)) human.BuildPrimitive();
        root.transform.position = feet + Vector3.up * human.CenterHeight;
        return human;
    }

    // ---------- Haritanın kendi karakteri ----------

    private bool BuildFrom(GameObject model, float yaw)
    {
        bool inScene = model.scene.IsValid();

        // kopya kapalı bir kabın içinde doğar: içindeki scriptlerin Awake'i hiç çalışmadan sökülür
        GameObject holder = new GameObject("holder");
        holder.SetActive(false);
        GameObject copy = Instantiate(model, holder.transform);
        copy.name = model.name + " (düşen)";
        copy.SetActive(true);
        StripBehaviour(copy);
        Destroy(holder);

        // sahnedeki görünüş oyuncunun yönüne göre, prefab ise kendi yönüyle yerleşir
        copy.transform.SetParent(body, false);
        copy.transform.localPosition = Vector3.zero;
        copy.transform.localRotation = inScene ? Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f)) * model.transform.rotation
                                               : model.transform.localRotation;
        copy.transform.localScale = inScene ? model.transform.lossyScale : model.transform.localScale;

        Renderer[] renderers = copy.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            Destroy(copy);
            return false;
        }

        // pivotu görünüşün ortasına al: eğilme ve dönme gövdenin ortasından olsun
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        copy.transform.position -= bounds.center - body.position;
        CenterHeight = Mathf.Max(0.1f, bounds.extents.y);

        // görünüşün kökünde başka (humanoid olmayan) bir Animator olabilir: insan iskeletini ayrıca ara
        Animator human = null;
        foreach (Animator a in copy.GetComponentsInChildren<Animator>())
            if (human == null && a.isHuman && a.avatar != null) human = a;
        if (human != null)
        {
            leftArm = human.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightArm = human.GetBoneTransform(HumanBodyBones.RightUpperArm);
            leftLeg = human.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            rightLeg = human.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            leftArmEnd = human.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            rightArmEnd = human.GetBoneTransform(HumanBodyBones.RightLowerArm);
            leftLegEnd = human.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            rightLegEnd = human.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            boneRig = leftArm != null && rightArm != null && leftLeg != null && rightLeg != null
                      && leftArmEnd != null && rightArmEnd != null && leftLegEnd != null && rightLegEnd != null;
            if (boneRig)
            {
                leftArmRest = leftArm.localRotation;
                rightArmRest = rightArm.localRotation;
                leftLegRest = leftLeg.localRotation;
                rightLegRest = rightLeg.localRotation;
            }
        }
        foreach (Animator a in copy.GetComponentsInChildren<Animator>()) a.enabled = false;   // yürüme vb. klipler düşüşü bozmasın; pozu biz veririz
        return true;
    }

    // Kopyada sadece görünüş kalsın: scriptler, fizik, ses ve kameralar sökülür.
    // Kopya henüz aktif olmadığı için hemen (DestroyImmediate) silinir; sonradan eklenenler önce silinir ki
    // birbirine bağlı bileşenler (RequireComponent) hata vermesin.
    private static void StripBehaviour(GameObject copy)
    {
        foreach (Transform t in copy.GetComponentsInChildren<Transform>(true))
        {
            Component[] components = t.GetComponents<Component>();
            for (int i = components.Length - 1; i >= 0; i--)
            {
                Component c = components[i];
                if (c is Behaviour && !(c is Animator)) DestroyImmediate(c);   // scriptler, kamera, ses, ışık, NavMeshAgent...
            }
        }
        foreach (Joint j in copy.GetComponentsInChildren<Joint>(true)) DestroyImmediate(j);
        foreach (Collider c in copy.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
        foreach (Rigidbody rb in copy.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(rb);
        foreach (Renderer r in copy.GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = true;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;   // birinci şahısta "sadece gölge" yapılmış olabilir
        }
    }

    // ---------- Yedek: ilkel şekillerden insan ----------

    private void BuildPrimitive()
    {
        Color skin = new Color(1f, 0.8f, 0.62f);
        Color shirt = new Color(1f, 0.55f, 0.1f);
        Color pants = new Color(0.2f, 0.3f, 0.6f);
        Color dark = new Color(0.1f, 0.1f, 0.1f);

        Part(PrimitiveType.Capsule, body, new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.38f, 0.32f), shirt);   // gövde
        Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.88f, 0f), Vector3.one * 0.36f, skin);                 // baş
        Part(PrimitiveType.Sphere, body, new Vector3(-0.07f, 0.92f, 0.16f), Vector3.one * 0.06f, dark);          // sol göz
        Part(PrimitiveType.Sphere, body, new Vector3(0.07f, 0.92f, 0.16f), Vector3.one * 0.06f, dark);           // sağ göz
        Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.8f, 0.17f), new Vector3(0.09f, 0.07f, 0.04f), dark);  // ağız: "Aaa!"

        leftArm = Limb(body, new Vector3(-0.3f, 0.58f, 0f), 0.62f, 0.12f, skin);
        rightArm = Limb(body, new Vector3(0.3f, 0.58f, 0f), 0.62f, 0.12f, skin);
        leftLeg = Limb(body, new Vector3(-0.13f, -0.05f, 0f), 0.9f, 0.16f, pants);
        rightLeg = Limb(body, new Vector3(0.13f, -0.05f, 0f), 0.9f, 0.16f, pants);
        leftArmRest = rightArmRest = leftLegRest = rightLegRest = Quaternion.identity;
        CenterHeight = 0.95f;
    }

    // ---------- Hareket ----------

    void Update()
    {
        time += Time.unscaledDeltaTime;
        bool hasLimbs = leftArm != null;
        float wobble = 0f, spin = 0f;
        if (pose == Pose.Flail)
        {
            // uzvu olmayan karakterde bütün gövde daha çok sallanır
            wobble = Mathf.Sin(time * 5f) * (hasLimbs ? 8f : 22f);
            spin = hasLimbs ? 0f : Mathf.Sin(time * 3.3f) * 25f;
        }

        body.localRotation = Quaternion.Euler(-90f * tilt + wobble, spin, wobble * 0.5f);
        float shake = pose == Pose.Flail && !hasLimbs ? Mathf.Sin(time * 18f) * 0.06f : 0f;   // panikle titreme
        body.localScale = new Vector3(1f + 0.25f * squash - shake, 1f - 0.3f * squash + shake, 1f + 0.25f * squash - shake);
    }

    // Uzuvlar LateUpdate'te: humanoid'de kemikler Animator'dan sonra ayarlanmalı.
    void LateUpdate()
    {
        if (leftArm == null) return;

        float armZ, armX = 0f, legX = 0f;
        switch (pose)
        {
            case Pose.Flail:   // kollar havada çırpınır, bacaklar tekmeler
                armZ = 150f + Mathf.Sin(time * 14f) * 25f;
                armX = Mathf.Sin(time * 9f) * 20f;
                legX = Mathf.Sin(time * 12f) * 35f;
                break;
            case Pose.Land:    // dengede kalmak için kollar yana açık
                armZ = 45f;
                legX = 10f;
                break;
            default:
                armZ = 8f;
                break;
        }

        if (boneRig)
        {
            // modelin başlangıç pozu (T, A ya da kollar aşağı) fark etmesin: uzvu doğrudan hedef yöne çevir
            Vector3 down = -body.up;
            AimBone(leftArm, leftArmEnd, leftArmRest, Quaternion.AngleAxis(armX, body.right) * Quaternion.AngleAxis(-armZ, body.forward) * down);
            AimBone(rightArm, rightArmEnd, rightArmRest, Quaternion.AngleAxis(-armX, body.right) * Quaternion.AngleAxis(armZ, body.forward) * down);
            AimBone(leftLeg, leftLegEnd, leftLegRest, Quaternion.AngleAxis(legX, body.right) * down);
            AimBone(rightLeg, rightLegEnd, rightLegRest, Quaternion.AngleAxis(-legX, body.right) * down);
        }
        else
        {
            leftArm.localRotation = Quaternion.Euler(armX, 0f, -armZ);
            rightArm.localRotation = Quaternion.Euler(-armX, 0f, armZ);
            leftLeg.localRotation = Quaternion.Euler(legX, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-legX, 0f, 0f);
        }
    }

    // Kemiği (omuz/kalça) çevirir: kemikten bir sonraki ekleme giden yön hedefe baksın
    private static void AimBone(Transform bone, Transform end, Quaternion rest, Vector3 target)
    {
        bone.localRotation = rest;
        bone.rotation = Quaternion.FromToRotation(end.position - bone.position, target) * bone.rotation;
    }

    // ---------- Yardımcılar ----------

    // Eklem noktasında dönen bir uzuv: kapsül eklemden aşağı sarkar.
    private static Transform Limb(Transform parent, Vector3 joint, float length, float width, Color color)
    {
        Transform pivot = new GameObject("Limb").transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = joint;
        Part(PrimitiveType.Capsule, pivot, new Vector3(0f, -length * 0.5f, 0f), new Vector3(width, length * 0.5f, width), color);
        return pivot;
    }

    private static void Part(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        Collider collider = go.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material = MakeMaterial(color);
    }

    public static Material MakeMaterial(Color color)
    {
        if (litShader == null) litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null) litShader = Shader.Find("Standard");
        Material material = new Material(litShader);
        material.color = color;
        return material;
    }
}
