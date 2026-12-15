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
