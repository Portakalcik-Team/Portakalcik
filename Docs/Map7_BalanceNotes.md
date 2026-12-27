# Map 7 - Balance & Feel Notes (W06, W07, W09 & W10)

## Sayılar (Assets/Project/Data/Map7)
| Veri dosyası | Puan | Yük (yavaşlatma) | Yeniden yetişme |
|---|---|---|---|
| `Map7_FD_Normal` (Limon / Mandalina / Portakal) | 1 | 0 | 10 sn |
| `Map7_FD_Golden` (Altın Portakal) | 3 | 1.5 | 20 sn |

Diğer ayarlar:
- `Map7_Round`: `roundLength = 90 sn` (`1:30`), en iyi skor anahtarı: `Map7_best`
- `Map7_LevelSetup` (Player prefab): `goldenTreeCount = 2`, `maxEnemyDistance = 12 m`, `goldenFruitCount = 3`
- `Map7_Score`: `slowPerWeight = 0.2`, `minSpeedFactor = 0.35` (1 Altın = hız x0.7, 2 Altın = x0.4)
- Altın portakal fırlatınca +2 hasar (düşman canı 3: tek atışta ölür)

## Büyük ödülün bedeli
Altın Portakal ağaçları **düşmana en yakın** ağaçlardır (oyun başında otomatik seçilir) ve taşıyan oyuncu yavaşlar.
Normal meyve: az puan ama güvenli ve hızlı.

## Playtest notları — W06 (doldurulacak)
| Oyuncu | Süre | Kaç normal | Kaç Altın | "Neden onu seçtin?" |
|---|---|---|---|---|
| | | | | |
| | | | | |

## Glance Test — W07 (`roundLength = 90 sn`)
| Oyuncu | Tur ortası: "Skorun kaç, kaç sn kaldı?" (tek bakışta söyledi mi?) | Bitişte kendiliğinden "Tekrar oyna"ya bastı mı? | "90 sn kısa mı, uzun mu, tam mı?" |
|---|---|---|---|
| | | | |
| | | | |

---

## Feel Notes & Freeze-Frame Test — W09 (Animasyonlar)

### Klipler ve Oyuncuya Anlattıkları
- **Pivot (`Player/Visual` -> `0, -1, 0`):** Fizik kök `Player` objesindedir (`Apply Root Motion` kapalı); tüm görsel parçalar ayak tabanı pivotlu `Visual` altındadır. Böylece karakter esnerken veya eğilirken ayakları zemine gömülmez.
- **`Map7_Player_Idle.anim` (Loop, Speed 1):** Dururken `Scale Y` `1.00 -> 1.05 -> 1.00` aralığında yumuşakça nefes alır -> *"Karakter canlı ve komut bekliyor."*
- **`Map7_Player_Walk.anim` (Loop, Speed 2, `MoveSpeed > 0.5`, `Has Exit Time` kapalı):** Gövde ayak tabanından sağa-sola `±6°` salınır, kollar ve bacaklar zıt yönlü adım atar -> *"Karakter zeminde ilerliyor."*
- **`Map7_Player_Jump.anim` (Tek seferlik, Speed 3, `Any State -> Jump` trigger):** Kalkışta ince-uzun esneme (`0.8, 1.25, 0.8`), ardından basılma (`1.15, 0.85, 1.15`) ve normale dönüş (`1, 1, 1`) -> *"Yerden sıçradı ve toplandı."*
- **`Map7_Player_Hit.anim` (Seçmeli 4. klip, Speed 2.5, `Any State -> Hit` trigger):** Düşman temas ettiğinde kamera sarsıntısıyla birlikte gövde `-18°` geriye irkilir ve basılıp toparlanır -> *"Tehlikeye çarptım!"*
- **`Map7_GameOver_Show.anim` (`Update Mode: Unscaled Time`, Speed 2):** Tur bittiğinde `Time.timeScale = 0` olsa bile `CanvasGroup.Alpha` (`0 -> 1`) ve `Scale` (`0.8 -> 1.0`) ile 0.5 saniyede yumuşakça büyüyerek açılır -> *"Tur kapandı, sonuç ekranda."*
- **First Person & Scene View Uyumu:** Labirentin yukarıdan görünmemesi için kamera First Person'dır (sağ alttaki Meyve Kepçesi nefes alma, yürüme ve zıplama tepkisi verir); aynı anda Scene View'da (ve çıkış bölgesindeki `CM_Overview` kamerasında) kaşifin tüm gövde animasyonları tam görünürdür.

### Freeze-Frame Test Tablosu (doldurulacak)
| Oyuncu | Durma anı (Pause 1) | Yürüme anı (Pause 2) | Zıplama anı (Pause 3) | 3'te 3 doğru bildi mi? / Büyütülen poz |
|---|---|---|---|---|
| | | | | |
| | | | | |

Sonuç / değiştirdiğim tek sayı:
-

---

## Sound, Visual Feedback & Dark Doom Atmosphere — W10

### Karanlık Atmosfer ve Dr. Doom Karakter Teması
- **Karanlık Labirent Atmosferi (`Map7_DarkAtmosphere`):** Güneş ışığı soğuk ay ışığına (`#52709E`, yoğunluk `0.28`) çekildi, üssel gece sisi (`fogDensity = 0.030`) ve koyu arduvaz zemin materyali eklendi. Böylece Altın Portakal parıltıları, düşman efektleri ve Dr. Doom'un yeşil mistik enerjisi karanlıkta net biçimde öne çıkar.
- **Dr. Doom Görünümü (`Map7_PlayerLook` & `Map7_FruitLauncher`):** Karakter metalik çelik zırh ve maske (`DoomMask`, `MaskBrow`, `MaskMouthGrille`), parlayan gözler, koyu yeşil kapüşon/tunik/pelerin (`HoodShell`, `TunicChest`, `Cape`), altın göğüs tokaları (`ClaspL/R`), sol elde yeşil mistik enerji küresi (`ArcaneOrb` + nokta ışık) ve sağ elde namlusundan doğrudan Limon/Mandalina/Portakal ateşleyen **Dr. Doom Meyve Silahı** ile yeniden tasarlandı.

### Ses ve Görsel Geri Bildirim Eşleşmesi (Two Senses)
| Olay | Ses (`Assets/Project/Audio/Map7_Sounds/`) | Görsel Geri Bildirim | Mixer Grubu |
|---|---|---|---|
| Arka plan müziği | `Map7_music_loop.mp3` (Loop, `volume = 0.4`) | Karanlık ay ışığı & gece sisi atmosferi | `Music` (`MusicVolume`) |
| Meyve toplama (`E`) | `Map7_pickup.mp3` (Altın meyvede yüksek pitch + rastgele pitch `0.93–1.07`) | Meyvenin koparıldığı noktada yükselen 3D `Map7_Popup` (`+1` / altın `+3`) + `Map7_Burst` parçacık patlaması | `SFX` (`SfxVolume`) |
| Zıplama (`Space`) | `Map7_jump.mp3` (rastgele pitch) | `Map7_Player_Jump` esneme-basılma + kepçe tepkisi | `SFX` (`SfxVolume`) |
| Düşman teması | `Map7_hit.mp3` (rastgele pitch) | `Map7_CameraShake` sarsıntısı + `Map7_Player_Hit` irkilme | `SFX` (`SfxVolume`) |
| Meyve fırlatma (Sol Tık) | `Map7_throw.mp3` (rastgele pitch) | Kepçe ileri savrulma tepkisi + uçan meyve | `SFX` (`SfxVolume`) |
| Meyvenin düşmana çarpması | `Map7_splat.mp3` (rastgele pitch) | Narenciye suyu patlaması + düşman flaşı | `SFX` (`SfxVolume`) |
| Son 10 saniye uyarısı | — | Üst ortadaki `TimeText` saati son 10 saniyede kırmızıya döner | — |
| **Süre doldu (Çıkışa ulaşılamadı)** | **`Map7_game_over1.mp3` + `Map7_game_over2.mp3` aynı anda üst üste** | `GameOverPanel` (`"Süre doldu!"`, Unscaled Time büyüme/fade-in) | `Music` + `SFX` |
| **Seviye tamamlandı (Süre bitmeden çıkış)** | **`Map7_level_complete1.mp3` + `Map7_level_complete2.mp3` aynı anda üst üste** | Çıkışta yeşil `Map7_Burst` patlaması + `GameOverPanel` (`"Seviye tamamlandı!"`) | `Music` + `SFX` |

### Mixer ve Hatırlayan Ses Ayarları (`Map7_GameMixer` & `Map7_VolumeSettings`)
- `Map7_GameMixer.mixer`: `Master` altında `Music` (`MusicVolume`) ve `SFX` (`SfxVolume`) grupları.
- `GameOverPanel` altındaki **Müzik** (`MusicSlider`) ve **Efektler** (`SfxSlider`) çubukları `0..1` aralığını `Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f` ile desibele çevirir ve `PlayerPrefs` (`"Map7_music"`, `"Map7_sfx"`) ile kaydeder.

### Feedback Notes — Eyes-Closed & Sound-Off Test Tablosu (doldurulacak)
| Test Türü | Oyuncu | Meyve topladığını anladı mı? | Tehlikeyi / hasarı anladı mı? | Turun bittiğini (kazandı / kaybetti) anladı mı? | Not / Tek düzeltme |
|---|---|---|---|---|---|
| **Eyes-Closed Test** (Ekrana bakmadan) | | | | | |
| **Sound-Off Test** (Ses tamamen kapalı) | | | | | |

### Ses Kaynakları (Audio Credits)
- `Assets/Project/Audio/Map7_Sounds/Map7_*.mp3`: Map 7 için seçilen telifsiz (royalty-free) oyun içi efekt ve müzik klipleri (`Map7_music_loop`, `Map7_pickup`, `Map7_jump`, `Map7_hit`, `Map7_throw`, `Map7_splat`, `Map7_game_over1`, `Map7_game_over2`, `Map7_level_complete1`, `Map7_level_complete2`).

---

## Enemy Rules & Difficulty Notes — W11 (Düşmanlar ve Dalgalar)

### Enemy rules (Collect & Survive, B tipi)
| Düşman | İstediği | Ne yapar? | Oyuncu ne öğrenir? |
|---|---|---|---|
| Eski devriye düşmanları (`Map7_Patroller`) | hiçbir şey, hareketli duvar | iki nokta arasında gidip gelir | "boşluğu bekle" |
| **Dalga düşmanı (`Map7_Enemy`)** | **sen** | NavMesh'te rastgele devriye noktalarına yürür; **8 m** içinde ve duvar arkasında değilse kovalar, **12 m** dışına çıkarsa pes eder | "yakınından geçme, uzaklaş" |
| Altın Portakal taşıyan oyuncu | — | düşman menzili ×1.5 (12 m / 18 m) | "büyük ödülün bedeli: daha uzaktan fark edilirsin" |

- Dokunuş: kamera sarsılır, `hit` sesi çalar, **skor -2** olur (`Map7_EnemyLook.touchPenalty`, 0 yapılırsa ceza yok).
- İki menzil (8 / 12) düşmanın sınırda titremesini engeller.
- NavMesh çalışma anında labirentten üretilir (`Map7_NavMeshHolder`): zemin yürünür, duvar ve kapı yürünmez. Harita değişince yeniden bake gerekmez.

### Dalgalar (`Map7_LevelSetup` > Waves, Inspector'dan değişir)
| Dalga | Başlangıç | Düşman | Hız (m/sn) |
|---|---|---|---|
| 1 | 0:10 | 1 | 3 |
| 2 | 0:35 | 2 | 3.5 |
| 3 | 1:00 | 2 | 4.2 |

Kapılar oyuncudan ≥15 m ve çıkıştan ≥8 m uzaktaki 3 hücreden otomatik seçilir. Her dalga HUD'da (`Dalga 2/3` + `Sonraki 0:21`), alçak perdeli ses ve hafif kamera sarsıntısıyla duyurulur.

### Three-Round Test (doldurulacak) — Round Length 90
| Tur | 0:00–0:30 teslim/meyve | 0:30–1:00 | 1:00–1:30 | Toplam |
|---|---|---|---|---|
| 1 | | | | |
| 2 | | | | |
| 3 | | | | |

- Son üçte bir ilkiyle aynıysa **düz**: geç dalgaları güçlendir. Hiç meyve yoksa **duvar**: son dalgayı küçült/yavaşlat. Toplam 1. turdan 3. tura artıyorsa iyi: oyuncu öğreniyor.
- Değiştirdiğim tek sayı:

---

## Portakalcık Oyun Tasarım Dökümanı Uyumu — Seviye 7 ("Zigzag Kabusu")

- **Harita Ölçeği ve İçeriği (Map_7.unity):** 2.2x ölçek (29×29 hücre × 3 m, kapısız zigzag labirent, çıkışa savaşmadan ulaşılabilen en az 1 yol).
- **Canavarlar (Map7_Monster, Toplam 10):**
  - 2 × Diken Böceği (12 HP, 10 hasar, hız  .4×, 120 puan)
  - 4 × Gölge Yarasa (15 HP, 12 hasar, hız 1.2×, 150 puan — 1 tanesi korunan ağacın bekçisidir)
  - 2 × Orman Tilkisi (24 HP, 16 hasar, hız  .9×, 240 puan)
  - 2 × Kök Golemi (30 HP, 22 hasar, hız  .3×, 300 puan)
- **Ağaçlar ve Portakal Ekonomisi (Map7_OrangeTree & Map7_MapInfo, 11 Ağaç = 73 Portakal):**
  - **E tuşunu basılı tutarak** tek tek toplanır; tek cephane portakaldır.
  - 1 Korunan Ağaç (Gölge Yarasa bekçili): 5 + 2 = 7 portakal.
  - 10 Serbest Ağaç: toplam 66 portakal (6×7 + 4×6).
- **Savaş, Can ve Ölüm (Map7_OrangeShot, Map7_Level, Map7_Session):**
  - Sol tık atışı 15 m/s, her isabet 3 hasar, ıskalanan portakal kaybolur.
  - 100 HP, Shift ile 8 m/s depar. Ölünce Map_6 başına giriş değerleriyle (−350 puan cezayla) döner (Portakalcik_* ortak PlayerPrefs anahtarları).
  - Par süresi 660 sn (11 dk): tur sayacı oyunu bitirmez, çıkışta 1200 tamamlama puanı + max(0, 660 - geçen) × 3 süre bonusu + bilgi ekranı açılır ve onaylayınca Map_8'e geçer.
- **Mini Harita (Map7_MiniMap):** M tuşuyla açılan yuvarlak, fog-of-war'lu, bakış yönüne göre dönen ve kenarında çıkış okunu gösteren mini harita.
- **Ödev Modu Yedeği:** Map7_LevelSetup üzerindeki designRules tiki kaldırılırsa W06/W07/W11 ödev kuralları (90 sn sayaç, dalgalar, 3 meyve) kayıpsız geri açılır.
