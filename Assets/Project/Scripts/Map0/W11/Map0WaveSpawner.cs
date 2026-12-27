using UnityEngine;
using TMPro;

public class Map0WaveSpawner : MonoBehaviour
{
    [SerializeField] private Map0Enemy enemyPrefab;
    [SerializeField] private Transform[] gates;
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private Map0Wave[] waves;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private RectTransform waveBox;
    [SerializeField] private AudioClip warnSound;

    private AudioSource speaker;
    private float clock;   // geçen süre
    private int next;      // sıradaki dalga
    private int nextGate;  // sıradaki kapı (dalgalar arasında da devam eder)
    private float pulse;   // dalga yazısının büyüme efekti

    void Start()
    {
        speaker = GetComponent<AudioSource>();
        waveText.text = "Dalga 0/" + waves.Length;
        ShowCountdown();
    }

    void Update()
    {
        clock += Time.deltaTime;

        if (next < waves.Length && clock >= waves[next].startTime)
        {
            SpawnWave(waves[next]);
            next++;
            waveText.text = "Dalga " + next + "/" + waves.Length;
            speaker.PlayOneShot(warnSound);
            pulse = 1f;
        }

        ShowCountdown();

        pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 1.5f);
        waveBox.localScale = Vector3.one * (1f + 0.25f * pulse);
    }

    void ShowCountdown()
    {
        if (next >= waves.Length)
        {
            countdownText.text = "Son dalga!";
        }
        else
        {
            float remaining = waves[next].startTime - clock;
            countdownText.text = "Sonraki: " + Mathf.CeilToInt(remaining) + " sn";
        }
    }

    void SpawnWave(Map0Wave wave)
    {
        for (int i = 0; i < wave.count; i++)
        {
            Transform gate = gates[nextGate % gates.Length];
            nextGate++;
            Map0Enemy enemy = Instantiate(enemyPrefab, gate.position, gate.rotation);
            enemy.Setup(patrolPoints, wave.speed);
        }
    }
}
