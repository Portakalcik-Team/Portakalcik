using UnityEngine;

public class M10andalinaSpawner : MonoBehaviour
{
    [SerializeField] private GameObject mandalinaPrefab;
    [SerializeField] private Transform spawnNoktasi;
    [SerializeField] private float spawnSuresi = 4f;
    [SerializeField] private bool isHeavyPad = false;
    [SerializeField] private float pickupRadius = 1.6f;
    [SerializeField] private Material discMaterial;

    private float zamanlayici = 0f;
    private GameObject currentPickup;
    private Transform playerTransform;
    private Map10PlayerCarry playerCarry;

    void Start()
    {
        if (spawnNoktasi == null) spawnNoktasi = transform;
        if (gameObject.name.ToLower().Contains("heavy")) isHeavyPad = true;

        TintDisc();
        MandalinaUret();
    }

    private void TintDisc()
    {
        Transform disc = transform.Find("Disc");
        if (disc == null) return;

        Renderer rend = disc.GetComponent<Renderer>();
        if (rend == null) return;

        // Sahnede atanmış olan Grass.mat materyalini koru; atanmış özel materyal varsa onu uygula
        if (discMaterial != null)
        {
            rend.sharedMaterial = discMaterial;
            return;
        }

#if UNITY_EDITOR
        if (rend.sharedMaterial == null || rend.sharedMaterial.name.Contains("Default") || rend.sharedMaterial.name.Contains("Lit"))
        {
            Material grassMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Project/Art/Ygt_Materials/Grass.mat");
            if (grassMat != null)
            {
                rend.sharedMaterial = grassMat;
            }
        }
#endif
    }

    void Update()
    {
        if (M10Round.Stopped || Map10Finish.IsLevelFinished) return;

        if (playerTransform == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                playerTransform = player.transform;
                playerCarry = player.GetComponent<Map10PlayerCarry>();
            }
        }

        if (currentPickup != null)
        {
            // Üstünde süzülerek dönme animasyonu
            currentPickup.transform.Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);
            float bob = Mathf.Sin(Time.time * 3f) * 0.08f;
            currentPickup.transform.position = spawnNoktasi.position + Vector3.up * (0.25f + bob);

            // Oyuncu yaklaştıysa topla
            if (playerTransform != null)
            {
                Vector3 a = new Vector3(playerTransform.position.x, 0f, playerTransform.position.z);
                Vector3 b = new Vector3(spawnNoktasi.position.x, 0f, spawnNoktasi.position.z);
                if (Vector3.Distance(a, b) <= pickupRadius &&
                    Mathf.Abs(playerTransform.position.y - spawnNoktasi.position.y) <= 2.2f)
                {
                    CollectPickup();
                }
            }
            return;
        }

        // Toplandıktan sonra bekleme süresi say
        zamanlayici += Time.deltaTime;
        if (zamanlayici >= spawnSuresi)
        {
            MandalinaUret();
            zamanlayici = 0f;
        }
    }

    void MandalinaUret()
    {
        if (currentPickup != null) return;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        float size = isHeavyPad ? 0.72f : 0.36f;
        Color bodyColor = isHeavyPad
            ? new Color(1f, 0.72f, 0.08f)   // Heavy: büyük altın-turuncu
            : new Color(1f, 0.5f, 0.05f);   // Light: normal mandalina turuncusu

        GameObject pickup = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pickup.name = isHeavyPad ? "HeavyMandarinPickup" : "LightMandarinPickup";
        pickup.transform.position = spawnNoktasi.position + Vector3.up * 0.25f;
        pickup.transform.localScale = new Vector3(size, size * 0.86f, size);

        Collider col = pickup.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Material mat = new Material(shader) { color = bodyColor };
        if (isHeavyPad)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.55f, 0.28f, 0.02f));
        }
        pickup.GetComponent<Renderer>().material = mat;

        // Üstüne minik yeşil yaprak
        GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leaf.name = "Leaf";
        leaf.transform.SetParent(pickup.transform);
        leaf.transform.localPosition = new Vector3(0.12f, 0.52f, 0f);
        leaf.transform.localScale = new Vector3(0.36f, 0.16f, 0.22f);
        leaf.transform.localRotation = Quaternion.Euler(15f, 30f, 18f);
        Collider leafCol = leaf.GetComponent<Collider>();
        if (leafCol != null) Destroy(leafCol);
        leaf.GetComponent<Renderer>().material = new Material(shader) { color = new Color(0.2f, 0.78f, 0.25f) };

        currentPickup = pickup;
    }

    private void CollectPickup()
    {
        if (playerCarry == null && playerTransform != null)
        {
            playerCarry = playerTransform.GetComponent<Map10PlayerCarry>();
        }

        if (playerCarry != null)
        {
            if (isHeavyPad)
            {
                playerCarry.AddHeavyMandarin(1);
            }
            else
            {
                playerCarry.AddMandarin(1);
            }
        }

        M10AudioManager.EnsureInstance().PlayEquip();
        Destroy(currentPickup);
        currentPickup = null;
        zamanlayici = 0f;
    }
}
