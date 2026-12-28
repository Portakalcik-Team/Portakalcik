using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// On a monster: oranges take its health; at 0 it is gone, pays its points and the door it guards opens.
public class Map2_MonsterHealth : MonoBehaviour
{
    // the balance sheet, level 2: Thorn Beetle 7, Shadow Bat 10
    [SerializeField] private int health = 7;
    [SerializeField] private int pointsPerHealth = 10;   // a bigger monster pays more
    [SerializeField] private Map2_Round round;           // keeps the score
    [SerializeField] private Map2_Door door;             // the shortcut it guards
    [SerializeField] private AudioClip hurtSound;
    [SerializeField] private AudioClip dieSound;
    [SerializeField] private ParticleSystem burstPrefab;
    [SerializeField] private Map2_Popup popupPrefab;     // shows the health that is left
    [SerializeField] private Color flashColor = new Color(1f, 0.25f, 0.15f);

    private int points;   // what it pays when it dies
    private AudioSource voice;
    private Renderer[] looks;
    private MaterialPropertyBlock flash;

    void Start()
    {
        points = health * pointsPerHealth;
        voice = GetComponent<AudioSource>();
        if (voice == null)   // the thorn beetles came without one: hurt/die sounds would throw and freeze the game
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1f;   // 3D, like the bat
            voice.maxDistance = 25f;
        }
        looks = GetComponentsInChildren<Renderer>();
        flash = new MaterialPropertyBlock();
        flash.SetColor("_BaseColor", flashColor);
    }

    // the thrown fruit calls this
    public void Hurt(int damage, Vector3 spot)
    {
        if (health <= 0) return;   // already dying
        health = Mathf.Max(health - damage, 0);

        // far away = bigger, so we can still read it
        Map2_Popup popup = Instantiate(popupPrefab, spot + Vector3.up * 0.5f, Quaternion.identity);
        float distance = Vector3.Distance(spot, Camera.main.transform.position);
        popup.transform.localScale = Vector3.one * Mathf.Max(1f, distance * 0.6f);
        popup.Show(health > 0 ? health + " HP" : "+" + points);

        if (health > 0)
        {
            voice.PlayOneShot(hurtSound);
            StartCoroutine(Flash());
        }
        else
        {
            StartCoroutine(Die());
        }
    }

    // red for a moment
    IEnumerator Flash()
    {
        foreach (Renderer look in looks) look.SetPropertyBlock(flash);
        yield return new WaitForSeconds(0.12f);
        foreach (Renderer look in looks) look.SetPropertyBlock(null);
    }

    IEnumerator Die()
    {
        // from now on it can't hurt, walk, call or block the way
        foreach (Collider part in GetComponentsInChildren<Collider>()) part.enabled = false;
        // not every monster has all of these (the beetles have no voice)
        Map2_Enemy enemy = GetComponent<Map2_Enemy>();
        if (enemy != null) enemy.enabled = false;
        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        if (agent != null) agent.enabled = false;
        Map2_MonsterVoice monsterVoice = GetComponent<Map2_MonsterVoice>();
        if (monsterVoice != null) monsterVoice.enabled = false;
        foreach (Renderer look in looks) look.SetPropertyBlock(flash);

        voice.PlayOneShot(dieSound);
        ParticleSystem burst = Instantiate(burstPrefab, transform.position, Quaternion.identity);
        ParticleSystem.MainModule main = burst.main;
        main.startColor = flashColor;
        burst.Emit(50);
        round.AddPoints(points);
        if (door != null) door.Open();

        // shrink to nothing, then wait until the sound is over
        Vector3 size = transform.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
        {
            transform.localScale = size * (1f - t);
            yield return null;
        }
        foreach (Renderer look in looks) look.enabled = false;
        yield return new WaitForSeconds(1f);
        Destroy(gameObject);
    }
}
