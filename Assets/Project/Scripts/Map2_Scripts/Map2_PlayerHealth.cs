using UnityEngine;
using TMPro;

// On the Player: 100 health. Monsters take it; at 0 the round is over.
public class Map2_PlayerHealth : MonoBehaviour
{
    [SerializeField] private int health = 100;
    [SerializeField] private Map2_Round round;
    [SerializeField] private TMP_Text healthText;                          // on the HUD
    [SerializeField] private int lowHealth = 30;                           // from here on the text is red
    [SerializeField] private Color lowColor = new Color(1f, 0.3f, 0.2f);

    // level transition (Map2_LevelFlow): health carried between maps
    public int Health
    {
        get { return health; }
        set { health = Mathf.Clamp(value, 0, 100); ShowHud(); }
    }

    void Start()
    {
        ShowHud();
    }

    // Map2_MonsterHit calls this
    public void Hurt(int damage)
    {
        if (health <= 0) return;   // already dead
        health = Mathf.Max(health - damage, 0);
        ShowHud();
        if (health == 0) round.PlayerDied();
    }

    void ShowHud()
    {
        healthText.text = "Health " + health;
        if (health <= lowHealth) healthText.color = lowColor;
    }
}
