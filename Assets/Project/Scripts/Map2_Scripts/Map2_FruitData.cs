using UnityEngine;

// adds Portakalcik > Map 2 > Fruit Data to the Create menu
[CreateAssetMenu(menuName = "Portakalcik/Map 2/Fruit Data")]
public class Map2_FruitData : ScriptableObject
{
    [SerializeField] private Map2_FruitType type;           // which counter in the bag goes up

    // how the game answers a pick
    [SerializeField] private AudioClip pickSound;
    [SerializeField] private int burstCount = 10;           // how many sparks fly
    [SerializeField] private Color burstColor = Color.yellow;

    // other scripts may read them, never change them
    public Map2_FruitType Type()
    {
        return type;
    }

    public AudioClip PickSound()
    {
        return pickSound;
    }

    public int BurstCount()
    {
        return burstCount;
    }

    public Color BurstColor()
    {
        return burstColor;
    }
}
