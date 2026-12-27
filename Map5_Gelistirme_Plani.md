# Portakalcık — Harita 5 “Spiral” Geliştirme Planı

Bu belge Harita 5'in ders haftalarına yayılan küçük ve gösterilebilir adımlarla geliştirilmesi için hazırlanmıştır.

## 1. hafta — İlk duvarlar

- Küçük bir zemin parçası
- Spiral fikrini gösterecek birkaç kısa duvar
- Basit başlangıç ve çıkış işaretleri

Duvarlar Unity sahnesine normal GameObject olarak elle eklenir. Bu haftada otomatik
harita üretme kodu, oynanış kodu, canavar, ağaç, kapı, ses veya final görselleri yoktur.

## 2. hafta — Spiral labirent + ilk scriptler (W02)

### Labirent
- 1. haftanın 4 duvarı yerinde kaldı ve spiralin merkezi oldu. Spiral bu duvarlardan dışa doğru büyüdü.
- Zemin 36×36 m'ye büyütüldü. Halkalar arası 4,5 m; koridorlar 3,5 m geniş, duvarlar 3 m yüksek.
- Dış halkaların köşeleri 45° kırık, böylece spiral yuvarlağa yakın görünür.
- Giriş sağ üst köşede. Alt halkadaki boşluk doğru yol; spirali dolaşmaya devam etmek çıkmaza gider.

### Scriptler (`Assets/Project/Scripts/Map5/`)
| Script | Nerede | Ne yapar |
|---|---|---|
| `Map5Spinner` | 3 meyvenin `Visual` çocuğu | Kendi etrafında döner (saniyede 90°, `Time.deltaTime`) |
| `Map5Bobber` | 3 meyvenin `Visual` çocuğu | Yukarı aşağı süzülür (`Time.time` ile), hızları 2 / 1,6 / 2,4 |
| `Map5Patroller` | `Tehlike_Devriye_01` | A ile B noktası arasında gidip gelir, alt boşluğun önünden geçer |
| `Map5PlayerMover` | `Oyuncu` | Geçici oyuncu kutusu W A S D ile yürür, duvarlardan geçemez |

- Hareket eden her nesne boş bir kök + `Visual` çocuk şeklinde kuruldu (3. haftada köke fizik gelecek).
- Tehlikenin B noktası tehlikenin çocuğu değil, `Tehlikeler` altında ayrı bir boş nesne.

### Fiiller (Verbs)
| Fiil | Karşılaştığı şeyler |
|---|---|
| yürü | duvarlar, çıkmaz yollar, devriye tehlikesi |
| topla | mandalina, portakal, limon |
| at (mandalina) | Diken Böceği, Yarasa, Tilki |
| aç | kısayol kapısı, çıkış kapısı, Kök Golemi'nin kısayolu |

## Sonraki haftalar

| Hafta | Eklenecek ayrıntı |
|---|---|
| 2 | Koridor oranları, duvar yüksekliği ve dört kısayol alanı |
| 3 | Oyuncu hareketi, kamera ve çarpışmalar |
| 4 | Kapılar ve kısayol açılma sistemi |
| 5 | Mandalina, portakal ve limon ağaçlarının geçici modelleri |
| 6 | Diken Böceği, Yarasa ve Tilki yerleşimleri |
| 7 | Kök Golemi ve merkezdeki büyük kısayol |
| 8 | Tavan, atmosferik ışık, ses ve çevre detayları |
| 9 | Denge, dört dakikalık hedef süre ve performans testi |
| 10 | Son görsel düzenleme ve hata düzeltmeleri |

İlk hafta özellikle küçük tutulur. Haritanın tam ölçüsü ve bütün spiral rota
ikinci haftadan itibaren duvarlar tek tek çoğaltılarak oluşturulur.

---

## 3. hafta — Fizik, tetikler, taşıma (W03)

- Oyuncu: `Player` tag'i + Rigidbody (Freeze Rotation X/Z).
- `Map5PlayerTrigger`: Algıla → Kim? → Yap. Meyveler ("toplandı!", kaybolur), kırmızı tehlike ("Ah!"), yeşil çıkış ("Bölüm tamamlandı!").
- Taşıma: `Map5Cargo`, `Map5PlayerCarry` (+ `TasimaNoktasi`), `Map5DeliveryZone` (yeşil teslim), `Map5Hazard` (kargoyu düşürür).
- Prefab'lar: `Map5_Meyve`, `Map5_Tehlike`, `Map5_Kargo`. Buz: `M_Map5_Buz` (görünüş) + `PM_Map5_Buz` (sürtünme 0.02, Minimum).

## 4. hafta — Input System ile hareket (W04)

- `Map5PlayerMove` (WASD / çubuk, fizikle, gittiği yöne döner), `Map5PlayerJump` (Space, sadece Ground'dan), `Map5Slippery` (buzda tutuş düşer), `Map5PlayerDrop` (E).
- Interpolate + sürtünmesiz `PM_Map5_Oyuncu`, Ground katmanı (Layer 3).

### Feel notları
| Ayar | Değer | Neden |
|---|---|---|
| Max Speed | 5 | Labirent dar, daha hızlısı duvara çarptırıyor |
| Acceleration | 40 | Tam hıza 0.14 sn'de çıkıyor |
| Turn Speed | 720 | Büyücü yeni yöne hızlı dönüyor |
| Jump Force | 4 | Yaklaşık 0.8 m, kırmızı şeridi geçmeye yetiyor |
| Buz Grip | 0.04 | Rampaya sadece hızlı ve düz çıkılıyor |

## 5. hafta — Cinemachine kamera (W05)

- `Map5_Week5_CM_Follow` büyücüyü takip eder (Position Composer). Main Camera'da Cinemachine Brain.
- Sarsıntı: kamerada Impulse Listener; `Map5_Tehlike` prefab'ı, devriye tehlikesi ve hayalette Impulse Source. `Map5Hazard` ve `Map5Canavar` kargo düşünce `GenerateImpulse()` çağırır.
- `Map5_Week5_CM_Ramp` + `Map5_Week5_RampZone` (`Map5CameraZone`): rampaya girince yukarıdan bakan kamera.

### Kamera notları
| Ayar | Slayt | Map5 | Neden |
|---|---|---|---|
| Açı (Rotation X) | 40 | 55 | Duvarlar 3 m, alçak açıda büyücüyü saklıyor |
| Camera Distance | 14 | 16 | Labirentte bir sonraki dönemeç görünsün |
| Damping | 1 | 1 | Sakin ama geride kalmıyor |
| Dead Zone | 0.1 × 0.1 | 0.1 × 0.1 | Zıplayınca kamera oynamıyor |
| Lookahead | 0.4 s | 0.4 s | 5 m/s × 0.4 = 2 m önü görülüyor |
| Sarsıntı | 0, -0.5, 0 · 0.2 s | aynı | Sadece kargo düşünce / hayalet yakalayınca |
| Rampa kamerası | 60° · 16 m | 70° · 20 m | Köşedeki tırmanışın tamamı görünsün |
| Geçiş (Blend) | Ease In Out 1 s | aynı | 2 s yavaştı |

## 6. hafta — Kargo pedleri, hafif/ağır kargo, skor (W06)

- `Map5CargoSpawner`: pedin üstünde kargo yoksa geri sayar, süre bitince `Instantiate` ile yeni kargo yapar (kaynak).
- `Map5CargoType` (ScriptableObject): `Data/Map5/CT_Map5_Hafif` ve `CT_Map5_Agir` dosyaları.
- `Map5_Kargo_Agir`: `Map5_Kargo`'nun prefab variant'ı (turuncu `M_Map5_Agir`, daha büyük, tür = ağır).
- `Map5DeliveryZone` skoru tutar (teslim alanı = gider/sink). `Map5PlayerCarry` ağır kargoda oyuncunun kütlesini artırır.
- Eski 3 kargo yerine 3 hafif ped (`Map5_Week6_Ped_01-03`), spiralin içine 1 ağır ped (`Map5_Week6_Ped_Agir`).

### Denge notları (Balance notes)
| Ayar | Hafif | Ağır | Neden |
|---|---|---|---|
| Puan | 1 | 3 | Ağır riskli, ödülü büyük olmalı |
| Ağırlık (kg) | 0 | 0.3 | Slayttaki 1 kg ile ağır kargo spiralden hiç çıkamıyordu (kırmızı şeritler koridoru kapatıyor). 0.3 ile zıplama 0.8 m'den ~0.5 m'ye düşüyor: şeridi geçmek mümkün ama zamanlama gerekiyor |
| Yeniden gelme | 4 s | 8 s | Ağırı beklemek de bir maliyet |
| Yer | açık alan (teslimin yanı, güney şerit, platform) | spiralin içi, devriye tehlikesinin yanı | Ağırı almak için tehlike + hayalet + şerit zıplaması |

Oyun testi: (testi yapınca buraya yaz: kaç hafif, kaç ağır teslim etti, neden)

## 7. hafta — Skor ve süre ekranda, 90 sn tur, Game Over, Tekrar oyna (W07)

- `Map5_Week7_Canvas` (Screen Space Overlay, Canvas Scaler 1920 × 1080, Match 0.5): sol üstte `ScoreText`, üst ortada `TimeText` (TextMeshPro). `EventSystem` → `InputSystemUIInputModule`.
- `Map5Round` (`Map5_Week7_Round` nesnesinde): skoru ve kalan süreyi tutar, her karede ekrana yazar. Süre 0 olunca `EndRound("Süre bitti!")` → `Time.timeScale = 0`.
- `Map5DeliveryZone` artık skoru kendisi tutmuyor: `round.AddPoints(cargo.Points())`.
- `GameOverPanel` + `Map5GameOver`: sonucu ve en iyi skoru yazar (`PlayerPrefs`, anahtar `Map5_best`, diğer haritalarla karışmasın diye). "Tekrar oyna" düğmesi `Restart()` çağırır: önce `Time.timeScale = 1`, sonra sahneyi yeniden yükler.
- `Map_5` sahnesi Build Profiles → Scene List'e eklendi (yoksa `LoadScene` hata verir).
- `Map5ExitZone` (çıkışta): labirentin çıkışını bulan oyuncu +5 bonus alır ve tur `"Çıkışı buldun!"` ile biter.

### Labirent düzenlemesi
- Alt koridordaki eski geçit (x ≈ 3) artık **çıkmaz**: arkasına `Map5_Week7_Duvar_02` kondu, devriye tehlikesi bu cepte dolaşıyor.
- Gerçek geçit daha batıda (x ≈ -2): `Wall_07` kısaltıldı, açığın solunu `Map5_Week7_Duvar_01` kapatıyor.
- Diğer çıkmazlar: batı-kuzey koridoru (buz + mandalina) ve doğu-orta cep (portakal). Ödüller çıkmazlarda: "riske değer mi?" kararı.
- Haritanın dört kenarına `Map5_Week7_Sinir_*` duvarları (2 m): oyuncu kenardan düşmüyor.
- Girişten çıkışa en kısa yol ≈ 61 m (5 m/s ile ~12 sn); 90 sn içinde kargo taşıyıp çıkışı bulmaya yetiyor.

### Glance testi / Denge notları
Oyun testi: (testi yapınca buraya yaz: skoru ve süreyi bir bakışta okudu mu, Tekrar oyna'ya kendiliğinden bastı mı, 90 sn kısa/uzun/iyi)

## 9. hafta — Oyuncunun gövdesi konuşuyor: animasyon (W09)

- `Oyuncu` (kök) fizikle hareket eder, **hiç animasyon almaz**. Altına boş bir `Map5_Week9_Visual` eklendi: pozisyonu `0, -0.9, 0` = oyuncunun **ayakları** (pivot). Büyücü modeli (`Map5_Oyuncu_Model`) bunun içine taşındı; uzama ve sallanma ayaktan olur, ayaklar yere gömülmez.
- Klipler `Assets/Project/Art/Animations/Map5`: `Map5_Idle` (nefes: Scale Y 1 → 1.05 → 1, döngü), `Map5_Walk` (sallanma: Rotation Z 0 → 6 → -6 → 0, döngü, hız 2), `Map5_Jump` (0:00 uzar 0.8 × 1.25, 0:20 basılır 1.15 × 0.85, 1:00 normal; döngü yok, hız 3 = ⅓ sn).
- `Map5_Oyuncu.controller`: parametreler `MoveSpeed` (Float) ve `Jump` (Trigger). Idle → Walk `MoveSpeed > 0.5`, Walk → Idle `MoveSpeed < 0.5` (ikisinde de Has Exit Time kapalı, 0.1 sn). Any State → Jump `Jump` tetikleyicisiyle; Jump → Idle klip bitince (Has Exit Time açık). Apply Root Motion kapalı.
- `Map5PlayerAnimator` (W09, `Oyuncu` üstünde): her karede yerdeki hızı `MoveSpeed`'e yazar; `Jumped()` → `Jump` tetikleyicisi. `Map5PlayerJump` zıpladığı anda `Jumped()` çağırır (2 yeni satır).
- Büyücünün kendi yürüme/durma hareketi (`Map5OyuncuAnim`) aynen duruyor; W09 animasyonu bunun üstüne, pivotta çalışıyor.
- Bitiş ekranı: `GameOverPanel` → `Canvas Group` + `Animator` (`Map5_GameOverPanel.controller`, klip `Map5_GameOver_Show`: Alpha 0 → 1, Scale 0.8 → 1, hız 2). **Update Mode: Unscaled Time**, çünkü tur bitince `Time.timeScale = 0` oluyor; Normal modda panel görünmez kalırdı.

### Feel notes (Freeze-Frame testi)
| Animasyon | Oyuncuya söylediği |
|---|---|
| Nefes (Idle) | "Buradayım, seni bekliyorum" |
| Sallanma (Walk) | "Yürüyorum, bu hızda" |
| Uzama → basılma (Jump) | "Havalandım" … "Yere indim" |
| Bitiş ekranı yavaşça büyüyerek beliriyor | "Dünya durdu, tur bitti" |

- Buz (`Map5_Week3_Buz`): tuşa basmadan kayarken de sallanıyor, çünkü `MoveSpeed` gerçek hızı ölçüyor. Karar: **doğru, böyle kalsın.** Oyuncu gerçekten hareket ediyor; sallanma "kayıyorum, dikkat" bilgisi veriyor. Buz kısa olduğu için uzun sürmüyor.
- Ağır kargoyla zıplama küçük ama uzama aynı büyüklükte. Karar: **kalsın.** Ağır kargoyla zıplama ~0.5 m (hafifte ~0.8 m); uzama yine de "zıpladım" diyor, alçak zıplama da "ağırım" diyor. İkisi birlikte okunuyor.
- Freeze-Frame testi: Animator kontrolü yapıldı (hız 3 → yürüme, 0 → durma, Jump → zıplama → durma, hepsi doğru). Hiç oynamamış biriyle Pause testi henüz yapılmadı: (sonucu buraya)

## 10. hafta — Ses ve geri bildirim (W10)

- Sesler: `Assets/Project/Audio/Map5/W10_Sounds` (6 wav). Oyuncunun ve teslim alanının kendi `Audio Source`'u var (2D, Play On Awake kapalı).
- `Map5PlayerCarry` kargo alınca `pickup` çalar. `Map5PlayerTrigger` her nesnenin kendi `Sound` sesini oyuncunun hoparlöründen çalar (nesne silinse de ses kesilmesin diye).
- `Map5DeliveryZone` teslimi kargonun olduğu yerde kutlar: `deliver` sesi + `Map5_Burst` (30 altın parçacık, kendini siler) + `Map5_Popup` ("+puan", 1 sn'de yükselip solar).
- `Map5_Popup` yazısı beyaz ve siyah kenarlı (skor yazısıyla aynı malzeme); slayttaki koyu renk yerine bu seçildi, koyu duvar önünde ve gölgede de okunsun diye.
- Müzik: `Map5_Week10_Audio` (`music_loop`, Loop, ses 0.4). Bitiş müziği: `GameOverPanel` üstünde `round_over`, panel açılınca kendiliğinden çalar (ses `timeScale = 0`'dan etkilenmez).
- `Map5_GameMixer`: Master altında `Music` ve `SFX` grupları; `MusicVolume` ve `SfxVolume` koddan ayarlanır.
- Bitiş ekranında iki slider (Müzik, Efektler). `Map5VolumeSettings` 0–1 değerini desibele çevirir ve saklar (`PlayerPrefs`: `Map5_music`, `Map5_sfx`).

### Geri bildirim notları (Feedback notes)
| Eylem | Oyunun cevabı |
|---|---|
| Kargo alma | Kısa "blip" |
| Meyve toplama | Kısa "blip" |
| Tehlikeye değme | "Hit" sesi (kargo düşerse kamera sarsıntısı da) |
| Canavara çarpma | "Hit" sesi + geri itilme + kamera sarsıntısı (kargo varsa düşer) |
| Teslim | Çan sesi + altın patlama + yükselen "+puan" |
| Süre bitti / çıkış bulundu | Bitiş müziği + bitiş ekranı |
| Tur boyunca | Döngüde çalan müzik |
| Sesi fazla bulursa | Müzik ve Efektler slider'ları; ayar bir sonraki açılışta hatırlanır |

Gözler kapalı testi:

Ses kapalı testi:

### Credits
- W10_Sounds — ders için sentezlenmiş, serbest kullanım (kursun ses paketi)

## 11. hafta — Düşmanlar ve dalgalar (W11)

- AI Navigation paketi (2.0.14) eklendi. Zemin, duvarlar, platform ve rampa `Map5_Week11_Arena` altında toplandı (yerleri değişmedi). NavMesh bu nesnede pişirildi: `Assets/Scenes/Map_5/NavMesh-Map5_Week11_Arena.asset`. **Duvar değişirse yeniden Bake gerekir.**
- Kırmızı şeritler, devriye bloğu, teslim alanı ve pedler NavMesh'e dahil değil: düşman üstlerinden geçer.
- `Map5_Dusman` prefab'ı: mor kapsül + göz siperi, `NavMeshAgent`, `Map5Hazard` (dokununca kargo düşer, kamera sarsılır), `Map5Enemy` (devriye / kovalama).
- `Map5_Week11_Devriye`: 4 devriye noktası. `Map5_Week11_Kapilar`: 3 kapı. `Map5_Week11_Dalgalar`: `Map5WaveSpawner`, dalgayı ekranda (`WaveText`) ve sesle haber verir.
- Hayalet (`Map5_Canavar`) olduğu gibi duruyor.

### Düşman kuralları (Enemy rules)
| Soru | Cevap |
|---|---|
| Ne istiyor? | Kargonu. Ellerin boşsa seninle ilgilenmez |
| Ne zaman kovalar? | Kargo taşırken 8 m'den yakınsan |
| Ne zaman vazgeçer? | 12 m'den uzaklaşınca, kargo düşünce ya da teslim edilince |
| Dokunursa? | Kargo düşer, kamera sarsılır |

### Zorluk eğrisi
| Dalga | Zaman | Düşman | Hız |
|---|---|---|---|
| 1 | 0:10 | 1 | 3 m/s |
| 2 | 0:35 | 2 | 3.5 m/s |
| 3 | 1:00 | 2 | 4.2 m/s |

Oyuncu 5 m/s (eller boş ya da mandalina), büyük portakalla 3.75 m/s: 3. dalgadan büyük portakalla düz koşarak kaçılmaz, yol seçmek ya da E ile bırakmak gerekir.

### Portakal ve mandalina
| | Mandalina (küçük ödül) | Büyük portakal (büyük ödül) |
|---|---|---|
| Görünüş | küçük, basık, koyu turuncu, koyu yaprak | büyük, yuvarlak, parlak turuncu |
| Prefab / tür | `Map5_Kargo` / `CT_Map5_Hafif` | `Map5_Kargo_Agir` / `CT_Map5_Agir` |
| Puan | 1 | 3 |
| Ağırlık | 0 kg | 0.25 kg (W06'da 0.3 idi) |
| Hız | 5 m/s | 3.75 m/s (Carry Speed 0.75) |
| Zıplama (ölçülen) | ~0.8 m | ~0.5 m |

- Yavaşlama sadece yerde: havada hız 5 m/s'ye çıkar. Yoksa büyük portakalla kırmızı şerit hiç aşılamıyordu.
- Labirentteki meyveler: 1 portakal, 2 mandalina (eski `Limon_01` artık `Mandalina_02`).

### Zorluk notları (Difficulty notes) — Three-Round Test
| Tur | 0:00–0:30 teslim | 0:30–1:00 teslim | 1:00–1:30 teslim | Toplam |
|---|---|---|---|---|
| 1 | | | | |
| 2 | | | | |
| 3 | | | | |

Ne değiştirdim:
