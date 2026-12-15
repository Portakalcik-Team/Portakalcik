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

## Hafta 10 – Geri Bildirim Notları (Feedback notes)

Her eylem ve oyunun verdiği cevap. Büyük olaya büyük cevap verilir:

| Oyuncu… | Cevap | Ne kadar büyük |
|---|---|---|
| portakalı alır | kısa, yumuşak blip (m9_pickup, 0.16 sn, perdesi her seferinde biraz farklı) | küçük: 50. kerede de bıktırmasın |
| zıplar | yarım sesle "boing" (m9_jump) + Hafta 9 esneme animasyonu | küçük |
| canavara çarpar | darbe sesi (m9_hit) + portakal düşer | orta |
| portakalı teslim eder | zil (m9_deliver) + turuncu-altın parçacık patlaması + yükselen "+1" / "+3" | büyük: ses, resim ve sayı |
| 90 sn boyunca oynar | döngüdeki neşeli müzik (m9_music_loop, Music grubu, ses 0.4) | arka plan |
| son 10 saniyeye girer | saat kırmızıya döner | orta, sadece göz |
| süreyi doldurur | aşağı inen "wah-wah" jingle'ı (m9_round_over) + bitiş ekranı | en büyük (kayıp) |
| 5 puana ulaşır | dünya durur, müzik susar, zafer fanfarı + ekranda havai fişek ve patlama sesleri + "Seviye 9'u tamamladınız!" kartı | en büyük (kazanma) |
| her şeyi çok yüksek bulur | bitiş ekranında Müzik / Efektler kaydırıcıları (PlayerPrefs ile hatırlanır) | — |

Birinci şahıs notu: dersteki örnekte patlama ve "+3" kargonun üstünde çıkıyor. Bizde portakal başın üstünde ve görünmüyor, bu yüzden kutlama **kameranın 2.5 m önünde**, yani gözün zaten baktığı yerde çıkar. Havai fişekler de dünyada değil ekranda (Canvas) çizilir, çünkü labirent duvarları dünyadaki parçacıkları kapatırdı.

### Gözü Kapalı Testi (Eyes-Closed Test)

Başka gruptan biri arkasını döner, sen bir dakika oynarsın. O sadece sese bakarak "aldı!", "teslim!", "bitti!" diye bağırır.

| An | Duydu mu? | Not |
|---|---|---|
| portakal alma |  |  |
| teslim |  |  |
| canavar darbesi |  |  |
| seviye tamam |  |  |
| süre doldu |  |  |

### Sessiz Testi (Sound-Off Test)

Game view → Mute Audio → test eden kişi sadece izler.

| An | Gördü mü? | Not |
|---|---|---|
| portakal alma |  |  |
| teslim |  |  |
| canavar darbesi |  |  |
| seviye tamam |  |  |
| süre doldu |  |  |

Kimsenin fark etmediği bir an çıkarsa cevabını büyüt ya da ikinci bir kanal ekle (ses + resim).

## Kaynaklar (Credits)

Bu sesleri biz yapmadık. Hepsi **CC0** (kamu malı): atıf zorunlu değil, yine de teşekkür ediyoruz. Ayrıntılar `Assets/Project/Art/Map9_Audio/KAYNAKLAR.txt` dosyasında.

| Dosya | Kaynak | Yazar | Lisans |
|---|---|---|---|
| m9_pickup.ogg (pluck_002) | Interface Sounds, kenney.nl | Kenney | CC0 |
| m9_deliver.ogg (confirmation_001) | Interface Sounds, kenney.nl | Kenney | CC0 |
| m9_hit.ogg (impactPunch_medium_000) | Impact Sounds, kenney.nl | Kenney | CC0 |
| m9_jump.ogg (phaseJump1) | Digital Audio, kenney.nl | Kenney | CC0 |
| m9_round_over.ogg (jingles_PIZZI07) | Music Jingles, kenney.nl | Kenney | CC0 |
| m9_music_loop.wav (Happy Clappy Loop) | opengameart.org/content/happy-clappy-loop | OwlishMedia | CC0 |
| m9_win_fanfare.wav (Victory Fanfare Short) | opengameart.org/content/victory-fanfare-short | cynicmusic | CC0 |
| m9_firework_1–4.ogg (fw_01, 02, 03, 06) | opengameart.org/content/25-cc0-bang-firework-sfx | rubberduck | CC0 |
