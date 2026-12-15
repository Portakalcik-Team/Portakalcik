using UnityEngine;

public class Map0PlayerCarry : MonoBehaviour
{
    [SerializeField] private Transform carryPoint; // başın üstündeki nokta

    private Map0Cargo carried; // null = eller boş
    private Rigidbody rb;      // oyuncunun gövdesi
    private float baseMass;    // eller boşken kütlesi
    private Map0PlayerAnimator anim; // taşımayı gösterir

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        baseMass = rb.mass;
        anim = GetComponent<Map0PlayerAnimator>();
    }

    public bool IsCarrying()
    {
        return carried != null;
    }

    // oyuncu bir trigger'a girince çalışır
    void OnTriggerEnter(Collider other)
    {
        Map0Cargo cargo = other.GetComponent<Map0Cargo>();
        if (cargo == null) return;           // kargo değil
        if (IsCarrying()) return;            // eller dolu
        if (!cargo.CanBePickedUp()) return;  // az önce düştü

        carried = cargo;
        cargo.PickUp(carryPoint);
        rb.mass = baseMass + cargo.Weight(); // ağır oyuncu
        if (anim != null) anim.SetCarrying(true);
    }

    // tehlikeler bunu çağırır
    public void DropCargo()
    {
        if (!IsCarrying()) return;

        carried.Drop();
        carried = null;
        rb.mass = baseMass; // yine hafif
        if (anim != null) anim.SetCarrying(false);
    }

    // teslim alanı bunu çağırır
    public Map0Cargo HandOver()
    {
        Map0Cargo cargo = carried;
        carried = null; // eller yine boş
        rb.mass = baseMass;
        if (anim != null) anim.SetCarrying(false);
        return cargo;
    }
}
