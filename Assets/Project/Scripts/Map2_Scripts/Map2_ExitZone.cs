using UnityEngine;

public class Map2_ExitZone : MonoBehaviour
{
    // the Round ends the map and pays the bonuses
    [SerializeField] private Map2_Round round;

    void Start()
    {
        if (round == null) Debug.LogError(name + ": the Round slot is empty");
    }

    void OnTriggerEnter(Collider other)
    {
        if (round == null) return;

        // Who? only something that carries a fruit bag - the player
        Map2_FruitBag bag = other.GetComponent<Map2_FruitBag>();
        if (bag == null) return;

        // Act: the map is done (the Round makes sure it ends only once)
        round.ExitReached(bag.Count(Map2_FruitType.Orange));
    }
}
