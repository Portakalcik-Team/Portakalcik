using UnityEngine;

// Gökyüzündeki ay: her karede kameranın çok uzağına, ay ışığının geldiği yöne konur (sonsuzdaymış gibi durur).
// Ay ışığı = sahnedeki yönlü ışık (RenderSettings.sun); ay onun tersi yönde, yani ışığın kaynağında görünür.
public class M4Moon : MonoBehaviour                                         // Ay diski (quad) nesnesine eklenir
{
    [SerializeField] private float distance = 300f;                         // Kameradan uzaklık (kamera far clip içinde kalmalı)
    [SerializeField] private float angularSize = 9f;                        // Hale dahil görünen boyut (derece)

    void LateUpdate()                                                       // Kamera bu karede yerini aldıktan sonra
    {
        Camera cam = Camera.main;
        Light sun = RenderSettings.sun;
        if (cam == null || sun == null) return;

        Vector3 toMoon = -sun.transform.forward;                            // Işık aydan bize doğru gelir
        transform.position = cam.transform.position + toMoon * distance;
        transform.rotation = Quaternion.LookRotation(toMoon);               // Quad'ın yüzü kameraya baksın
        float size = 2f * distance * Mathf.Tan(angularSize * 0.5f * Mathf.Deg2Rad);
        transform.localScale = new Vector3(size, size, 1f);
    }
}
