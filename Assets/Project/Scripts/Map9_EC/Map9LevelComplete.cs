using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// Seviye 9: hedef skora (5) ulaşınca — tebrik, havai fişek, fanfar ve "Tamam" (Hafta 10)
public class Map9LevelComplete : MonoBehaviour
{
    // kartın altındaki küçük skor yazısı
    [SerializeField] private TMP_Text scoreText;
    // fanfar net duyulsun diye müzik durur
    [SerializeField] private AudioSource music;
    // boş = Map_9 baştan başlar (şimdilik)
    // haritalar bağlanınca buraya bir sonraki sahnenin adı yazılacak, ör. "Map_10"
    [SerializeField] private string nextScene = "";

    // Map9GameOver ile aynı anahtar: en iyi skor tek yerde
    private const string BestKey = "Map9_best";

    // Round, skor hedefe ulaşınca bunu çağırır
    public void Show(int score)
    {
        int best = PlayerPrefs.GetInt(BestKey, 0);
        if (score > best) best = score;
        PlayerPrefs.SetInt(BestKey, best);
        scoreText.text = "Skor " + score + "   ·   En iyi " + best;

        if (music != null) music.Pause();
        gameObject.SetActive(true);   // Play On Awake: fanfar çalar · Map9Fireworks başlar

        // birinci şahıs: fare kilitli — "Tamam"a tıklanabilsin diye serbest bırak
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // "Tamam" butonu bunu çağırır
    public void Continue()
    {
        Time.timeScale = 1f;   // Round zamanı durdurdu: önce yeniden başlat

        string scene = nextScene;
        if (scene == "") scene = SceneManager.GetActiveScene().name;   // şimdilik: Map_9 yeniden
        SceneManager.LoadScene(scene);
    }
}
