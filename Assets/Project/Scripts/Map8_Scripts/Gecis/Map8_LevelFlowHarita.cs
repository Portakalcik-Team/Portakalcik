using UnityEngine;

// Map8_LevelFlow'un Map8'e bağlanan kısmı. Map8 sahnesi oyun başlarken MapGenerator ile kurulur: oyuncu, çıkış ve
// canavarlar o an üretilir. Map8'de portakal yok ve Map8_GameManager'ın "puan"ı limon sayısıdır (kapının anahtarı):
// gelen portakal ve puan olduğu gibi sonraki haritaya geçer. Can Map4'teki gibi bu akışta tutulur.
// Çıkış: üretilen "Exit" nesnesine Map8_ExitDoor takılır; yeterli limonla girilince düşüşle Map_9'a geçilir.
public partial class Map8_LevelFlow
{
    private bool UsesFlowHealth { get { return true; } }

    private GameObject FindPlayer()
    {
        return GameObject.FindWithTag("Player");
    }

    private GameObject FallCharacter() { return null; }

    private void PushToMap()
    {
        // Üretilen çıkışa kapı scripti (yoksa): içine girilince Map8_ExitDoor limonları kontrol eder
        GameObject exit = GameObject.Find("Exit");
        if (exit != null && exit.GetComponent<Map8_ExitDoor>() == null)
        {
            BoxCollider box = exit.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2.5f, 3f, 2.5f);
            box.center = new Vector3(0f, 1.5f, 0f);
            exit.AddComponent<Map8_ExitDoor>();
        }
        else if (exit == null) Debug.LogWarning("Map8_LevelFlow: üretilen 'Exit' nesnesi bulunamadı, çıkış çalışmaz.");
    }

    private void PullFromMap() { }

    private void StopMap() { }
}
