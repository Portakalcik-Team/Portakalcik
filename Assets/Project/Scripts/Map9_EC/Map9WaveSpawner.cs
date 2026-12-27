using UnityEngine;
using TMPro;

// Seviye 9: dalgalar — vakti gelen dalgayı kapılardan sırayla çıkarır, HUD'a yazar, çan çalar (Hafta 11)
public class Map9WaveSpawner : MonoBehaviour
{
    [SerializeField] private Map9Enemy enemyPrefab;      // dalgada prefab seçilmemişse bu
    [SerializeField] private Transform[] gates;
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private Map9Wave[] waves;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private AudioClip warnSound;

    private AudioSource speaker;
    private float clock;   // seviye başlayalı kaç saniye oldu
    private int next;      // sıradaki dalga: 0 = ilki
    private int spawned;   // şimdiye kadar çıkan canavar: sıradaki kapıyı seçer

    // bilgi ekranı için: dalgalarla gelecek toplam canavar
    public int TotalCount()
    {
        int total = 0;
        if (waves != null) foreach (Map9Wave w in waves) total += w.count;
        return total;
    }

    void Start()
    {
        speaker = GetComponent<AudioSource>();
        waveText.text = "";   // henüz dalga yok
    }

    void Update()
    {
        clock += Time.deltaTime;   // seviye bitince (timeScale 0) bu saat de durur
        if (next >= waves.Length) return;              // bütün dalgalar çıktı
        if (clock < waves[next].startTime) return;     // vakti gelmedi

        SpawnWave(waves[next]);
        next++;
        waveText.text = "Dalga " + next + "/" + waves.Length;
        speaker.PlayOneShot(warnSound);
    }

    void SpawnWave(Map9Wave wave)
    {
        Map9Enemy prefab = wave.prefab != null ? wave.prefab : enemyPrefab;
        for (int i = 0; i < wave.count; i++)
        {
            Transform gate = gates[spawned % gates.Length];
            spawned++;
            Map9Enemy enemy = Instantiate(prefab, gate.position, gate.rotation);
            enemy.Setup(patrolPoints);
        }
    }
}
