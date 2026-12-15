using UnityEngine;

// PLAYER'a ekle. Önemli anlarda parçacık patlaması (Burst) ve yükselen yazı (Popup) çıkarır.
// Diğer scriptler M1Feedback.Instance.Celebrate(...) diye çağırır. Yuvalar boşsa sorun çıkmaz.
public class M1Feedback : MonoBehaviour
{
    public static M1Feedback Instance;

    [SerializeField] private ParticleSystem burstPrefab;   // Burst prefab'ı
    [SerializeField] private Popup popupPrefab;            // Popup prefab'ı

    void Awake()
    {
        Instance = this;
    }

    // pos: nerede çıksın, text: yazı ("+2"), color: yazının rengi, withBurst: patlama da olsun mu
    public void Celebrate(Vector3 pos, string text, Color color, bool withBurst = true)
    {
        if (withBurst && burstPrefab != null)
            Instantiate(burstPrefab, pos, Quaternion.identity);

        if (popupPrefab != null)
        {
            Popup popup = Instantiate(popupPrefab, pos, Quaternion.identity);
            popup.Show(text, color);
        }
    }
}
