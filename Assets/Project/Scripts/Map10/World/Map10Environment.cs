using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class Map10Environment : MonoBehaviour
{
    [Header("Atmosfer ve Sis (Fog) Ayarları")]
    [SerializeField] private bool enableMysticFog = true;
    [SerializeField] private Color mysticFogColor = new Color(0.16f, 0.035f, 0.035f, 1f); // Kanlı volkanik korku sisi
    [SerializeField, Range(0.01f, 0.12f)] private float fogDensity = 0.048f;

    [Header("Ortam Işığı")]
    [SerializeField] private Color ambientColor = new Color(0.28f, 0.18f, 0.22f, 1f);

    private ParticleSystem dustParticles;

    void OnEnable()
    {
        ApplyAtmosphere();
    }

    void Start()
    {
        ApplyAtmosphere();

        if (Application.isPlaying)
        {
            SetupAmbientParticles();
            DecorateDoors();
            StartCoroutine(DecorateDoorsDelayed());
        }
    }

    private System.Collections.IEnumerator DecorateDoorsDelayed()
    {
        yield return null;
        DecorateDoors();
    }

    private void ApplyAtmosphere()
    {
        if (enableMysticFog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogColor = mysticFogColor;
            RenderSettings.ambientSkyColor = ambientColor;
        }
    }

    /// <summary>
    /// Oyuncunun etrafında hafif süzülen büyülü sporlar / toz zerrecikleri
    /// </summary>
    private void SetupAmbientParticles()
    {
        GameObject dustObj = new GameObject("Map10AmbientDust");
        dustObj.transform.SetParent(transform);

        dustParticles = dustObj.AddComponent<ParticleSystem>();
        var main = dustParticles.main;
        main.loop = true;
        main.startLifetime = 6f;
        main.startSpeed = 0.25f;
        main.startSize = 0.08f;
        main.startColor = new Color(1f, 0.8f, 0.3f, 0.6f); // Hafif parlayan altın tozları
        main.maxParticles = 80;

        var emission = dustParticles.emission;
        emission.rateOverTime = 12f;

        var shape = dustParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(25f, 5f, 25f);

        var vel = dustParticles.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);
        vel.y = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);

        ParticleSystemRenderer rend = dustObj.GetComponent<ParticleSystemRenderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        rend.material = new Material(shader) { color = new Color(1f, 0.85f, 0.4f, 0.7f) };
    }

    void Update()
    {
        if (Application.isPlaying && dustParticles != null)
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                dustParticles.transform.position = cam.transform.position + cam.transform.forward * 4f;
            }
        }
    }

    /// <summary>
    /// Haritadaki kapılara (sadece Door_* objelerine; Path_Door_* zeminlerine değil!) gerçek metal kapı bileşeni ekler
    /// </summary>
    private void DecorateDoors()
    {
        foreach (GameObject obj in FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (obj == null) continue;
            string lower = obj.name.ToLower();

            // Zemin (Path_Door_*) veya alt parçalardaki yanlış M10Door / DoorDecor varsa temizle
            if (lower.StartsWith("path_") || lower.StartsWith("floor_") || lower == "doordecor" || lower == "doorvisuals")
            {
                M10Door strayDoor = obj.GetComponent<M10Door>();
                if (strayDoor != null)
                {
                    if (Application.isPlaying) Destroy(strayDoor);
                    else DestroyImmediate(strayDoor);
                }
                Transform strayDecor = obj.transform.Find("DoorDecor");
                if (strayDecor != null)
                {
                    if (Application.isPlaying) Destroy(strayDecor.gameObject);
                    else DestroyImmediate(strayDecor.gameObject);
                }
                continue;
            }

            if (lower.StartsWith("door"))
            {
                Transform oldDecor = obj.transform.Find("DoorDecor");
                if (oldDecor != null)
                {
                    if (Application.isPlaying) Destroy(oldDecor.gameObject);
                    else DestroyImmediate(oldDecor.gameObject);
                }

                if (obj.GetComponent<M10Door>() == null)
                {
                    obj.AddComponent<M10Door>();
                }
            }
        }
    }
}
