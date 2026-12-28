using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Map2'e özel kopya. Haritalar arasında ORTAK KOD YOK; her harita kendi önekli duraklatma menüsünü kurar.
/// <summary>
/// ESC ile açılan duraklatma menüsü: Devam Et, Haritayı Yeniden Başlat, Oyunu Baştan Başlat.
///   Duraklayınca zaman (Time.timeScale), ses ve oyuncunun/kameranın scriptleri durur, imleç serbest kalır.
///   Devam edince her şey duraklamadan önceki haline döner (imleç kilidi dahil).
///   Haritayı Yeniden Başlat: haritanın kendi verdiği restart (seviyenin başı, bu haritaya girildiğindeki portakal/puan).
///   Oyunu Baştan Başlat: ortak kayıtlar silinir, Map_0'dan 0 portakal, 0 puan, 100 canla başlanır.
/// Geçiş animasyonunda, ölümde ya da haritanın kendi bitiş ekranı açıkken (zaman durmuşken) açılmaz.
/// </summary>
public class Map2_PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    private Func<bool> canPause;   // haritanın akışı "şu an duraklatılabilir mi" der
    private Action restart;        // haritanın akışı yeniden başlatmayı yapar
    private Func<GameObject> player;   // haritanın oyuncusu (boşsa "Player" etiketi)

    private GameObject panel;
    private float timeScaleBefore = 1f;
    private bool cursorWasLocked;  // bir önceki karede imleç kilitli miydi (kamera scriptleri ESC'de kilidi bırakır)
    private bool cursorWasVisible;
    private readonly List<Behaviour> stopped = new List<Behaviour>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        IsPaused = false;
    }

    public static Map2_PauseMenu Create(Func<bool> canPause, Action restart, Func<GameObject> player = null)
    {
        GameObject go = new GameObject("Map2_PauseMenu");
        Map2_PauseMenu menu = go.AddComponent<Map2_PauseMenu>();
        menu.canPause = canPause;
        menu.restart = restart;
        menu.player = player;
        menu.BuildUi();
        return menu;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
        if (IsPaused) Resume();
        else if (Time.timeScale > 0f && (canPause == null || canPause())) Pause();
    }

    void LateUpdate()
    {
        if (IsPaused) return;
        cursorWasLocked = Cursor.lockState == CursorLockMode.Locked;
        cursorWasVisible = Cursor.visible;
    }

    void OnDestroy()
    {
        if (IsPaused)   // sahne değişirken duraklamada kalmasın
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            IsPaused = false;
        }
    }

    public void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;
        timeScaleBefore = Time.timeScale;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        StopPlayerControls();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        panel.SetActive(true);
        EnsureEventSystem();
    }

    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        panel.SetActive(false);
        Time.timeScale = timeScaleBefore > 0f ? timeScaleBefore : 1f;
        AudioListener.pause = false;
        foreach (Behaviour b in stopped) if (b != null) b.enabled = true;
        stopped.Clear();
        Cursor.lockState = cursorWasLocked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = cursorWasVisible;
    }

    private void Restart()
    {
        Unpause();
        if (restart != null) restart();
    }

    // Bütün oyun baştan: ortak anahtarlar (tasarım dökümanı 2.7) sıfırlanır, eğitim haritası açılır
    private void RestartGame()
    {
        Unpause();
        PlayerPrefs.SetInt("Portakalcik_Portakal", 0);
        PlayerPrefs.SetInt("Portakalcik_Puan", 0);
        PlayerPrefs.SetInt("Portakalcik_Can", 100);
        PlayerPrefs.SetInt("Portakalcik_DususlaGeldi", 0);
        for (int level = 0; level <= 10; level++)
        {
            PlayerPrefs.DeleteKey("Portakalcik_Giris_" + level + "_Portakal");
            PlayerPrefs.DeleteKey("Portakalcik_Giris_" + level + "_Puan");
        }
        PlayerPrefs.Save();
        UnityEngine.SceneManagement.SceneManager.LoadScene("Map_0");
    }

    private void Unpause()
    {
        panel.SetActive(false);
        foreach (Behaviour b in stopped) if (b != null) b.enabled = true;
        stopped.Clear();
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    // Oyuncunun ve ana kameranın scriptleri dursun: fare kamerayı döndürmesin, tuşlar (E, zıplama...) çalışmasın.
    private void StopPlayerControls()
    {
        stopped.Clear();
        var roots = new List<GameObject>();
        GameObject p = player != null ? player() : null;
        if (p == null) p = GameObject.FindWithTag("Player");
        if (p != null) roots.Add(p);
        if (Camera.main != null) roots.Add(Camera.main.gameObject);
        foreach (GameObject root in roots)
            foreach (Behaviour b in root.GetComponentsInChildren<Behaviour>())
            {
                if (!b.enabled || b is Camera || b is AudioListener || b is AudioSource || b is Animator) continue;
                if (b.GetType().Namespace != null && b.GetType().Namespace.StartsWith("Unity")) continue;   // Cinemachine, URP kamera verisi vb.
                b.enabled = false;
                stopped.Add(b);
            }
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        GameObject es = new GameObject("Map2_EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    // ---------- Arayüz ----------

    private void BuildUi()
    {
        GameObject canvasGo = new GameObject("Map2_PauseCanvas");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;   // her şeyin üstünde
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        panel = new GameObject("Panel");
        panel.transform.SetParent(canvasGo.transform, false);
        Stretch(panel.AddComponent<RectTransform>());
        panel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

        GameObject box = new GameObject("Kutu");
        box.transform.SetParent(panel.transform, false);
        RectTransform br = box.AddComponent<RectTransform>();
        br.anchorMin = br.anchorMax = br.pivot = new Vector2(0.5f, 0.5f);
        br.sizeDelta = new Vector2(560f, 500f);
        box.AddComponent<Image>().color = new Color(0.12f, 0.08f, 0.05f, 0.95f);
        Outline outline = box.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.55f, 0.1f);
        outline.effectDistance = new Vector2(3f, -3f);

        TMP_Text title = NewText(box.transform, "DURAKLATILDI", 54f, new Vector2(0f, 180f), new Vector2(520f, 80f));
        title.fontStyle = FontStyles.Bold;
        title.color = new Color(1f, 0.6f, 0.15f);

        NewButton(box.transform, "Devam Et", new Vector2(0f, 75f), Resume);
        NewButton(box.transform, "Haritayı Yeniden Başlat", new Vector2(0f, -20f), Restart);
        NewButton(box.transform, "Oyunu Baştan Başlat", new Vector2(0f, -115f), RestartGame);
        TMP_Text hint = NewText(box.transform, "ESC ile devam et", 20f,
                                new Vector2(0f, -200f), new Vector2(520f, 40f));
        hint.color = new Color(1f, 1f, 1f, 0.6f);

        panel.SetActive(false);
    }

    private static void NewButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(label);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(440f, 76f);
        Image img = go.AddComponent<Image>();
        img.color = new Color(1f, 0.55f, 0.1f);
        Button button = go.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.8f, 0.5f);
        colors.pressedColor = new Color(0.8f, 0.4f, 0.05f);
        button.colors = colors;
        button.onClick.AddListener(onClick);
        TMP_Text text = NewText(go.transform, label, 30f, Vector2.zero, rt.sizeDelta);
        text.color = new Color(0.15f, 0.07f, 0f);
        text.fontStyle = FontStyles.Bold;
    }

    private static TMP_Text NewText(Transform parent, string value, float size, Vector2 pos, Vector2 box)
    {
        GameObject go = new GameObject("Yazi");
        go.transform.SetParent(parent, false);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        RectTransform rt = text.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        text.text = value;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
