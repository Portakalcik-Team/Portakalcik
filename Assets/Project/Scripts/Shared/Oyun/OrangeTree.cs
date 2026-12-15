using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Portakal ağacı: oyuncu yanındayken E (Interact) basılı tutulunca hasat edilir,
/// verimi ortak stoka (PortakalcikSession) eklenir. Her ağaç bir kez verir.
/// Verim tasarım dökümanındaki seviye tablosundan gelir; korunan ağaçta bekçiyi öldürmenin bedeli + 2'dir.
/// Ortak ağaç modeli giydirildiyse (Tools/Portakalcik/Sahnedeki Ağaçlara Modeli Giydir) E basılıyken ağaç sallanır,
/// hasatta portakallar tek tek dalından düşüp kaybolur. Portakallar Fruits / DropFruit / SetFruitVisible ile de yönetilebilir.
/// </summary>
public class OrangeTree : MonoBehaviour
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

    private static OrangeTree prompting;   // ipucu şu an hangi ağaç için gösteriliyor
    private InputAction interact;
    private float progress;
    private bool harvested;
    private readonly HashSet<Transform> falling = new HashSet<Transform>();
    private Quaternion modelRotation;

    void Start()
    {
        interact = InputSystem.actions != null ? InputSystem.actions.FindAction("Interact") : null;
        if (model != null) modelRotation = model.localRotation;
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
        PortakalcikLevel level = PortakalcikLevel.Current;
        if (harvested || level == null || !level.Running || level.Player == null) return;

        Vector3 offset = level.Player.transform.position - transform.position;
        offset.y = 0f;
        GameHUD hud = level.GetComponent<GameHUD>();
        if (offset.magnitude > reach)
        {
            progress = 0f;
            if (model != null) model.localRotation = modelRotation;
            if (prompting == this)
            {
                prompting = null;
                if (hud != null) hud.HidePrompt();
            }
            return;
        }

        bool holding = interact != null ? interact.IsPressed() : Keyboard.current != null && Keyboard.current.eKey.isPressed;
        progress = holding ? progress + Time.deltaTime : 0f;
        if (model != null)   // silkelenen ağaç: basılı tuttukça sallanma artar
            model.localRotation = modelRotation * Quaternion.Euler(Mathf.Sin(Time.time * 31f) * shake * progress / holdTime, 0f,
                                                                    Mathf.Sin(Time.time * 23f) * shake * progress / holdTime);
        prompting = this;
        if (hud != null) hud.ShowPrompt("Hasat için [E] basılı tut  +" + yield + " portakal", progress / holdTime);

        if (progress >= holdTime) Harvest(hud);
    }

    private void Harvest(GameHUD hud)
    {
        harvested = true;
        PortakalcikSession.AddOranges(yield);
        if (prompting == this)
        {
            prompting = null;
            if (hud != null) hud.HidePrompt();
        }
        if (model != null) model.localRotation = modelRotation;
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
