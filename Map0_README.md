# Map_0 — "İlk Hasat"

- **Sahne:** `Assets/Scenes/Map_0.unity`
- **Hazırlayan:** Hasan Sivaslıoğlu (branch: `Hasan`)
- **Oyun tipi:** A — Taşı ve Teslim Et
- **Plan:** `Portakalcik_Harita_Tasarimlari.md` içindeki "Seviye 0 — İlk Hasat" yılan labirenti (13×13 grid, her hücre 3 m, toplam 39 × 39 m).

## Çekirdek döngü

Oyuncu sol üstteki girişten (S) başlar, sarı portakalları (kargo) bulur, onu başının üstünde taşıyarak labirentin sağındaki yeşil çıkışa (E) götürür. Kırmızı alanlar kargoyu düşürür. Sondaki çatalda bir seçim var: **kısa yol**, hareketli kırmızı bloğun gidip geldiği koridor (zamanlama gerekir); **uzun yol**, alttan dolaşan, tehlikesiz ama buzlu rampası olan koridor. Rampanın üstündeki platformda üçüncü portakal durur.

## Renk kodu

| Renk | Anlamı | Haritada |
|---|---|---|
| Gri | geçilmez | duvarlar (M_Architecture) |
| Açık gri | yürünebilir | zemin, platform, rampa (M_Traversable) |
| Sarı | alınabilir | portakallar / kargo (M_Interactive) |
| Yeşil | buraya getir | çıkış / teslim alanı (M_Goal) |
| Kırmızı | tehlike | kırmızı şeritler ve hareketli blok (M_Hazard) |

## Fiiller (Verbs)

| Fiil | Karşılaştığı üç şey | Hafta |
|---|---|---|
| yürü | dar koridorlar, kırmızı şeritler, buzlu rampa | 4 |
| zıpla | kırmızı şeritler, platform, hareketli blok | 4 |
| al | yerdeki portakal, platformdaki portakal, düşen portakal | 3 |
| bırak | kırmızı alan (zorla), E tuşu (isteyerek), tekrar alma beklemesi | 3–4 |
| teslim et | yeşil çıkış, kısa yol, uzun yol | 3 |

## Feel notları

| Ayar | Değer | Neden |
|---|---|---|
| Max Speed | 5 m/s | 39 m'lik labirentte bir koridor (33 m) yaklaşık 7 saniyede geçiliyor; 3 m'lik koridorlarda duvara çarpmadan dönülebiliyor. |
| Acceleration | 40 | Tam hıza 0.14 saniyede çıkıyor: tepkili ama robotik değil. Hareketli bloğun yanından geçerken anında durup kalkabiliyorum. |
| Turn Speed | 720°/s | Koridor dönüşlerinde burun hemen yeni yöne bakıyor; 90 deneyince burun geride kalıyordu. |
| Jump Force | 4 | Yaklaşık 0.8 m yükselme: 1.5 m'lik kırmızı şeritlerin üstünden atlanıyor; 1 m'lik platforma sadece koşarak çıkılıyor, bu yüzden rampa önemini koruyor. |
| Buz tutunması (grip) | 0.04 | Buzda hız değişimi 40 × 0.04 = 1.6 m/s². Rampa 11° olduğu için yerçekimi bunu yeniyor: yavaş giden geri kayıyor, hızlı ve düz giden platforma çıkıyor. 9.5°'de bu iki değer neredeyse eşit, oyuncu rampada kalıyor, o yüzden hocanın 11°'si seçildi. |

## Kim ne yaptı

| Üye | Bu harita |
|---|---|
| Hasan Sivaslıoğlu | Map_0: graybox, scriptler, fizik, hareket |

## Eğitim katmanı (Map0_Egitim)

Map_0 artık oyunun eğitim haritası. Oyuncu yılan yolunda ilerlerken 13 ipucu alanından geçiyor. Her alan ekranın altında bir kart açıyor, sağ üstteki sayaç kaç tanesinin görüldüğünü gösteriyor.

| Adım | Yer | Öğrettiği |
|---|---|---|
| 1 | Başlangıç | WASD, Space (sadece yerdeyken) |
| 2 | 1. portakal | Al, taşı, E ile bırak |
| 3 | Kırmızı şeritler | Tehlike portakalı düşürür |
| 4–9 | Canavar Galerisi | 5 canavar: hız, can, hasar, kaç mandalina gerektiği |
| 10 | Canlı Diken Böceği | Gerçek canavardan kaçma (değerse portakal düşer) |
| 11 | Yol ayrımı | Kısa yol mu, uzun yol mu |
| 12 | Buzlu rampa | Buzda tutunma %4 |
| 13 | Çıkış | Teslim et |

**Kurulum:** Map_0'ı aç → üst menü **Map0 → Eğitimi Kur** → kaydet. Tekrar çalıştırılabilir: eski `Map0_Egitim` nesnesini silip baştan kurar. 1–4. haftanın nesnelerine dokunmaz.

**Mimari:**
- `Map0MonsterData` (ScriptableObject): canavarın sayıları ve metni veri dosyasında, koddan ayrı. Değerler `Portakalcik_Denge_Sistemi.md`'den, Seviye 1 değerleri. Dosyalar: `Assets/Project/Prefabs/Map0/Egitim/`.
- `Map0TutorialHint`: görünmez trigger. Player girince ilerlemeye ve panele haber verir.
- `Map0TutorialProgress`: hangi ipuçlarının görüldüğünü `HashSet` ile sayar, değişince `event` ile duyurur (panel bunu dinler).
- `Map0HintPanel`: kartı doldurur, açılıp kapanmayı yumuşatır. Komşu alana geçerken eski alanın çıkışı yeni kartı kapatmasın diye "şu anki ipucu" kontrolü yapar.
- `Map0TutorialBuilder` + `Map0TutorialVisuals` (Editor): sahneyi koddan kurar. Canavar modelleri hazır şekillerden yapılır, malzemeleri `Art/Materials/Map0/Egitim/` altında.
- Canlı Diken Böceği W02/W03 scriptlerini tekrar kullanıyor: `Map0Patroller` (hız 2 m/s = oyuncu 5 × 0.4) + `Map0Hazard` + kinematic Rigidbody.

## 5. hafta: Kamera (Cinemachine)

Sahne: `Map0_Week5_CM_Follow` (takip), `Map0_Week5_CM_Ramp` (buzlu tırmanış, başta kapalı), `Map0_Week5_RampaBolgesi` (`Map0CameraZone`). Main Camera'da Cinemachine Brain var, kamerayı artık o yönetiyor. Kurulum: **Map0 → Hafta 5 Kamerayı Kur**, sonra kaydet. Son olarak CM_Follow'da **Save During Play**'i elle işaretle (bu ayar her bilgisayarda ayrı).

Kargoyu düşüren her tehlikede bir `CinemachineImpulseSource` var: Week 3 tehlike prefab'ı, hareketli blok ve eğitimdeki canlı Diken Böceği. `Map0Hazard` kargoyu düşürünce `GenerateImpulse()` çağırıyor. E ile bırakınca sarsıntı yok.

### Kamera feel notları

| Ayar | Değer | Neden |
|---|---|---|
| Camera Distance | 14 m | 3 m'lik koridorda önündeki iki dönemeci görüyorsun. Labirentin tamamı (39 m) görünmüyor, keşif hissi kalıyor. |
| Damping | 1, 1, 1 | 0 her adımda görüntüyü sarsar. 3'te oyuncu 5 m/s ile ekranın kenarına kaçar. 1 sakin ama kontrol hâlâ sende. |
| Dead Zone | 0.1 × 0.1, derinlik 1 | Kırmızı şeritlerin üstünden zıplamak kamerayı oynatmıyor. Yürüyünce takip başlıyor. |
| Lookahead | 0.4 s, smoothing 10, Ignore Y | 5 × 0.4 = 2 m ileri bakış, koridorun sonundaki tehlike erken görünüyor. Ignore Y açık, zıplama kamerayı yukarı itmiyor. |
| Sarsıntı | 0.5 aşağı, 0.2 s, Bump | Sadece "portakalı kaybettin" anında. Küçük tutuldu, oyuncuyu rahatsız etmesin. |
| Rampa kamerası | 60°, 16 m, geçiş 1 s | Yukarıdan bakınca rampanın eğimi ve üstteki platform birlikte görünüyor. Rampa kısa (5 m), 2 s'lik geçiş bitmeden tırmanış başlar; 1 s yetiyor. |

## 6. hafta: Kargo pedleri, hafif ve ağır kargo, skor

Elle konan üç portakal (`Map0_Week3_Kargo_01–03`) yerine aynı yerlerde üç ped var: `Map0_Week6_KargoPad_01–03`. Kırmızı şeritlerin arasında bir ağır ped var: `Map0_Week6_KargoPad_Agir`. Pedler `Map0CargoSpawner` ile, pedde kargo yoksa süre dolunca yeni kargo yapıyor. Kurulum: **Map0 → Hafta 6 Kargo Pedlerini Kur**, sonra kaydet.

- **Kaynak:** pedler. **Çıkış (sink):** yeşil çıkış, kargoyu siliyor ve puan veriyor (`Map0DeliveryZone`, Console'da `Teslim edildi! +3   Skor: 4`).
- **Veri dosyaları:** `Assets/Project/Data/Map0/CT_Map0_Hafif.asset`, `CT_Map0_Agir.asset` (`Map0CargoType`, ScriptableObject).
- **Prefab varyantı:** `Map0_Kargo_Agir`, `Map0_Kargo`'nun varyantı. Turuncu (`M_Map0_Agir`, E07B1A), daha büyük (1 m), daha yavaş ve alçak süzülüyor (0.15 m, hız 1). Sadece renge güvenmiyoruz, renk körü oyuncu da büyüklükten ayırt edebilsin.
- **Ağırlığın bedeli:** ağır kargo oyuncunun kütlesini 1'den 2'ye çıkarıyor (`Map0PlayerCarry`). Zıplama aynı itme (4) olduğu için hız yarıya iniyor (4 m/s → 2 m/s) ve oyuncu 0.8 m yerine yaklaşık 0.2 m yükseliyor. Kırmızı şeritlerin üstünden atlanamıyor. Yürüme hızı değişmiyor, çünkü `Map0PlayerMove` hızı doğrudan ayarlıyor.

### Balance notes

| Ayar | Hafif | Ağır | Neden |
|---|---|---|---|
| Puan | 1 | 3 | Ağırı almak bir risk, karşılığı 3 kat. |
| Ağırlık | 0 | 1 kg | Zıplamayı elinden alıyor. |
| Geri gelme süresi | 4 s | 8 s | Ağır ped seyrek dolsun, her seferinde "şimdi mi alsam?" diye düşünülsün. |
| Ped sayısı | 3 | 1 | Seçenek var ama arena kargoyla dolmuyor. |
| Yer | başlangıç köşesi, yolun döndüğü köşe, rampa platformu | 3. satırda iki kırmızı şeridin arası | Ağır kargo zorunlu yolun en başında. Alırsan bütün labirent boyunca zıplayamadan taşıyorsun, kısa yolda da hareketli bloğun içinden geçiyorsun. |

**Test oyuncusu (2 dakika):**

| Hafif teslim | Ağır teslim | "Neden onu aldın?" | Değiştirdiğim tek sayı |
|---|---|---|---|
| | | | |

## 7. hafta: HUD, 90 saniyelik tur, oyun sonu, Tekrar oyna

Kurulum: **Map0 → Hafta 7 HUD ve Oyun Sonunu Kur**, sonra kaydet. TMP Essentials yoksa menü önce onları içeri alır, bir kez daha çalıştır.

- **HUD (`Map0_Week7_HUD`):** sol üstte skor, üst ortada kalan süre. Kutular eğitim kartıyla aynı stilde (koyu kart, krem yazı, portakal şerit), böylece zemin açık da koyu da olsa okunuyor. Köşelere çapalı, 4:3'te de yerinde kalıyor.
- **Tur (`Map0Round`, `Map0_Week7_Round`):** 90 s geri sayım. Puanı artık `Map0DeliveryZone` değil tur tutuyor (`AddPoints`). Süre bitince `EndRound`: `Time.timeScale = 0`, panel açılır.
- **Oyun sonu (`Map0GameOver`):** `Süre doldu! / Skor N / En iyi M`. En iyi skor `PlayerPrefs`'te `Map0_best` anahtarıyla (diğer haritalarla karışmasın). **Tekrar oyna** önce zamanı başlatır, sonra sahneyi yeniden yükler.
- **Sahne listesi:** `Map_0` build listesine eklendi, yoksa `LoadScene` hata veriyor.

### Glance test

| Ortada "skorun kaç, ne kadar kaldı?" | Tekrar oyna'ya kendiliğinden bastı mı? | 90 s kısa / uzun / tam? |
|---|---|---|
| | | |

## 9. hafta: Animasyon (Visual, Animator, oyun sonu belirmesi)

Kurulum: **Map0 → Hafta 9 Animasyonu Kur**, sonra kaydet. Menüyü tekrar çalıştırmak sorun çıkarmaz, eski Visual silinip yeniden kurulur.

- **Root + Visual:** `Map0_Week1_Oyuncu` kök olarak kaldı (Rigidbody, Collider, scriptler). Kökün Mesh Renderer'ı ve Mesh Filter'ı kaldırıldı. Altında `Visual` boş nesne var, `0, -1, 0` konumunda, yani pivot ayaklarda. Gövde (`Body`, kapsül, collider'ı yok) ve `Map0_Week4_Burun` Visual'ın altında. `Map0_Week3_TasimaNoktasi` kökte kaldı, kargo sallanmıyor.
- **Klipler (`Assets/Project/Art/Map0_Animations`):** `Map0_Courier_Idle` (nefes, Scale Y 1.05), `Map0_Courier_Walk` (±6° yan yatma), `Map0_Courier_Jump` (0.8 × 1.25 uzama → 1.15 × 0.85 basılma, döngü kapalı), `Map0_Courier_CarryWalk` (seçtiğimiz ek klip: taşırken basık, öne eğik, ağır sallanma).
- **Animator (`Map0_Courier.controller`, Visual'da, Apply Root Motion kapalı):** parametreler `MoveSpeed` (float), `Jump` (trigger), `Carrying` (bool). Idle ↔ Walk/CarryWalk `MoveSpeed` 0.5 eşiğiyle, Has Exit Time kapalı, 0.1 s geçiş. Any State → Jump anında, Jump → Idle klip bitince. Hızlar: Walk 2, CarryWalk 1.4, Jump 3 (⅓ s).
- **Scriptler:** `Map0PlayerAnimator` (kökte) her karede yatay hızı `MoveSpeed`'e yazar. `Map0PlayerJump` itmeden hemen sonra `Jumped()` çağırır, `Map0PlayerCarry` kargo alınca ya da bırakılınca `SetCarrying()` çağırır.
- **Oyun sonu:** `GameOverPanel`'e Canvas Group ve Animator (`Map0_GameOverPanel.controller`) eklendi. `Map0_GameOver_Show` paneli karartıyor, kartı 0.8'den büyütüyor (Speed 2, 0.5 s). **Update Mode: Unscaled Time**, `Time.timeScale = 0` olduğunda da oynuyor.
- Round Length 90'da bırakıldı.

### Feel notes

| Animasyon | Oyuncuya söylediği |
|---|---|
| Idle: nefes (Y 1 → 1.05 → 1, 1 s) | "Canlıyım, seni bekliyorum." |
| Walk: ±6° sallanma, saniyede 2 adım | "Yürüyorum." 14 m'lik kameradan 6° ancak okunuyor, daha azı fark edilmiyor. |
| CarryWalk: basık, 8° öne eğik, ±9° ağır sallanma | "Yük taşıyorum, ağır." Kargo kökteki taşıma noktasında duruyor, gövde sallansa da kargo sallanmıyor. |
| Jump: uzama → basılma → dinlenme, ⅓ s | "Kalktım… indim." Ağır kargoyla zıplama çok alçak (≈0.2 m) ama uzama aynı. Bu biraz abartılı, istersen ağır kargoda Jump hızını düşür. |
| Oyun sonu: kararma + kart büyüyerek gelir | "Dünya durdu, tur bitti." |
| Buzlu rampa | **Karar:** tuşa basmadan aşağı kayarken kurye yürümüyor, nefes alıyor. `Map0PlayerAnimator` tuşa basılmıyorsa `MoveSpeed`'i 0 yapıyor. Kayarken yürüse animasyon yalan söylemiş olurdu. |

### Freeze-Frame testi

Hiç oynamamış biri oynasın. Rastgele bir anda **Pause**'a bas ve sor: "Oyuncun şu an ne yapıyor?"

| Deneme | Cevap (ayakta / yürüyor / taşıyor / zıplıyor) | Doğru mu? | Büyütülen poz |
|---|---|---|---|
| 1 | | | |
| 2 | | | |
| 3 | | | |

## 10. hafta: Ses ve geri bildirim

Kurulum: **Map0 → Hafta 10 Ses ve Geri Bildirimi Kur**, sonra kaydet. Menüyü tekrar çalıştırmak sorun çıkarmaz.

- **Sesler (`Assets/Project/Audio/Map0/W10_Sounds`):** pickup, deliver, jump, hit, round_over, music_loop (dersin ses paketi).
- **Mixer (`Assets/Project/Audio/Map0/Map0_GameMixer.mixer`):** Master altında `Music` ve `SFX`. Volume'ler `MusicVolume` / `SfxVolume` adıyla expose edildi.
- **Oyuncu (`Map0_Week1_Oyuncu`):** 2D Audio Source (Play On Awake kapalı, SFX). `Map0PlayerCarry.PlaySound()` her sesi 0.9–1.1 arası rastgele pitch ile çalar. Alma, zıplama ve çarpma sesleri bu hoparlörden çıkar. Çarpma sesi tehlikede değil oyuncuda çalıyor, çünkü tehlikenin kendi hoparlörü olsaydı nesne silinince ses kesilirdi.
- **Teslim (`Map0DeliveryZone`):** çan sesi, kargonun olduğu yerde `Map0_Burst` (30 altın-portakal parçacık, Stop Action: Destroy) ve yükselip solan `Map0_Popup` ("+1" / "+3", `Map0Popup`).
- **Müzik:** `Map0_Week10_Audio` nesnesi, music_loop, Loop açık, Volume 0.4, Music grubu.
- **Oyun sonu:** `GameOverPanel`'de round_over, Play On Awake. Panel açılınca bir kez çalar (ses timeScale'i umursamaz).
- **Ses ayarı:** bitiş kartı uzatıldı; altına **Müzik** ve **Efektler** kaydırıcıları eklendi. `Map0VolumeSettings` değeri desibele çevirip mixer'a verir ve `Map0_music` / `Map0_sfx` anahtarlarıyla PlayerPrefs'te hatırlar.
- **Ek:** son 10 saniyede süre kırmızıya döner ve saniyede bir hafifçe nabız atar.
- Round Length 90'da bırakıldı.

### Feedback notes

| Oyuncunun yaptığı | Oyunun cevabı | Büyüklük |
|---|---|---|
| Kargo alır | kısa blip (0.15 s) | küçük: sık olur, 50. seferde de rahatsız etmemeli |
| Zıplar | kısa zıplama sesi | küçük |
| Tehlikeye çarpar, kargo düşer | hit sesi + kamera sarsıntısı (W05) | orta: iki kanal, ses ve görüntü |
| Teslim eder | çan + parçacık patlaması + "+N" | büyük: oyunun amacı, üç kanal |
| Süre azalır | son 10 s kırmızı, nabız atan saat | orta: gözün zaten baktığı yerde |
| Süre biter | jingle + kararan bitiş ekranı | en büyük: her şey durur |

**Gözler kapalı testi** (biri arkasını döner, bir dakika oynanır, "aldı / teslim / bitti" diye seslenir):

| Deneme | Doğru bilinen anlar | Kaçırılan an | Ne değiştirdik |
|---|---|---|---|
| 1 | | | |
| 2 | | | |

**Ses kapalı testi** (Game view → Mute Audio):

| Deneme | Doğru bilinen anlar | Kaçırılan an | Ne değiştirdik |
|---|---|---|---|
| 1 | | | |
| 2 | | | |

### Credits

- `W10_Sounds` (pickup, deliver, jump, hit, round_over, music_loop): Game Design dersi için sıfırdan sentezlenmiş sesler. Ders notuna göre serbestçe kullanılabilir, değiştirilebilir ve paylaşılabilir.

## 11. hafta: Düşman ve dalgalar

Kurulum: **Map0 → Hafta 11 Düşman ve Dalgaları Kur**, sonra kaydet. Menü tekrar çalıştırılabilir. **Bir duvar oynarsa menüyü yeniden çalıştır**, NavMesh kendini güncellemez. "Eğitimi Kur" menüsü `Map0_Egitim`'i sıfırladığı için ondan sonra da bu menüyü çalıştır.

- **NavMesh:** `Map0_Week1_Arena` üzerinde NavMesh Surface, Collect Objects: Current Object Hierarchy. Dosya: `Assets/Scenes/Map_0/NavMesh-Map0_Week1_Arena.asset`. Duvarlar Not Walkable, böylece 2 m'lik duvarların tepesi yürünür sayılmıyor. Galeri kaideleri Arena'nın dışında, onları NavMesh Obstacle (Carve) kesiyor.
- **Düşman (`Map0_Enemy.prefab`):** mor kapsül + vizör, trigger Capsule Collider, kinematic Rigidbody, NavMesh Agent (Base Offset 1, 360°/s, ivme 12), W03'ün `Map0Hazard`'ı, W05'in kamera sarsıntısı ve `Map0Enemy`.
- **Devriye:** `PatrolPoint_01–04`, labirentin alt dört koridorunda. Üstteki iki koridor (başlangıç ve kırmızı şeritler) devriye dışında.
- **Kapılar:** `Gate_1` (15, 3), `Gate_2` (15, -15), `Gate_3` (-15, -15). Yerde mor halkalı koyu disk.
- **Dalgalar (`Map0_Week11_Waves`, `Map0WaveSpawner`):** eğri Inspector'daki `Waves` listesinde. Kapı sırası dalgalar arasında devam ediyor (1 · 2, 3 · 1, 2), böylece üç kapı da kullanılıyor.
- **Uyarı:** HUD'da "Dalga 2/3" kutusu büyüyüp küçülür ve hit sesi 0.7 pitch ile çalar, çarpma sesinden kalın duyulsun diye.
- **Eğitim:** yeni ipucu, "Mor hırsız portakalını ister" (Adım 4). Sonraki adım numaraları bir kaydı, toplam ipucu 14.

### Enemy rules

| Soru | Cevap |
|---|---|
| Ne istiyor? | Portakalını. Ellerin boşsa seninle ilgilenmez. |
| Ne zaman kovalar? | Portakal taşırken 8 m'den yakınsan **ve arada duvar yoksa** (`Physics.Linecast`). Koridorlar arası 6 m, bu kontrol olmasa duvarın arkasından görürdü. |
| Ne zaman vazgeçer? | 12 m'den uzaklaşınca, portakal düşünce ya da teslim edilince. |
| Dokununca? | Portakal düşer, kamera sarsılır. Hırsız 1.5 s boyunca yeniden kovalamaz, oyuncu toparlanabilsin. |
| Oyuncu bunu nasıl okur? | Kovalarken gözleri kırmızı olur, başında "!" çıkar. |
| Oyuncu ne yapabilir? | Koş (5 m/s, hırsızdan hızlı), E ile bırakıp geçmesini bekle ya da diğer yolu seç. |

### Difficulty notes

| Dalga | Başlangıç | Düşman | Hız | Sahadaki toplam |
|---|---|---|---|---|
| 1 | 0:10 | 1 | 3 m/s | 1 |
| 2 | 0:35 | 2 | 3.5 m/s | 3 |
| 3 | 1:00 | 2 | 4.2 m/s | 5 |

Önce yüksel, sonra bekle: her dalgadan sonra 25–30 saniye tehlike aynı kalıyor. Son dalga bile oyuncudan (5 m/s) yavaş.

**Üç tur testi** (90 s, her üçte birdeki teslim sayısı). Bu turları insan değil, **otomatik bir bot** oynadı: sanal gamepad ile en yakın portakala, sonra çıkışa gidiyor, hırsızlardan hiç kaçmıyor ve E ile bırakmıyor.

| Tur | 0:00–0:30 | 0:30–1:00 | 1:00–1:30 | Toplam teslim | Skor | Düşen portakal |
|---|---|---|---|---|---|---|
| 1 (bot) | 0 | 1 | 1 | 2 | 2 | 16 |
| 2 (bot) | 1 | 1 | 0 | 2 | 2 | 19 |
| 3 (bot) | 1 | 0 | 1 | 2 | 4 | 20 |

- **Duvar mı?** Hayır: son üçte birde üç turun ikisinde teslim var, hiç kaçmayan bir oyuncu bile teslim edebiliyor.
- **Düz mü?** Bot turlarından söylenemez, sayılar çok küçük (üçte bir başına 0 ya da 1).
- **Öğrenme:** bot öğrenmez, toplamın turdan tura artıp artmadığını ancak insan oyuncu gösterir.
- **Ne değiştirdik:** hiçbir şey. Dalga değerleri 10 · 35 · 60 olarak kaldı.
- Düşen portakal sayısına kırmızı blok ve canlı böcek de dahil.

**Kural testi** (otomatik, Play modunda): eller boşken kovalamıyor, portakal varken kovalıyor, dokununca portakal düşüyor, duvarın arkasını görmüyor, 10 m'de kovalamayı sürdürüyor, 14 m'de vazgeçiyor. Dalgalar 0:10, 0:35 ve 1:00'da geldi (1, 3, 5 düşman), tur 90. saniyede bitti, Console'da hata yok.

## Commit notu

W01–W04 commitleri **geç** gönderildi.
