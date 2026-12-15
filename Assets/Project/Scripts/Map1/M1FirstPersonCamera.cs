using UnityEngine;


public class M1FirstPersonCamera : MonoBehaviour
{
    public Transform player;                 // boşsa "Player" otomatik bulunur
    public float headHeight = 0.7f;          // Player'ın merkezinden yukarı mesafe
    public float mouseSensitivity = 0.15f;
    public float maxLookUp = 80f;

    [Header("3. şahıs kamera (V tuşu ile değişir)")]
    public float thirdDistance = 3.5f;     // oyuncunun arkasında ne kadar uzakta
    public float thirdShoulder = 0.5f;     // sağ omuz kaydırması (nişangah oyuncunun arkasında kalmasın)
    public float thirdUp = 0.3f;           // biraz yukarıdan bak
    public float thirdFarClip = 22f;       // 3. şahısta en fazla bu kadar uzağı çiz: labirentin sınırlı bir bölümünü görürsün
    public float cameraRadius = 0.25f;     // kamera duvara bu kadar yaklaşınca durur, duvarın içinden geçmez

    public static float Yaw { get; private set; }
    public static bool ThirdPerson { get; private set; }

    float pitch;
    Camera cam;
    Transform hand;        // kameranın altındaki "El": 3. şahısta gizlenir
    float firstFarClip;

    void Start()
    {
        FindPlayer();
        cam = GetComponent<Camera>();
        if (cam != null) { cam.nearClipPlane = 0.05f; firstFarClip = cam.farClipPlane; }
        hand = transform.Find("El");
        ThirdPerson = false;
        ApplyView();

        Yaw = transform.eulerAngles.y;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // Tur bitti (süre, ölüm, çıkış): fare serbest kalsın, butona tıklanabilsin. Yoksa tıklama fareyi tekrar kilitler
        if (M1PlayerTrigger.Stopped) return;

        // V: 1. şahıs <-> 3. şahıs
        if (ViewTogglePressed()) { ThirdPerson = !ThirdPerson; ApplyView(); }

        // Esc ile fareyi serbest bırak, tıklayınca tekrar kilitle
        if (Pressed(KeyCode.Escape)) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (MouseClicked()) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            return;
        }

        Vector2 d = MouseDelta() * mouseSensitivity;
        Yaw += d.x;
        pitch = Mathf.Clamp(pitch - d.y, -maxLookUp, maxLookUp);
    }

    // Player oyun başlayınca kurulabildiği için bulunana kadar her karede arar
    void FindPlayer()
    {
        if (player != null) return;
        var p = GameObject.Find("Player");
        if (p == null) p = GameObject.Find("Player Prefab");
        if (p == null) p = GameObject.Find("Player(Clone)");
        if (p != null) player = p.transform;
    }

    void LateUpdate()
    {
        if (player == null) { FindPlayer(); if (player == null) return; }
        Vector3 head = player.position + Vector3.up * headHeight;
        Quaternion rot = Quaternion.Euler(pitch, Yaw, 0f);

        if (!ThirdPerson)
        {
            transform.position = head;
        }
        else
        {
            // Oyuncunun arkasına, sağ omzunun biraz üstüne
            Vector3 side = Quaternion.Euler(0f, Yaw, 0f) * new Vector3(thirdShoulder, thirdUp, 0f);
            Vector3 desired = head + side + rot * Vector3.back * thirdDistance;
            Vector3 dir = desired - head;
            float dist = dir.magnitude;
            dir /= dist;

            // Arada duvar varsa kamerayı duvarın önüne çek (duvarın içinden görmesin)
            if (Physics.SphereCast(head, cameraRadius, dir, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
                desired = head + dir * Mathf.Max(hit.distance - 0.05f, 0f);

            transform.position = desired;
        }
        transform.rotation = rot;
    }

    // 3. şahısta el görünmez ve uzak çizim sınırı kısalır (labirentin sınırlı bölümü görünür)
    void ApplyView()
    {
        if (hand != null) hand.gameObject.SetActive(!ThirdPerson);
        if (cam != null) cam.farClipPlane = ThirdPerson ? thirdFarClip : firstFarClip;
    }

    bool ViewTogglePressed()
    {
#if ENABLE_INPUT_SYSTEM
        var k = UnityEngine.InputSystem.Keyboard.current;
        return k != null && k.vKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.V);
#endif
    }

    Vector2 MouseDelta()
    {
#if ENABLE_INPUT_SYSTEM
        var m = UnityEngine.InputSystem.Mouse.current;
        return m != null ? m.delta.ReadValue() : Vector2.zero;
#else
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f;
#endif
    }

    bool MouseClicked()
    {
#if ENABLE_INPUT_SYSTEM
        var m = UnityEngine.InputSystem.Mouse.current;
        return m != null && m.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    bool Pressed(KeyCode key)
    {
#if ENABLE_INPUT_SYSTEM
        var k = UnityEngine.InputSystem.Keyboard.current;
        return k != null && key == KeyCode.Escape && k.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(key);
#endif
    }
}