using UnityEngine;

// On a monster with a 3D Audio Source: it calls out now and then, so we hear where it is.
public class Map2_MonsterVoice : MonoBehaviour
{
    [SerializeField] private AudioClip[] calls;
    [SerializeField] private float minWait = 2f;   // seconds between two calls
    [SerializeField] private float maxWait = 5f;

    private AudioSource voice;
    private float timer;

    void Start()
    {
        voice = GetComponent<AudioSource>();
        timer = Random.Range(0f, maxWait);   // not all monsters at once
    }

    void Update()
    {
        if (voice == null || calls.Length == 0) return;

        // the end screen stops time, so this clock stops too: no calls after the round
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        voice.PlayOneShot(calls[Random.Range(0, calls.Length)]);
        timer = Random.Range(minWait, maxWait);
    }
}
