using UnityEngine;
using TMPro;

// W11: Zamanı gelen dalgayı kapılardan gönderir; ekranda ve sesle haber verir.
public class Map5WaveSpawner : MonoBehaviour
{
    // neyi kopyalayacağız, nerede çıkacaklar, nerede gezecekler
    [SerializeField] private Map5Enemy enemyPrefab;
    [SerializeField] private Transform[] gates;
    [SerializeField] private Transform[] patrolPoints;
    // zorluk eğrisi: her satır bir dalga
    [SerializeField] private Map5Wave[] waves;
    // uyarı: ekranda bir yazı ve bir ses
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private AudioClip warnSound;

    private AudioSource speaker;
    private float clock;   // tur başladığından beri geçen saniye
    private int next;      // sıradaki dalga (0 = ilk dalga)

    void Start()
    {
        speaker = GetComponent<AudioSource>();
        waveText.text = "";   // henüz dalga yok
    }

    void Update()
    {
        clock += Time.deltaTime;
        if (next >= waves.Length) return;              // bütün dalgalar çıktı
        if (clock < waves[next].startTime) return;     // daha zamanı gelmedi

        SpawnWave(waves[next]);
        next++;
        // oyuncuya haber ver: kaçıncı dalga
        waveText.text = "Dalga " + next + "/" + waves.Length;
        speaker.PlayOneShot(warnSound);
    }

    // Düşmanları sırayla kapılardan çıkar
    void SpawnWave(Map5Wave wave)
    {
        for (int i = 0; i < wave.count; i++)
        {
            // kapı 0, 1, 2, sonra yine 0...
            Transform gate = gates[i % gates.Length];
            Map5Enemy enemy = Instantiate(enemyPrefab, gate.position,
                                          gate.rotation);
            enemy.Setup(patrolPoints, wave.speed);
        }
    }
}
