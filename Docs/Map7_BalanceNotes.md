# Map 7 - Balance & Feel Notes (W06, W07 & W09)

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
