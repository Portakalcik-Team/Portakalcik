using TMPro;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(AudioSource))]
public class M3WaveSpawner : MonoBehaviour
{
    [SerializeField] private M3Round round;
    [SerializeField] private M3PlayerCarry player;
    [SerializeField] private M3Enemy enemyPrefab;
    [SerializeField] private Transform[] gates;
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private M3Wave[] waves;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private AudioClip warnSound;

    private AudioSource speaker;
    private int nextWave;
    private int nextGate;
    private int lastSeconds = -1;

    void Start()
    {
        speaker = GetComponent<AudioSource>();
        waveText.alignment = TextAlignmentOptions.TopRight;
        waveText.rectTransform.sizeDelta = new Vector2(340, 112);
        waveText.text = "";
    }

    void Update()
    {
        if (Time.timeScale == 0f || nextWave >= waves.Length) return;
        if (round.Elapsed >= waves[nextWave].startTime)
        {
            SpawnWave(waves[nextWave]);
            nextWave++;
            speaker.PlayOneShot(warnSound);
            lastSeconds = -1;
        }

        if (nextWave == waves.Length)
        {
            waveText.text = $"Dalga {nextWave}/{waves.Length}";
            return;
        }

        int seconds = Mathf.CeilToInt(waves[nextWave].startTime - round.Elapsed);
        if (seconds == lastSeconds) return;
        lastSeconds = seconds;
        string title = nextWave == 0 ? "1. dalga" : $"Dalga {nextWave}/{waves.Length}";
        string timer = nextWave == 0 ? $"{seconds} sn sonra" : $"Sonraki dalga: {seconds} sn";
        if (seconds <= 5) timer = $"<b><color=#8D280F>{timer}</color></b>";
        waveText.text = $"{title}\n<size=65%>{timer}</size>";
    }

    private void SpawnWave(M3Wave wave)
    {
        for (int i = 0; i < wave.count; i++)
        {
            // Kapı sırası dalgalar arasında devam eder.
            Transform gate = gates[nextGate++ % gates.Length];
            if (!NavMesh.SamplePosition(gate.position, out var hit, 1f, NavMesh.AllAreas))
            {
                Debug.LogError(gate.name + " NavMesh dışında.", gate);
                continue;
            }
            var enemy = Instantiate(enemyPrefab, hit.position + Vector3.up, gate.rotation, transform);
            // İlk dalga yalnızca avcı. Sonraki dalgalarda son düşman nöbetçi.
            bool isGuard = nextWave > 0 && i == wave.count - 1;
            enemy.Setup(patrolPoints, wave.speed, player, isGuard);
        }
    }
}
