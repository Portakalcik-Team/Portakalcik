using UnityEngine;
using UnityEngine.Rendering;

// Map 7 karanlık/gotik labirent atmosferi (W10):
// Güneş ışığını soğuk ay ışığına çeker, gece sisi ve koyu ortam ışığı kurar,
// zemini koyu arduvaz taşına yaklaştırır; böylece Dr. Doom'un yeşil mistik enerjisi ve altın meyveler parlar.
public class Map7_DarkAtmosphere : MonoBehaviour
{
    [SerializeField] private Color moonlightColor = new Color(0.32f, 0.44f, 0.62f);
    [SerializeField] private float moonlightIntensity = 0.28f;
    [SerializeField] private Color fogColor = new Color(0.035f, 0.05f, 0.08f);
    [SerializeField] private float fogDensity = 0.030f;
    [SerializeField] private Color darkFloorTint = new Color(0.18f, 0.21f, 0.26f);

    void Start()
    {
        ApplyAtmosphere();
    }

    [ContextMenu("Apply Dark Atmosphere")]
    public void ApplyAtmosphere()
    {
        // 1) Ortam ışığı ve gece sisi
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.12f, 0.16f, 0.24f);
        RenderSettings.ambientEquatorColor = new Color(0.07f, 0.09f, 0.14f);
        RenderSettings.ambientGroundColor = new Color(0.03f, 0.04f, 0.06f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;

        // 2) Sahnedeki Directional Light'ı soğuk ay ışığına kıs
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type != LightType.Directional) continue;
            l.color = moonlightColor;
            l.intensity = moonlightIntensity;
        }

        // 3) Ana kameranın arka planını karanlık gece rengine çek (gündüz gökyüzü görünmesin)
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = fogColor;
        }

        // 4) Zemin taşlarını koyu gece arduvazına çek
        DarkenFloors();
    }

    public void DarkenFloors()
    {
        Material darkFloorMat = null;
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (!t.name.StartsWith("Path_")) continue;
            Renderer r = t.GetComponent<Renderer>();
            if (r == null) continue;

            if (darkFloorMat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                darkFloorMat = new Material(sh);
                darkFloorMat.color = darkFloorTint;
                if (darkFloorMat.HasProperty("_BaseColor")) darkFloorMat.SetColor("_BaseColor", darkFloorTint);
                if (darkFloorMat.HasProperty("_Smoothness")) darkFloorMat.SetFloat("_Smoothness", 0.25f);
            }
            r.sharedMaterial = darkFloorMat;
        }
    }
}
