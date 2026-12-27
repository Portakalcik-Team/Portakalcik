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

## Hafta 11 – Düşman Kuralları (Enemy rules)

Labirentte artık bir **Portakal Hırsızı** var (mor kapsül, sarı vizör). Unity'nin NavMesh'i sayesinde duvarlara çarpmadan koridorlarda yürüyor.

- **Ne ister?** Portakalı. Elin boşken seni umursamaz.
- **Ne zaman kovalar?** Elinde portakal varsa, **8 m** içindeysen ve **seni görebiliyorsa**. Duvarın arkasını göremez: labirentte saklanmak işe yarar.
- **Ne zaman bırakır?** **12 m**'den uzaklaşırsan ya da portakalı bırakırsan. Bırakınca devriyeye döner.
- **Dokunursa:** Hafta 5'teki canavarlar gibi. Portakal düşer, 12 can gider.
- **Mola:** Kovalamayı bıraktıktan sonra **2 sn** boyunca tekrar kovalamaz. Portakalı düşürdüğü anda aynı hırsız tekrar saldırmaz, toparlanma süresi kalır.
- **Nasıl anlarım?** Rengi devriyede **mor**, kovalarken **kırmızı** olur. Seni fark ettiği an 3D bir uyarı sesi çalar. Birinci şahısta arkanı göremediğin için sesin geldiği yönden nerede olduğunu anlarsın.
- **Neden 8 m / 12 m?** Arada fark var. Tek bir sınır olsaydı hırsız sınırda bir kovalayıp bir bırakıp titrerdi.

## Zorluk Notları (Difficulty notes)

Dalgalar `Waves_09` objesinden Inspector'da ayarlanır. Kapılar sırayla kullanılır: Gate_1 → Gate_2 → Gate_3 → Gate_1 …

| Dalga | Başlangıç | Hırsız | Hız (m/sn) | Neden |
|---|---|---|---|---|
| 1 | 0:10 | 1 | 2.5 | Önce kuralları öğren: tek, yavaş hırsız |
| 2 | 0:35 | 2 | 3.0 | Artık iki yönden gelebilir |
| 3 | 1:00 | 2 | 3.5 | Son 30 sn: en zor kısım, toplam 5 hırsız |

Oyuncunun en yüksek hızı **4 m/sn**, bu yüzden en hızlı hırsızdan bile kaçılabilir. Hırsızlar oyuncudan hızlı olsaydı kaçmak beceriye değil şansa kalırdı.

### Üç Tur Testi (Three-Round Test)

Üç tur oyna. Her turun her üçte birinde kaç portakal teslim ettiğini yaz. Eğri doğruysa sayılar azalmalı: oyun ilerledikçe zorlaşmalı ama imkânsızlaşmamalı.

| Tur | 0:00–0:30 | 0:30–1:00 | 1:00–1:30 | Toplam |
|---|---|---|---|---|
| 1 | | | | |
| 2 | | | | |
| 3 | | | | |

Gözlem: 

## Seviye 9 Kuralları (Final – tasarım dökümanı)

Supervisor'ın tasarım dökümanına (Portakalcik_Oyun_Tasarimi.md) göre Map9 artık "Seviye 9: Muhafız Kalesi". Bizim labirentimiz yerinde kaldı ve **kale** oldu. Etrafına dış labirent eklendi, harita dökümandaki ölçüye geldi.

- **Harita:** 101.4 × 101.4 m (33 × 33 hücre, koridor 3 m, duvar 3.5 m). Kale ortada (39 × 39 m), kapısı doğuda (18, −15). Çıkış batı kenarındaki nişte (−48, 39).
- **Oyun döngüsü:** Ağaçtan **E basılı tutarak** portakal topla. **Sol tıkla** portakalı fırlat (15 m/sn, 0.2 m küre). Canavarı öldür, çıkışı bul. Süre sınırı ve Game Over yok.
- **Bölgesel hasar:** Kafa **6** (+0.5 sn sersemletir), gövde **3**, uzuv **2**.
- **Ölüm:** Seviye 8'e dönersin. Portakalın ve puanın Seviye 8'e ilk girdiğin andaki değerlere döner, puandan ayrıca **450** düşer. Can 100'e dolar.
- **Kale düzeltmeleri:** Diken_01 x −6…−3 arasında, Yarasa_02 (−3, −3) çıkmazında. Böylece başlangıçtan çıkışa canavar koridoruna girmeden gidilebiliyor (99 hücrelik güvenli yol).

| Canavar | Adet | Can | Hasar | Hız (m/sn) | Saldırı aralığı | Öldürmek için portakal | Puan |
|---|---|---|---|---|---|---|---|
| Diken | 3 | 14 | 12 | 2.0 | 2.0 sn | 5 | 140 |
| Gölge Yarasa | 5 (3'ü dalgayla) | 17 | 14 | 6.0 | 1.0 sn | 6 | 170 |
| Tilki | 3 | 28 | 19 | 4.5 | 1.5 sn | 10 | 280 |
| Golem | 3 | 34 | 26 | 1.5 | 2.5 sn | 12 | 340 |
| Muhafız | 1 | 48 | 28 | 3.5 | 1.8 sn | 16 | 480 |

Dalgalar dış kapılardan gelir: 1:00, 3:00 ve 5:00'da birer Gölge Yarasa.

**Ağaçlar:** 16 ağaç, toplam **137 portakal** (hepsini öldürmek için 127 gerekir).

- Kaledeki 8 ağaç: 7 tanesi 9'ar portakal verir. Yarasa_01'in koruduğu ağaç 8 verir.
- Dıştaki 8 ağaç: 5 tanesi 10'ar, biri 9 verir. Diken_02'nin koruduğu iki ağaç 4 ve 3 verir.

**Puan:**

- Seviye tamamlama: 500 + 9 × 100 = **1400**
- Süre bonusu: (936 sn − geçen süre) × 3
- Canavar puanı: canı × 10

**Tuşlar:**

| Tuş | Ne yapar |
|---|---|
| WASD | Yürü (5 m/sn) |
| Shift | Koş (8 m/sn) |
| Space | Zıpla |
| E (basılı tut) | Portakal topla |
| Sol tık | Portakal at |
| M | Mini harita |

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
| m9_wave_bell.ogg (impactBell_heavy_001) | Impact Sounds, kenney.nl | Kenney | CC0 |
| m9_enemy_alert.ogg (error_006) | Interface Sounds, kenney.nl | Kenney | CC0 |
| m9_shoot.ogg (drop_004) | Interface Sounds, kenney.nl | Kenney | CC0 |
| m9_empty.ogg (click_001) | Interface Sounds, kenney.nl | Kenney | CC0 |
| m9_splat.ogg (impactSoft_medium_001) | Impact Sounds, kenney.nl | Kenney | CC0 |
| m9_headshot.ogg (impactWood_heavy_000) | Impact Sounds, kenney.nl | Kenney | CC0 |
| m9_monster_die.ogg (lowDown) | Digital Audio, kenney.nl | Kenney | CC0 |
