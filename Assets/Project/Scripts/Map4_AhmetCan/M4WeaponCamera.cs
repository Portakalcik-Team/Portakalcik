using UnityEngine;

// Silah kamerası: ana kameranın üstüne yalnızca "Silah" katmanını (bazuka) çizen ikinci kamera (URP Overlay).
// Bazuka her zaman en önde çizilir; duvara yaklaşınca namlu duvarın içine girmiş görünmez.
// Ana kameranın görüş açısını (Cinemachine değiştirebilir) her kare kopyalar.
// AI NOTU: Silah "Silah" katmanındadır (31). Kendi haritanda da aynı katmanı kullan; yeni katman ekleme
//          (TagManager çakışır). Kurulum örneği: Editor/M4BazookaSetup.SetupWeaponCamera.
[RequireComponent(typeof(Camera))]
public class M4WeaponCamera : MonoBehaviour                                 // Main Camera'nın çocuğu "SilahKamerasi"ne eklenir
{
    private Camera own, main;

    void Awake()
    {
        own = GetComponent<Camera>();
        main = transform.parent != null ? transform.parent.GetComponent<Camera>() : Camera.main;
    }

    void LateUpdate()
    {
        if (main == null) return;
        own.fieldOfView = main.fieldOfView;
        own.aspect = main.aspect;
    }
}
