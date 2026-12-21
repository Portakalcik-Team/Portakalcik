using UnityEngine;
public enum Map2_FruitType { Lemon, Tangerine, Orange }   // dropdown in the Inspector
public class Map2_FruitBag : MonoBehaviour
{
    // shown in the Inspector, so you can watch them grow in Play mode
    [SerializeField] private int lemons = 0;       // not on Map 2 any more: other maps still add them
    [SerializeField] private int tangerines = 0;   // not on Map 2 any more
    [SerializeField] private int oranges = 0;      // ammo, and points at the exit

    // the trees call this - and other maps too (Map 4), so keep it as it is
    public void Add(Map2_FruitType type, int amount)
    {
        if (type == Map2_FruitType.Lemon) lemons += amount;
        else if (type == Map2_FruitType.Tangerine) tangerines += amount;
        else oranges += amount;
        Debug.Log("+" + amount + " " + type);
        Debug.Log("Bag: " + lemons + " lemon / " + tangerines + " tangerine / " + oranges + " orange");
    }

    // Map2_PlayerThrow takes one orange per throw; false = there is none left
    public bool TakeOne(Map2_FruitType type)
    {
        if (Count(type) <= 0) return false;
        if (type == Map2_FruitType.Lemon) lemons--;
        else if (type == Map2_FruitType.Tangerine) tangerines--;
        else oranges--;
        return true;
    }

    public int Count(Map2_FruitType type)
    {
        if (type == Map2_FruitType.Lemon) return lemons;
        if (type == Map2_FruitType.Tangerine) return tangerines;
        return oranges;
    }
}
