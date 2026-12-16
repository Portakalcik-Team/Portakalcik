using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

// AI NOTU: Map4'e özel (ortak değil). Kendi haritanda ağaç istersen kopyala, önekini değiştir; hasat edilen
//          portakalı kendi oturum sınıfına ekle. Model kurulumu: Tools → Map4 → Sahnedeki Ağaçlara Modeli Giydir.
/// <summary>
/// Portakal ağacı: oyuncu yanındayken E (Interact) basılı tutulunca hasat edilir,
/// verimi oyuncunun stoğuna (M4Session) eklenir. Her ağaç bir kez verir.
/// Verim tasarım dökümanındaki seviye tablosundan gelir; korunan ağaçta bekçiyi öldürmenin bedeli + 2'dir.
/// Ağaç modeli giydirildiyse (Tools/Map4/Sahnedeki Ağaçlara Modeli Giydir) E basılıyken ağaç sallanır,
/// hasatta portakallar tek tek dalından düşüp kaybolur. Portakallar Fruits / DropFruit / SetFruitVisible ile de yönetilebilir.
/// Sesler (isteğe bağlı): yanına gelince rüzgârda yaprak hışırtısı, portakal dalından koparken çatırtı, yere düşünce tok ses.
/// </summary>
public class M4OrangeTree : MonoBehaviour
{
    [SerializeField] private int yield = 5;
    [Tooltip("Sadece bilgi: bu ağaca bir canavarın koridorundan geçmeden ulaşılamıyor.")]
    [SerializeField] private bool guarded;
    [SerializeField] private float reach = 2.8f;      // oyuncunun gövde ortasından ağaca yatay mesafe (m)
    [SerializeField] private float holdTime = 1f;     // E kaç saniye basılı tutulmalı
    [SerializeField] private Color harvestedTint = new Color(0.45f, 0.4f, 0.3f);   // model yoksa toplanmış ağaç solar

    [Header("Model (giydirme menüsü doldurur)")]
    [SerializeField] private Transform model;                 // ağacın görünen modeli, zemin seviyesinde
    [SerializeField] private Transform[] fruits;              // ağaçtaki portakallar (her biri kendi merkezinde)
    [SerializeField] private float dropInterval = 0.03f;      // hasatta portakallar arası süre
    [SerializeField] private float shake = 2.5f;              // E basılıyken sallanma açısı (derece)

    [Header("Sesler (boş bırakılabilir)")]
    [SerializeField] private AudioClip rustleLoop;            // rüzgârda yaprak hışırtısı, döngü
    [SerializeField] private float rustleVolume = 0.6f;
    [SerializeField] private float rustleDistance = 7f;       // bu mesafeden uzakta duyulmaz
    [SerializeField] private AudioClip[] snapClips;           // portakal dalından koparken
    [SerializeField] private AudioClip[] landClips;           // portakal yere düşünce
    [SerializeField] private AudioMixerGroup output;          // haritanın SFX grubu

    public int Yield => yield;
    public bool Guarded => guarded;
    public Transform[] Fruits => fruits;
    public bool Harvested => harvested;

    // Dalda duran (görünen, düşmemiş) portakal sayısı.
    public int FruitLeft
    {
        get
        {
            int left = 0;
            if (fruits != null) foreach (Transform f in fruits) if (f != null && f.gameObject.activeSelf && !falling.Contains(f)) left++;
            return left;
        }
    }

    private static M4OrangeTree prompting;   // ipucu şu an hangi ağaç için gösteriliyor
    private InputAction interact;
    private float progress;
    private bool harvested;
    private readonly HashSet<Transform> falling = new HashSet<Transform>();
    private Quaternion modelRotation;
    private AudioSource rustle, sfx;
    private int dropCount;

    void Start()
    {
        interact = InputSystem.actions != null ? InputSystem.actions.FindAction("Interact") : null;
        if (model != null) modelRotation = model.localRotation;
        Transform at = model != null ? model : transform;
        if (rustleLoop != null)
        {
            rustle = MakeSource(at, Vector3.up * 1.8f, rustleDistance);
            rustle.clip = rustleLoop;
            rustle.loop = true;
            rustle.volume = rustleVolume;
            rustle.time = Random.Range(0f, rustleLoop.length);   // ağaçlar aynı anda hışırdamasın
            rustle.Play();
        }
        if ((snapClips != null && snapClips.Length > 0) || (landClips != null && landClips.Length > 0))
            sfx = MakeSource(at, Vector3.up * 1.2f, 14f);
    }

    private AudioSource MakeSource(Transform parent, Vector3 offset, float maxDistance)
    {
        GameObject go = new GameObject("Ses");
        go.transform.SetParent(parent, false);
        go.transform.position = parent.position + offset;
        AudioSource src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 1f;                                  // 3B: yaklaştıkça artar
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 1.5f;
        src.maxDistance = maxDistance;
        src.dopplerLevel = 0f;
        src.outputAudioMixerGroup = output;
        return src;
    }

    private void PlayOne(AudioClip[] clips, float volume)
    {
        if (sfx == null || clips == null || clips.Length == 0) return;
        sfx.pitch = Random.Range(0.9f, 1.15f);
        sfx.PlayOneShot(clips[Random.Range(0, clips.Length)], volume);
    }

    // Dalda kalan ilk 'count' portakal görünür, gerisi gizlenir (ör. verime göre ağaç doluluğu).
    public void SetFruitVisible(int count)
    {
        if (fruits == null) return;
        for (int i = 0; i < fruits.Length; i++)
            if (fruits[i] != null && !falling.Contains(fruits[i])) fruits[i].gameObject.SetActive(i < count);
    }

    // Tek bir portakalı dalından düşürür; yere değip seker, sonra küçülüp kaybolur.
    public void DropFruit(int index)
    {
        if (fruits == null || index < 0 || index >= fruits.Length) return;
        Transform fruit = fruits[index];
        if (fruit == null || !fruit.gameObject.activeSelf || falling.Contains(fruit)) return;
        StartCoroutine(Fall(fruit));
    }

    void Update()
    {
        M4Level level = M4Level.Current;
        if (harvested || level == null || !level.Running || level.Player == null) return;

        Vector3 offset = level.Player.transform.position - transform.position;
        offset.y = 0f;
        M4GameHUD hud = level.GetComponent<M4GameHUD>();
        if (offset.magnitude > reach)
        {
            progress = 0f;
            if (model != null) model.localRotation = modelRotation;
            if (rustle != null) rustle.volume = rustleVolume;
            if (prompting == this)
            {
                prompting = null;
                if (hud != null) hud.HidePrompt();
            }
            return;
        }

        bool holding = interact != null ? interact.IsPressed() : Keyboard.current != null && Keyboard.current.eKey.isPressed;
        progress = holding ? progress + Time.deltaTime : 0f;
        if (rustle != null) rustle.volume = rustleVolume * (1f + progress / holdTime);   // silkelenen ağaç daha çok hışırdar
        if (model != null)   // silkelenen ağaç: basılı tuttukça sallanma artar
            model.localRotation = modelRotation * Quaternion.Euler(Mathf.Sin(Time.time * 31f) * shake * progress / holdTime, 0f,
                                                                    Mathf.Sin(Time.time * 23f) * shake * progress / holdTime);
        prompting = this;
        if (hud != null) hud.ShowPrompt("Hasat için [E] basılı tut  +" + yield + " portakal", progress / holdTime);

        if (progress >= holdTime) Harvest(hud);
    }

    private void Harvest(M4GameHUD hud)
    {
        harvested = true;
        M4Session.AddOranges(yield);
        if (prompting == this)
        {
            prompting = null;
            if (hud != null) hud.HidePrompt();
        }
        if (model != null) model.localRotation = modelRotation;
        if (rustle != null) rustle.volume = rustleVolume;
        if (fruits != null && fruits.Length > 0) StartCoroutine(DropAll());
        else foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.material.color = harvestedTint;
    }

    private IEnumerator DropAll()
    {
        for (int i = 0; i < fruits.Length; i++)
        {
            DropFruit(i);
            yield return new WaitForSeconds(dropInterval);
        }
    }

    private IEnumerator Fall(Transform fruit)
    {
        falling.Add(fruit);
        bool loud = dropCount++ % 3 == 0;                           // 55 portakalın hepsi ses çıkarsa gürültü olur
        if (loud) PlayOne(snapClips, 0.8f);
        float radius = 0.06f * fruit.lossyScale.y;
        float ground = (model != null ? model.position.y : transform.position.y) + radius;
        Vector3 velocity = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0f, 0.5f), Random.Range(-0.6f, 0.6f));
        Vector3 spin = Random.onUnitSphere * 360f;
        int bounces = 0;
        while (bounces < 2)
        {
            velocity += Physics.gravity * Time.deltaTime;
            Vector3 p = fruit.position + velocity * Time.deltaTime;
            if (p.y <= ground)
            {
                p.y = ground;
                velocity = new Vector3(velocity.x * 0.5f, -velocity.y * 0.35f, velocity.z * 0.5f);
                if (bounces == 0 && loud) PlayOne(landClips, 0.7f);
                bounces++;
            }
            fruit.position = p;
            fruit.Rotate(spin * Time.deltaTime, Space.World);
            yield return null;
        }

        yield return new WaitForSeconds(0.6f);
        Vector3 size = fruit.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
        {
            fruit.localScale = size * (1f - t);
            yield return null;
        }
        fruit.gameObject.SetActive(false);
        fruit.localScale = size;
        falling.Remove(fruit);
    }
}
