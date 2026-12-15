using UnityEngine;

[ExecuteAlways]
public class Map10PlayerVisuals : MonoBehaviour
{
    [Header("İsteğe Bağlı Gerçek İnsan Modeli Prefabı")]
    [SerializeField] private GameObject customHumanPrefab;

    [Header("Karakter Renkleri")]
    [SerializeField] private Color jacketColor = new Color(0.18f, 0.45f, 0.78f); // Mont / Gövde
    [SerializeField] private Color pantsColor = new Color(0.18f, 0.2f, 0.26f);   // Koyu pantolon
    [SerializeField] private Color skinColor = new Color(0.96f, 0.8f, 0.67f);   // Ten rengi
    [SerializeField] private Color hairColor = new Color(0.16f, 0.1f, 0.07f);   // Saç rengi
    [SerializeField] private Color eyeColor = new Color(0.1f, 0.1f, 0.15f);     // Gözler
    [SerializeField] private Color shoeColor = new Color(0.24f, 0.15f, 0.1f);   // Ayakkabı
    [SerializeField] private Color beltColor = new Color(0.32f, 0.18f, 0.08f);  // Kemer

    private Transform visualContainer;
    private Transform leftArm, rightArm;
    private Transform leftLeg, rightLeg;
    private Transform head;
    private Rigidbody rb;

    void OnEnable()
    {
        SetupVisuals();
    }

    void Start()
    {
        SetupVisuals();
    }

    private void SetupVisuals()
    {
        rb = GetComponent<Rigidbody>();

        MeshRenderer baseRend = GetComponent<MeshRenderer>();
        if (baseRend != null) baseRend.enabled = false;

        Transform oldNose = transform.Find("Nose");
        if (oldNose != null)
        {
            MeshRenderer noseRend = oldNose.GetComponent<MeshRenderer>();
            if (noseRend != null) noseRend.enabled = false;
        }

        // Eğer kullanıcı kendi gerçek insan FBX/Prefab modelini atadıysa onu kullan
        if (customHumanPrefab != null)
        {
            Transform customExisting = transform.Find("CustomHumanVisual");
            if (customExisting == null)
            {
                Transform oldProc = transform.Find("CharacterVisuals");
                if (oldProc != null)
                {
                    if (Application.isPlaying) Destroy(oldProc.gameObject);
                    else DestroyImmediate(oldProc.gameObject);
                }

                GameObject model = Instantiate(customHumanPrefab, transform);
                model.name = "CustomHumanVisual";
                model.transform.localPosition = new Vector3(0f, -0.5f, 0f);
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = new Vector3(
                    1f / Mathf.Max(0.01f, transform.localScale.x),
                    1f / Mathf.Max(0.01f, transform.localScale.y),
                    1f / Mathf.Max(0.01f, transform.localScale.z)
                );
            }
            return;
        }

        Transform existing = transform.Find("CharacterVisuals");
        if (existing != null)
        {
            // Eski basit kapsül görseliyse yeni insan oranlı modele yükselt
            if (existing.Find("LeftLeg") == null)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }
            else
            {
                visualContainer = existing;
                leftArm = existing.Find("LeftArm");
                rightArm = existing.Find("RightArm");
                leftLeg = existing.Find("LeftLeg");
                rightLeg = existing.Find("RightLeg");
                head = existing.Find("Head");
                return;
            }
        }

        BuildHumanVisuals();
    }

    private void BuildHumanVisuals()
    {
        GameObject container = new GameObject("CharacterVisuals");
        visualContainer = container.transform;
        visualContainer.SetParent(transform);
        visualContainer.localPosition = Vector3.zero;
        visualContainer.localRotation = Quaternion.identity;

        float sx = Mathf.Max(0.01f, transform.localScale.x);
        float sy = Mathf.Max(0.01f, transform.localScale.y);
        float sz = Mathf.Max(0.01f, transform.localScale.z);
        visualContainer.localScale = new Vector3(1f / sx, 1f / sy, 1f / sz);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material jacketMat = new Material(shader) { color = jacketColor };
        Material pantsMat = new Material(shader) { color = pantsColor };
        Material skinMat = new Material(shader) { color = skinColor };
        Material hairMat = new Material(shader) { color = hairColor };
        Material eyeMat = new Material(shader) { color = eyeColor };
        Material shoeMat = new Material(shader) { color = shoeColor };
        Material beltMat = new Material(shader) { color = beltColor };

        // Ayak tabanı oyuncu kapsülünün altına (-0.75m) denk gelecek şekilde insan oranları
        float baseY = -0.75f;

        // 1. Bacaklar (Kalça pivotlu Sol/Sağ Bacak + Ayakkabı)
        leftLeg = CreateLimbPivot("LeftLeg", visualContainer, new Vector3(-0.12f, baseY + 0.72f, 0f));
        CreatePart(PrimitiveType.Capsule, "ThighShin", leftLeg, new Vector3(0f, -0.34f, 0f), new Vector3(0.17f, 0.34f, 0.17f), pantsMat);
        CreatePart(PrimitiveType.Cube, "Shoe", leftLeg, new Vector3(0f, -0.66f, 0.05f), new Vector3(0.17f, 0.12f, 0.27f), shoeMat);

        rightLeg = CreateLimbPivot("RightLeg", visualContainer, new Vector3(0.12f, baseY + 0.72f, 0f));
        CreatePart(PrimitiveType.Capsule, "ThighShin", rightLeg, new Vector3(0f, -0.34f, 0f), new Vector3(0.17f, 0.34f, 0.17f), pantsMat);
        CreatePart(PrimitiveType.Cube, "Shoe", rightLeg, new Vector3(0f, -0.66f, 0.05f), new Vector3(0.17f, 0.12f, 0.27f), shoeMat);

        // 2. Kalça & Gövde (Torso + Omuz + Kemer)
        CreatePart(PrimitiveType.Cube, "Pelvis", visualContainer, new Vector3(0f, baseY + 0.75f, 0f), new Vector3(0.4f, 0.14f, 0.24f), pantsMat);
        CreatePart(PrimitiveType.Cube, "BeltBand", visualContainer, new Vector3(0f, baseY + 0.83f, 0f), new Vector3(0.43f, 0.06f, 0.26f), beltMat);
        CreatePart(PrimitiveType.Cube, "Torso", visualContainer, new Vector3(0f, baseY + 1.09f, 0f), new Vector3(0.44f, 0.48f, 0.25f), jacketMat);

        // 3. Boyun ve Kafa + Saç
        CreatePart(PrimitiveType.Cylinder, "Neck", visualContainer, new Vector3(0f, baseY + 1.37f, 0f), new Vector3(0.12f, 0.08f, 0.12f), skinMat);

        GameObject headObj = CreatePart(PrimitiveType.Sphere, "Head", visualContainer, new Vector3(0f, baseY + 1.54f, 0f), new Vector3(0.28f, 0.31f, 0.28f), skinMat);
        head = headObj.transform;

        // Saç kasketi / üst saç
        CreatePart(PrimitiveType.Sphere, "HairTop", head, new Vector3(0f, 0.14f, -0.04f), new Vector3(1.06f, 0.82f, 1.08f), hairMat);

        // Gözler & Burun
        CreatePart(PrimitiveType.Sphere, "LeftEye", head, new Vector3(-0.18f, 0.06f, 0.44f), new Vector3(0.14f, 0.14f, 0.08f), eyeMat);
        CreatePart(PrimitiveType.Sphere, "RightEye", head, new Vector3(0.18f, 0.06f, 0.44f), new Vector3(0.14f, 0.14f, 0.08f), eyeMat);
        CreatePart(PrimitiveType.Sphere, "Nose", head, new Vector3(0f, -0.05f, 0.48f), new Vector3(0.14f, 0.14f, 0.16f), skinMat);

        // 4. Omuz Pivotlu Kollar ve Eller
        leftArm = CreateLimbPivot("LeftArm", visualContainer, new Vector3(-0.3f, baseY + 1.28f, 0f));
        CreatePart(PrimitiveType.Capsule, "Sleeve", leftArm, new Vector3(0f, -0.25f, 0f), new Vector3(0.14f, 0.26f, 0.14f), jacketMat);
        CreatePart(PrimitiveType.Sphere, "Hand", leftArm, new Vector3(0f, -0.52f, 0f), new Vector3(0.13f, 0.13f, 0.13f), skinMat);

        rightArm = CreateLimbPivot("RightArm", visualContainer, new Vector3(0.3f, baseY + 1.28f, 0f));
        CreatePart(PrimitiveType.Capsule, "Sleeve", rightArm, new Vector3(0f, -0.25f, 0f), new Vector3(0.14f, 0.26f, 0.14f), jacketMat);
        CreatePart(PrimitiveType.Sphere, "Hand", rightArm, new Vector3(0f, -0.52f, 0f), new Vector3(0.13f, 0.13f, 0.13f), skinMat);
    }

    private Transform CreateLimbPivot(string pivotName, Transform parent, Vector3 localPos)
    {
        GameObject pivot = new GameObject(pivotName);
        pivot.transform.SetParent(parent);
        pivot.transform.localPosition = localPos;
        pivot.transform.localRotation = Quaternion.identity;
        return pivot.transform;
    }

    private GameObject CreatePart(PrimitiveType type, string partName, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = partName;
        obj.transform.SetParent(parent);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = localScale;
        StripCollider(obj);
        Renderer r = obj.GetComponent<Renderer>();
        if (r != null && mat != null) r.material = mat;
        return obj;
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
        if (visualContainer == null) return;

        float speed = 0f;
        if (rb != null)
        {
            Vector3 v = rb.linearVelocity;
            speed = new Vector2(v.x, v.z).magnitude;
        }

        if (speed > 0.1f)
        {
            float walkTime = Time.time * 10f;
            float swing = Mathf.Sin(walkTime) * 28f;

            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-swing * 0.75f, 0f, 4f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(swing * 0.75f, 0f, -4f);

            float bob = Mathf.Abs(Mathf.Sin(walkTime)) * 0.03f;
            visualContainer.localPosition = new Vector3(0f, bob, 0f);
        }
        else
        {
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, Quaternion.identity, Time.deltaTime * 10f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, Quaternion.identity, Time.deltaTime * 10f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(0f, 0f, 4f), Time.deltaTime * 10f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(0f, 0f, -4f), Time.deltaTime * 10f);
            visualContainer.localPosition = Vector3.zero;
        }
    }
}
