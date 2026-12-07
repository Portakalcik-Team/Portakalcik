# Seviye 9 – Denge Notları (Hafta 6)

Hedef skor: **5**

| Portakal | Puan | Ağırlık | Yeniden doğma | Yer | Zıplama |
|---|---|---|---|---|---|
| Normal | 1 | 0 kg | 4 sn | Portakal_01 ağacı (R11C1) | ~1.27 m |
| Dev | 3 | +1 kg | 8 sn | Muhafiz_01 canavarının yanı (R8C7) | ~0.3 m → Diken'in üstünden atlanamaz |

Zıplama yükseklikleri hesaptır (h = v² / 2g; jumpForce 5, oyuncu kütlesi 1 kg, g 9.81), oyun içinde ölçülmedi.

## Playtest

Test sonuçları oyuncu denedikten sonra doldurulacak.

| Oyuncu | Kaç normal seçti | Kaç dev seçti | Notlar |
|---|---|---|---|
|  |  |  |  |
|  |  |  |  |
|  |  |  |  |

Genel notlar:

-

## Hafta 7 – Tur süresi ve Glance Test

Tur süresi: **90 sn** · Hedef skor: **5** (süre bitince skor ≥ 5 → "Seviye tamamlandı!", değilse "Süre doldu!")

Hedefe ulaşınca tur bitmez: süre dolana kadar puan toplanır, en iyi skor (PlayerPrefs `Map9_best`) bunu ölçer. Soru şu: dev portakal (+3, ağır, canavarın yanında) süreye değer mi?

Oyunu hiç oynamamış birine ver:

| Oyuncu | Tur ortasında skoru ve süreyi bir bakışta söyledi mi? | Sorulmadan "Tekrar oyna"ya bastı mı? | 90 sn: kısa / uzun / iyi? | Skor |
|---|---|---|---|---|
|  |  |  |  |  |
|  |  |  |  |  |
|  |  |  |  |  |

Genel notlar:

-

## Hafta 9 – His Notları (Feel notes)

Her animasyon ve oyuncuya ne söylediği:

| Animasyon | Ne yapıyor | Oyuncuya söylediği |
|---|---|---|
| M9_Idle | gövde Y'de %5 nefes alır (1 sn) | "canlıyım, seni bekliyorum" |
| M9_Walk | ±6° yalpalama, kollar ±25°, bacaklar ±20° (saniyede 2 adım) | "yürüyorum — bu hızda" |
| M9_Walk_Tasima | ±10° ağır yalpalama, kollar az sallanır, gövde %5 basık, daha yavaş | "elimde portakal var, yük taşıyorum" |
| M9_Jump | 0.8×1.25 esneme → 1.15×0.85 basılma → oturma (⅓ sn) | "kalkış" … "indim" |
| M9_GameOver_Show | panel görünmezden ve %80 boydan belirir (½ sn, Unscaled Time) | "tur bitti, sonuç burada" |
| (tur bitince) | gövde Animator'ü Normal zamanda: Time.timeScale = 0 olunca donar | "dünya durdu" |

Birinci şahıs notu: kamera kafanın içinde olduğu için oyuncu kendi gövdesini görmez, ama **gölgesini** görür. Freeze-Frame Test'i Scene view'dan izleyerek yap.

Açık sorular (test edince doldur):

- Buzda (Ice_09) tuşu bırakınca oyuncu kayar ve yürüme animasyonu oynar. Bu doğru mu, yanlış mı?
- Dev portakalla zıplama çok küçük ama esneme aynı. Fazla mı?

### Freeze-Frame Test

Oyunu hiç oynamamış biri oynarken rastgele bir anda Pause (‖) yap ve sor: "Oyuncu şu an ne yapıyor?"

| Deneme | Gerçekte | Cevap | Doğru mu? |
|---|---|---|---|
| 1 |  |  |  |
| 2 |  |  |  |
| 3 |  |  |  |

Yanlış cevap gelirse o pozu büyüt.
