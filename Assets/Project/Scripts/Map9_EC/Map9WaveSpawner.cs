using UnityEngine;
using TMPro;

// Seviye 9: hırsızları dalga dalga, üç kapıdan gönderir — zorluk eğrisi Inspector'da (Hafta 11)
public class Map9WaveSpawner : MonoBehaviour
{
    // neyi kopyalar, kopyalar nerede çıkar, nerede devriye gezer
    [SerializeField] private Map9Enemy enemyPrefab;
    [SerializeField] private Transform[] gates;
    [SerializeField] private Transform[] patrolPoints;
    // zorluk eğrisi: her dalga bir satır
    [SerializeField] private Map9Wave[] waves;
    // uyarı: HUD'da bir satır ve bir ses
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private AudioClip warnSound;

    private AudioSource speaker;
    private float clock;   // tur başlayalı kaç saniye oldu
    private int next;      // sıradaki dalga: 0 = ilki
    private int spawned;   // şimdiye kadar çıkan hırsız: sıradaki kapıyı seçer

    void Start()
    {
        speaker = GetComponent<AudioSource>();
        waveText.text = "";   // henüz dalga yok
    }

    void Update()
    {
        clock += Time.deltaTime;   // tur bitince (timeScale 0) bu saat de durur
        if (next >= waves.Length) return;              // bütün dalgalar çıktı
        if (clock < waves[next].startTime) return;     // vakti gelmedi

        SpawnWave(waves[next]);
        next++;
        // oyuncuya söyle: kaçıncı dalga, kaç dalgadan
        waveText.text = "Dalga " + next + "/" + waves.Length;
        speaker.PlayOneShot(warnSound);
    }

    // count kadar hırsız, her biri sıradaki kapıdan
    void SpawnWave(Map9Wave wave)
    {
        for (int i = 0; i < wave.count; i++)
        {
            // kapı 0, 1, 2, 0, 1, 2 … sırayla — dalgalar arasında da devam eder,
            // böylece 1 + 2 + 2'lik eğride üç kapı da kullanılır
            Transform gate = gates[spawned % gates.Length];
            spawned++;
            Map9Enemy enemy = Instantiate(enemyPrefab, gate.position, gate.rotation);
            enemy.Setup(patrolPoints, wave.speed);
        }
    }
}
