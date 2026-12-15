using UnityEngine;
public class Map2_FruitPickup : MonoBehaviour
{
    // the Round keeps the score now
    [SerializeField] private Map2_Round round;
    // the celebration: sparks at the fruit, a rising "+5" in front of us
    [SerializeField] private ParticleSystem burstPrefab;
    [SerializeField] private Map2_Popup popupPrefab;

    void Start()
    {
        if (round == null) Debug.LogError(name + ": the Round slot is empty - run Tools > Map 2 > W07 Setup");
    }

    // Stay, not Enter: fruit regrows, and the player may already stand under the tree when it does
    void OnTriggerStay(Collider other)
    {
        if (round == null) return;   // not wired: pay nothing (Start already said so)

        // Who? only something that carries a fruit bag - the player
        Map2_FruitBag bag = other.GetComponent<Map2_FruitBag>();
        if (bag == null) return;

        // does a fruit hang on this tree right now? (the spawner grows a new one later)
        Map2_Fruit fruit = GetComponentInChildren<Map2_Fruit>();
        if (fruit == null) return;

        // Act: the fruit into the bag, its points to the Round, then remove it from the tree
        bag.Add(fruit.Data());
        round.AddPoints(fruit.Data().Points());
        Celebrate(fruit, other);
        Destroy(fruit.gameObject);
    }

    void Celebrate(Map2_Fruit fruit, Collider player)
    {
        Map2_FruitData data = fruit.Data();
        Vector3 spot = fruit.transform.position;

        // the player's own speaker plays it
        AudioSource voice = player.GetComponent<AudioSource>();
        if (voice != null && data.PickSound() != null) voice.PlayOneShot(data.PickSound());

        if (burstPrefab != null)
        {
            ParticleSystem burst = Instantiate(burstPrefab, spot, Quaternion.identity);
            ParticleSystem.MainModule main = burst.main;
            main.startColor = data.BurstColor();
            burst.Emit(data.BurstCount());
        }

        if (popupPrefab != null)
        {
            Map2_Popup popup = Instantiate(popupPrefab, InFrontOfUs(spot), Quaternion.identity);
            if (data.Points() > 0)
            {
                popup.Show("+" + data.Points());
            }
            else
            {
                // no points = ammo: say how many, in smaller letters
                popup.transform.localScale = Vector3.one * 0.6f;
                popup.Show("+" + data.Amount() + " tangerines");
            }
        }
    }

    // on the line from our eyes to the fruit, close enough that the trunk can't hide it
    Vector3 InFrontOfUs(Vector3 spot)
    {
        Vector3 eyes = Camera.main.transform.position;
        Vector3 line = spot - eyes;
        float distance = Mathf.Min(line.magnitude, 1.2f);
        if (Physics.Raycast(eyes, line, out RaycastHit hit, distance, ~0, QueryTriggerInteraction.Ignore))
            distance = hit.distance * 0.9f;
        return eyes + line.normalized * distance;
    }
}
