using UnityEngine;
using TMPro;

// Seviye 9: çıkışa ulaşınca bilgi ekranı (döküman 2.6) — havai fişek, fanfar (Hafta 10) ve "Devam"
//   canavar ve ağaç sayıları, seviye puanı, Seviye 10'a giden portakal
public class Map9LevelComplete : MonoBehaviour
{
    // kartın ortasındaki bilgi yazısı
    [SerializeField] private TMP_Text scoreText;
    // fanfar net duyulsun diye müzik durur
    [SerializeField] private AudioSource music;

    // en iyi seviye puanı (bu harita için)
    private const string BestKey = "Map9_best";

    // Round, oyuncu çıkışa ulaşınca bunu çağırır
    public void Show(string info, int levelPoints)
    {
        int best = PlayerPrefs.GetInt(BestKey, 0);
        if (levelPoints > best) best = levelPoints;
        PlayerPrefs.SetInt(BestKey, best);
        scoreText.text = info + "\n<size=80%>En iyi seviye puanı " + best + "</size>";

        if (music != null) music.Pause();
        gameObject.SetActive(true);   // Play On Awake: fanfar çalar · Map9Fireworks başlar

        // birinci şahıs: fare kilitli — "Devam"a tıklanabilsin diye serbest bırak
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // "Devam" butonu bunu çağırır: portakal, puan ve can kaydedilir, Map_10 açılır
    public void Continue()
    {
        if (Map9Round.Current != null) Map9Round.Current.GoToNextLevel();
    }
}
