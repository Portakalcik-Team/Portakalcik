using UnityEngine;

// Map3 W03: oyuncuya eklenir, ayni anda tek kargo tasir.
public class M3PlayerCarry : MonoBehaviour
{
    [SerializeField] private Transform carryPoint;  // oyuncunun TasimaNoktasi cocugu
    [SerializeField] private AudioClip pickupSound;
    private AudioSource voice;
    private M3Cargo carried;                      // null = eller bos
    private Rigidbody rb;
    private float baseMass;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        baseMass = rb.mass;
        voice = GetComponent<AudioSource>();
    }

    public bool IsCarrying()
    {
        return carried != null;
    }

    // oyuncu bir trigger'a girince
    void OnTriggerEnter(Collider other)
    {
        M3Cargo cargo = other.GetComponent<M3Cargo>();
        if (cargo == null) return;               // kargo degil
        if (IsCarrying()) return;                // eller dolu
        if (!cargo.CanBePickedUp()) return;      // az once birakildi

        carried = cargo;
        cargo.PickUp(carryPoint);
        rb.mass = baseMass + cargo.Weight();
        if (voice != null && pickupSound != null)
        {
            voice.pitch = Random.Range(0.9f, 1.1f);
            voice.PlayOneShot(pickupSound, 0.7f);
        }
    }

    // tehlike ve E tusu cagirir
    public void DropCargo()
    {
        if (!IsCarrying()) return;
        carried.Drop();
        carried = null;
        rb.mass = baseMass;
    }

    // teslim alani cagirir
    public M3Cargo HandOver()
    {
        M3Cargo cargo = carried;
        carried = null;   // eller bos
        rb.mass = baseMass;
        return cargo;
    }
}
