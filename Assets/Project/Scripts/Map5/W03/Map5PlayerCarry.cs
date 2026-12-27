using UnityEngine;

// Oyuncu kargoya değince kargoyu başının üstüne alır.
// W06: ağır kargo oyuncuyu da ağırlaştırır (zıplaması zayıflar).
// W10: kargo alınca kısa bir ses çalar.
public class Map5PlayerCarry : MonoBehaviour
{
    [SerializeField] private Transform carryPoint;   // başın üstündeki nokta
    [SerializeField] private AudioClip pickupSound;  // W10: kargo alma sesi

    private Map5Cargo carried;    // null = eller boş
    private Rigidbody rb;         // W06: oyuncunun gövdesi
    private float baseMass;       // W06: eller boşken kütlesi
    private Map5PlayerMove move;  // W11: ağır kargoda yavaşlatmak için
    private AudioSource voice;    // W10: oyuncunun hoparlörü

    void Start()
    {
        // W06: gövdeyi bir kere bul, boş eldeki kütleyi hatırla
        rb = GetComponent<Rigidbody>();
        baseMass = rb.mass;
        move = GetComponent<Map5PlayerMove>();   // W11
        voice = GetComponent<AudioSource>();   // W10: hoparlörü bul
    }

    public bool IsCarrying()
    {
        return carried != null;
    }

    // Oyuncu bir trigger'a girince çalışır
    void OnTriggerEnter(Collider other)
    {
        Map5Cargo cargo = other.GetComponent<Map5Cargo>();
        if (cargo == null) return;          // kargo değil
        if (IsCarrying()) return;           // eller dolu
        if (!cargo.CanBePickedUp()) return; // az önce bırakıldı

        carried = cargo;
        cargo.PickUp(carryPoint);
        rb.mass = baseMass + cargo.Weight();   // W06: ağır kargo = ağır oyuncu
        move.SetCarrySpeed(cargo.CarrySpeed());   // W11: ağır kargo = yavaş oyuncu
        voice.PlayOneShot(pickupSound);        // W10: kısa bir "blip"
    }

    // Tehlikeler, canavar ve E tuşu bunu çağırır
    public void DropCargo()
    {
        if (!IsCarrying()) return;

        carried.Drop();
        carried = null;
        rb.mass = baseMass;   // W06: yine hafif
        move.SetCarrySpeed(1f);   // W11: yine hızlı
    }

    // Teslim alanı bunu çağırır
    public Map5Cargo HandOver()
    {
        Map5Cargo cargo = carried;
        carried = null;       // eller yine boş
        rb.mass = baseMass;   // W06: yine hafif
        move.SetCarrySpeed(1f);   // W11: yine hızlı
        return cargo;
    }
}
