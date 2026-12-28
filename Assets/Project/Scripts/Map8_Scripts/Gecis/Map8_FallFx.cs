using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Map8'e özel kopya (Map4'ün M4Level düşüş animasyonlarından). Haritalar arasında ORTAK KOD YOK.
/// <summary>
/// Map8'in harita geçişi görüntüsü: kendi karartma ekranı, mesajı ve can çubuğu vardır, haritanın HUD'una bağlı değildir.
///   Depart : oyuncu yere açılan deliğe düşer → karanlıkta düşüş (yukarı akan çizgiler) → ekran kararır
///   Arrive : ekran açılır → oyuncu gökten başlangıç noktasına düşer → kamera oyuncunun gözüne girer
/// Bütün süreler ölçeksiz zamanla sayılır: harita Time.timeScale'i 0 yapsa da animasyon takılmaz.
/// </summary>
public class Map8_FallFx : MonoBehaviour
{
    public float arrivalHeight = 30f;   // yeni haritada gökten düşülen yükseklik (m)
    public float voidDuration = 1.8f;   // iki harita arasındaki karanlık düşüş (s)

    private Image fade;
    private TMP_Text message;
    private GameObject healthRoot;
    private RectTransform healthFill;
    private TMP_Text healthText;
    private Image hurtFlash;
    private float messageUntil;

    public static Map8_FallFx Create()
    {
        GameObject go = new GameObject("Map8_FallFx");
        Map8_FallFx fx = go.AddComponent<Map8_FallFx>();
        fx.BuildUi();
        return fx;
    }

    void Update()
    {
        if (message != null && message.gameObject.activeSelf && Time.unscaledTime > messageUntil) message.gameObject.SetActive(false);
        if (hurtFlash != null && hurtFlash.color.a > 0f)
            hurtFlash.color = new Color(1f, 0f, 0f, Mathf.Max(0f, hurtFlash.color.a - Time.unscaledDeltaTime * 1.5f));
    }

    // ---------- Ekran ----------

    public void SetFade(float alpha)
    {
        fade.color = new Color(0f, 0f, 0f, alpha);
        fade.raycastTarget = alpha > 0.01f;
    }

    public IEnumerator Fade(float to, float seconds)
    {
        float from = fade.color.a;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, seconds))
        {
            SetFade(Mathf.Lerp(from, to, t));
            yield return null;
        }
        SetFade(to);
    }

    public void ShowMessage(string text, float seconds = 999f)
    {
        message.text = text;
        message.gameObject.SetActive(true);
        messageUntil = Time.unscaledTime + seconds;
    }

    // Can çubuğu: yalnızca canı bu dosyalarla tutulan haritalar açar (Map4'teki can sistemi)
    public void ShowHealth(int health, int max)
    {
        healthRoot.SetActive(true);
        float k = Mathf.Clamp01(health / (float)max);
        healthFill.anchorMax = new Vector2(k, 1f);
        healthFill.GetComponent<Image>().color = Color.Lerp(new Color(0.9f, 0.2f, 0.15f), new Color(0.3f, 0.85f, 0.3f), k);
        healthText.text = "Can " + health;
    }

    public void HurtFlash()
    {
        hurtFlash.color = new Color(1f, 0f, 0f, 0.35f);
    }

    // ---------- Çıkış: deliğe düş, karanlıkta düş ----------

    public IEnumerator Depart(GameObject player, GameObject fallCharacter, bool openHole)
    {
        Time.timeScale = 1f;
        Vector3 feet = Feet(player);
        float yaw = player.transform.eulerAngles.y;
        Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        Camera cam = CreateFallCamera(player);
        Hide(player);
        healthRoot.SetActive(false);

        Map8_FallingHuman human = Map8_FallingHuman.Create(feet, yaw, fallCharacter);
        GameObject hole = openHole ? CreateHole(feet) : null;

        // 1) kamera gözden çıkıp yukarı kalkar, ayağın altında delik açılır
        Vector3 fromPos = cam.transform.position;
        Quaternion fromRot = cam.transform.rotation;
        Vector3 toPos = feet - forward * 0.8f + Vector3.up * 5.5f;
        Quaternion toRot = Quaternion.LookRotation(feet - toPos, forward);
        human.gameObject.SetActive(false);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.9f)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            if (t > 0.25f) human.gameObject.SetActive(true);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, toPos, e), Quaternion.Slerp(fromRot, toRot, e));
            float size = 2.6f * Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 0.7f);
            if (hole != null) hole.transform.localScale = new Vector3(size, 0.005f, size);
            yield return null;
        }

        // 2) düşüş: yerçekimiyle hızlanır
        human.pose = Map8_FallingHuman.Pose.Flail;
        float speed = 0f;
        bool fading = false;
        for (float t = 0f; t < 1.3f; t += Time.unscaledDeltaTime)
        {
            speed += 9.81f * Time.unscaledDeltaTime;
            human.transform.position += Vector3.down * speed * Time.unscaledDeltaTime;
            human.tilt = Mathf.Clamp01(t / 1.2f);
            cam.transform.rotation = Quaternion.LookRotation(human.transform.position - cam.transform.position, forward);
            if (!fading && human.transform.position.y < feet.y - 1f)
            {
                fading = true;
                StartCoroutine(Fade(1f, 0.35f));
            }
            yield return null;
        }
        if (!fading) yield return Fade(1f, 0.35f);
        if (hole != null) Destroy(hole);

        // 3) iki harita arası: karanlıkta düşüş, etrafta yukarı akan çizgiler
        Vector3 center = new Vector3(0f, -2000f, 0f);
        human.transform.position = center;
        human.tilt = 1f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.03f, 0.1f);
        cam.transform.SetPositionAndRotation(center + Vector3.up * 4f, Quaternion.Euler(90f, yaw, 0f));

        Transform[] lines = CreateSpeedLines(center, 40);
        StartCoroutine(Fade(0f, 0.3f));
        bool fadingOut = false;
        for (float t = 0f; t < voidDuration; t += Time.unscaledDeltaTime)
        {
            human.transform.Rotate(0f, 50f * Time.unscaledDeltaTime, 0f, Space.World);
            foreach (Transform line in lines)
            {
                Vector3 p = line.position + Vector3.up * 30f * Time.unscaledDeltaTime;
                if (p.y > center.y + 3.5f) p.y -= 20f;
                line.position = p;
            }
            if (!fadingOut && t > voidDuration - 0.35f)
            {
                fadingOut = true;
                StartCoroutine(Fade(1f, 0.35f));
            }
            yield return null;
        }
        SetFade(1f);
    }

    // ---------- Giriş: gökten başlangıca düş ----------

    // Oyuncu animasyon boyunca gizlenir, sonunda geri gelir. Kamera, haritanın ana kamera duruşuna iner.
    public IEnumerator Arrive(GameObject player, GameObject fallCharacter, Vector3 startFeet, float startYaw,
                              Vector3 eyePosition, Quaternion eyeRotation)
    {
        SetFade(1f);
        Hide(player);
        Vector3 forward = Quaternion.Euler(0f, startYaw, 0f) * Vector3.forward;
        Camera cam = CreateFallCamera(null);
        cam.transform.SetPositionAndRotation(eyePosition, eyeRotation);
        Map8_FallingHuman human = Map8_FallingHuman.Create(startFeet + Vector3.up * arrivalHeight, startYaw, fallCharacter);
        human.pose = Map8_FallingHuman.Pose.Flail;
        human.tilt = 1f;
        cam.transform.SetPositionAndRotation(human.transform.position + Vector3.up * 5f, Quaternion.Euler(90f, startYaw, 0f));
        StartCoroutine(Fade(0f, 0.5f));

        // 1) düşüş: yere yaklaştıkça doğrulur, kamera yerden 7 m yukarıda durur
        float ground = startFeet.y + human.CenterHeight;
        float speed = 6f;
        while (true)
        {
            speed += 9.81f * Time.unscaledDeltaTime;
            Vector3 p = human.transform.position;
            p.y = Mathf.Max(ground, p.y - speed * Time.unscaledDeltaTime);
            human.transform.position = p;
            human.tilt = Mathf.Clamp01((p.y - ground) / 8f);

            Vector3 c = cam.transform.position;
            c.y = Mathf.Max(p.y + 5f, startFeet.y + 7f);
            cam.transform.SetPositionAndRotation(c, Quaternion.LookRotation(p - c, forward));
            if (p.y <= ground) break;
            yield return null;
        }

        // 2) iniş: basılır ve toparlanır
        human.pose = Map8_FallingHuman.Pose.Land;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.4f)
        {
            human.squash = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.5f);
            yield return null;
        }
        human.squash = 0f;
        human.pose = Map8_FallingHuman.Pose.Stand;

        // 3) kamera oyuncunun gözüne (ya da haritanın kamera duruşuna) girer, kontrol oyuncuya geçer
        Vector3 fromPos = cam.transform.position;
        Quaternion fromRot = cam.transform.rotation;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.9f)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, eyePosition, e), Quaternion.Slerp(fromRot, eyeRotation, e));
            if (t > 0.75f && Vector3.Distance(eyePosition, startFeet) < 2.5f) human.gameObject.SetActive(false);   // birinci şahıs: kafanın içine girmeden gizle
            yield return null;
        }

        Destroy(human.gameObject);
        Unhide(player);
        Destroy(cam.gameObject);
    }

    // ---------- Oyuncuyu gizle ----------
    // Oyuncu kapatılmaz (SetActive): haritanın scriptleri onu FindWithTag vb. ile bulmaya devam etsin.
    // Görünüşü, çarpışması ve scriptleri kapanır, fiziği donar; kameralar ve ses dinleyicisi açık kalır.

    private readonly List<Behaviour> hiddenBehaviours = new List<Behaviour>();
    private readonly List<Renderer> hiddenRenderers = new List<Renderer>();
    private readonly List<Collider> hiddenColliders = new List<Collider>();
    private readonly List<Rigidbody> frozenBodies = new List<Rigidbody>();

    public void Hide(GameObject player)
    {
        if (player == null) return;
        foreach (Behaviour b in player.GetComponentsInChildren<Behaviour>())
        {
            if (!b.enabled || b is Camera || b is AudioListener || b is AudioSource || b is Animator) continue;
            if (b.GetType().Namespace != null && b.GetType().Namespace.StartsWith("Unity.Cinemachine")) continue;
            b.enabled = false;
            hiddenBehaviours.Add(b);
        }
        foreach (Renderer r in player.GetComponentsInChildren<Renderer>())
            if (r.enabled) { r.enabled = false; hiddenRenderers.Add(r); }
        foreach (Collider c in player.GetComponentsInChildren<Collider>())
            if (c.enabled) { c.enabled = false; hiddenColliders.Add(c); }
        foreach (Rigidbody rb in player.GetComponentsInChildren<Rigidbody>())
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
                frozenBodies.Add(rb);
            }
    }

    public void Unhide(GameObject player)
    {
        foreach (Rigidbody rb in frozenBodies) if (rb != null) rb.isKinematic = false;
        foreach (Collider c in hiddenColliders) if (c != null) c.enabled = true;
        foreach (Renderer r in hiddenRenderers) if (r != null) r.enabled = true;
        foreach (Behaviour b in hiddenBehaviours) if (b != null) b.enabled = true;
        frozenBodies.Clear();
        hiddenColliders.Clear();
        hiddenRenderers.Clear();
        hiddenBehaviours.Clear();
    }

    // ---------- Yardımcılar ----------

    public static Vector3 Feet(GameObject player)
    {
        Vector3 p = player.transform.position;
        Collider col = player.GetComponentInChildren<Collider>();
        if (col != null && col.enabled && !col.isTrigger && col.bounds.size.y > 0f) p.y = col.bounds.min.y;
        else
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            p.y -= cc != null ? cc.height * 0.5f : 1f;
        }
        return p;
    }

    // Ana kameranın üstüne çizen geçici kamera; haritanın kamera scriptlerine (Cinemachine dahil) dokunmaz.
    private Camera CreateFallCamera(GameObject player)
    {
        Camera main = Camera.main;
        GameObject go = new GameObject("Map8_FallCamera");
        Camera cam = go.AddComponent<Camera>();
        if (main != null)
        {
            go.transform.SetPositionAndRotation(main.transform.position, main.transform.rotation);
            cam.fieldOfView = main.fieldOfView;
            cam.depth = main.depth + 10f;
        }
        else
        {
            if (player != null) go.transform.SetPositionAndRotation(player.transform.position + Vector3.up * 0.8f, player.transform.rotation);
            cam.depth = 50f;
        }
        cam.nearClipPlane = 0.05f;
        return cam;
    }

    private static GameObject CreateHole(Vector3 feet)
    {
        GameObject hole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        hole.name = "Map8_FallHole";
        Destroy(hole.GetComponent<Collider>());
        hole.transform.position = feet + Vector3.up * 0.03f;
        hole.transform.localScale = new Vector3(0f, 0.005f, 0f);
        hole.GetComponent<Renderer>().material = Map8_FallingHuman.MakeMaterial(Color.black);
        return hole;
    }

    private static Transform[] CreateSpeedLines(Vector3 center, int count)
    {
        Material material = Map8_FallingHuman.MakeMaterial(new Color(0.75f, 0.85f, 1f));
        Transform[] lines = new Transform[count];
        for (int i = 0; i < count; i++)
        {
            GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
            line.name = "Map8_SpeedLine";
            Destroy(line.GetComponent<Collider>());
            line.GetComponent<Renderer>().material = material;
            Vector2 ring = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(1.5f, 6f);
            line.transform.position = center + new Vector3(ring.x, UnityEngine.Random.Range(-16.5f, 3.5f), ring.y);
            line.transform.localScale = new Vector3(0.04f, UnityEngine.Random.Range(1.5f, 3.5f), 0.04f);
            lines[i] = line.transform;
        }
        return lines;
    }

    private void BuildUi()
    {
        GameObject canvasGo = new GameObject("Map8_FallCanvas");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;   // haritanın HUD'unun üstünde
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // can çubuğu (sol alt), varsayılan kapalı
        healthRoot = new GameObject("Can");
        healthRoot.transform.SetParent(canvasGo.transform, false);
        RectTransform hr = healthRoot.AddComponent<RectTransform>();
        hr.anchorMin = hr.anchorMax = hr.pivot = new Vector2(0f, 0f);
        hr.anchoredPosition = new Vector2(40f, 40f);
        hr.sizeDelta = new Vector2(360f, 34f);
        healthRoot.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        GameObject fill = new GameObject("Dolu");
        fill.transform.SetParent(healthRoot.transform, false);
        healthFill = fill.AddComponent<RectTransform>();
        healthFill.anchorMin = Vector2.zero;
        healthFill.anchorMax = Vector2.one;
        healthFill.offsetMin = new Vector2(3f, 3f);
        healthFill.offsetMax = new Vector2(-3f, -3f);
        fill.AddComponent<Image>().raycastTarget = false;
        healthText = NewText(healthRoot.transform, 22f);
        healthText.alignment = TextAlignmentOptions.Center;
        healthRoot.SetActive(false);

        // hasar flaşı
        GameObject flashGo = new GameObject("HasarFlasi");
        flashGo.transform.SetParent(canvasGo.transform, false);
        Stretch(flashGo.AddComponent<RectTransform>());
        hurtFlash = flashGo.AddComponent<Image>();
        hurtFlash.color = new Color(1f, 0f, 0f, 0f);
        hurtFlash.raycastTarget = false;

        // karartma
        GameObject fadeGo = new GameObject("Karartma");
        fadeGo.transform.SetParent(canvasGo.transform, false);
        Stretch(fadeGo.AddComponent<RectTransform>());
        fade = fadeGo.AddComponent<Image>();
        SetFade(0f);

        // mesaj (karartmanın üstünde)
        message = NewText(canvasGo.transform, 56f);
        message.alignment = TextAlignmentOptions.Center;
        message.fontStyle = FontStyles.Bold;
        message.rectTransform.anchorMin = new Vector2(0f, 0.35f);
        message.rectTransform.anchorMax = new Vector2(1f, 0.65f);
        message.gameObject.SetActive(false);
    }

    private static TMP_Text NewText(Transform parent, float size)
    {
        GameObject go = new GameObject("Yazi");
        go.transform.SetParent(parent, false);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        Stretch(text.rectTransform);
        text.fontSize = size;
        text.color = Color.white;
        text.raycastTarget = false;
        text.outlineWidth = 0.2f;
        text.outlineColor = new Color32(0, 0, 0, 255);
        return text;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
