using UnityEngine;

// Every tree gives its fruit once. Only the tree at the start helps again when we have nothing left to throw.
public class Map2_FruitSpawner : MonoBehaviour
{
    [SerializeField] private Map2_Fruit fruitPrefab;     // what grows on this tree
    [SerializeField] private Transform fruitPoint;       // where it hangs
    [SerializeField] private bool regrowsWhenEmpty;      // true = grows again, but only for an empty bag
    [SerializeField] private float regrowTime = 20f;     // seconds with an empty bag until the new fruit
    private Map2_FruitBag bag;
    private float timer;                                 // seconds left until the next fruit

    void Start()
    {
        bag = GameObject.FindWithTag("Player").GetComponent<Map2_FruitBag>();
        timer = regrowTime;
    }

    void Update()
    {
        if (!regrowsWhenEmpty) return;

        // still something to throw, or a fruit on the tree? then the wait starts over
        if (bag.Count(fruitPrefab.Data().Type()) > 0 || GetComponentInChildren<Map2_Fruit>() != null)
        {
            timer = regrowTime;
            return;
        }

        // count down: a little less time left every frame
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        // time is up: a new fruit at the fruit point, as its child
        Instantiate(fruitPrefab, fruitPoint);
    }
}
