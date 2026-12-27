using UnityEngine;
using UnityEngine.InputSystem;

// Seviye 9: portakal ağacı — yanında E'yi basılı tut, portakallar tek tek stoğa girer (döküman 2.1, 2.2)
// Tek meyve portakal: verim tasarımda sabit (serbest ağaçlar 9–10, korunan ağaçlar bekçinin portakalı + 2)
public class Map9FruitTree : MonoBehaviour
{
    [SerializeField] private int amount = 9;             // bu ağacın verimi
    [SerializeField] private bool guarded;               // korunan ağaç mı (bilgi: bekçiyi öldürmeden ulaşılmaz)
    [SerializeField] private GameObject visual;          // ağacın üstünde dönen portakal: dolu olduğunu gösterir
    [SerializeField] private GameObject[] fruits;        // taçtaki portakallar: toplandıkça kaybolur
    [SerializeField] private float perOrange = 0.15f;    // E basılıyken her portakal kaç saniye
    [SerializeField] private AudioClip pickSound;

    private int left;
    private float timer;
    private bool playerNear;
    private InputAction interact;
    private AudioSource speaker;

    public bool Guarded { get { return guarded; } }

    void Start()
    {
        left = amount;
        interact = InputSystem.actions.FindAction("Interact");
        speaker = GetComponent<AudioSource>();
        ShowFruits();
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<Map9Health>() != null) playerNear = true;
    }

    void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<Map9Health>() != null) playerNear = false;
    }

    void Update()
    {
        if (!playerNear || left <= 0 || Time.timeScale == 0f) { timer = 0f; return; }

        bool holding = interact.IsPressed();
        if (holding) timer += Time.deltaTime;
        else timer = 0f;
        if (Map9Hud.Current != null)
            Map9Hud.Current.ShowPrompt(holding ? "Topluyorsun…  " + left + " portakal" : "[E] basılı tut · " + left + " portakal", timer / perOrange);
        if (timer < perOrange) return;

        // bir portakal düştü
        timer = 0f;
        left--;
        Map9Session.AddOranges(1);
        if (speaker != null && pickSound != null)
        {
            speaker.pitch = 0.9f + 0.4f * (1f - left / (float)amount);   // doldukça incelir
            speaker.PlayOneShot(pickSound, 0.6f);
        }
        ShowFruits();
        if (left == 0 && Map9Round.Current != null) Map9Round.Current.TreeEmptied();
    }

    // taçtaki portakal sayısı kalanla orantılı; boşalınca üstteki işaret de kaybolur
    private void ShowFruits()
    {
        if (fruits != null)
        {
            int show = Mathf.CeilToInt(fruits.Length * left / (float)Mathf.Max(1, amount));
            for (int i = 0; i < fruits.Length; i++)
                if (fruits[i] != null) fruits[i].SetActive(i < show);
        }
        if (visual != null) visual.SetActive(left > 0);
    }
}
