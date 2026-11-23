using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// W07: Tur bitince görünen panel. Sonucu ve en iyi skoru yazar,
// "Tekrar oyna" düğmesi sahneyi baştan yükler.
public class Map5GameOver : MonoBehaviour
{
    // panelin ortasındaki büyük yazı
    [SerializeField] private TMP_Text resultText;

    // Map5Round tur bitince bunu çağırır
    public void Show(string message, int score)
    {
        // en iyi skor bu bilgisayarda saklanır (Map5'e özel isimle)
        int best = PlayerPrefs.GetInt("Map5_best", 0);
        if (score > best) best = score;
        PlayerPrefs.SetInt("Map5_best", best);

        resultText.text = message + "\nSkor " + score + "\nEn iyi " + best;
        gameObject.SetActive(true);   // panel görünür
    }

    // "Tekrar oyna" düğmesi bunu çağırır
    public void Restart()
    {
        // Map5Round zamanı durdurmuştu: önce tekrar başlat
        Time.timeScale = 1f;
        // içinde olduğumuz sahneyi bir daha yükle: yepyeni bir tur
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
