using UnityEngine;

// Seviye 9: zorluk eğrisinin bir satırı — ne zaman, kaç tane, hangi canavar (Hafta 11)
// Seviye kuralları: dalgalar seviyenin 15 canavarından üçünü (Gölge Yarasa) getirir — fazladan canavar yok
[System.Serializable]
public class Map9Wave
{
    public float startTime = 60f;     // seviyenin kaçıncı saniyesinde
    public int count = 1;             // bu dalgada kaç canavar
    public Map9Enemy prefab;          // hangi canavar (boşsa spawner'ın varsayılanı); hızı türünden gelir
}
