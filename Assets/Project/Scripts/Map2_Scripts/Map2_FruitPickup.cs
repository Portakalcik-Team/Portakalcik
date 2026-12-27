using UnityEngine;
public class Map2_FruitPickup : MonoBehaviour
{
    [SerializeField] private int amount = 3;   // how many oranges this tree gives
    // the celebration: sparks at the fruit, a rising "+3 oranges" in front of us
    [SerializeField] private ParticleSystem burstPrefab;
    [SerializeField] private Map2_Popup popupPrefab;

    // Stay, not Enter: fruit can regrow, and the player may already stand under the tree when it does
    void OnTriggerStay(Collider other)
    {
        // Who? only something that carries a fruit bag - the player
        Map2_FruitBag bag = other.GetComponent<Map2_FruitBag>();
        if (bag == null) return;

        // does a fruit hang on this tree right now?
        Map2_Fruit fruit = GetComponentInChildren<Map2_Fruit>();
        if (fruit == null) return;

        // Act: the oranges into the bag, then remove the fruit from the tree
        bag.Add(fruit.Data().Type(), amount);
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
            popup.transform.localScale = Vector3.one * 0.6f;
            popup.Show("+" + amount + " oranges");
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
