# Map 4 — Ahmet Can

Sahne: `Assets/Scenes/Map_4.unity` · Scriptler: `Assets/Project/Scripts/Map4_AhmetCan/`

## W09 — Animasyon

**Kurulum:** Map_4 açıkken menüden **Tools → Map4 → Hafta 9 Animasyon Kur**, ardından **Ctrl+S**. Bu adımı tekrar çalıştırmak bir şeyi bozmaz.

| Parça | Nerede | Ne yapar |
|---|---|---|
| `Player` (kök) | sahne | Rigidbody, BoxCollider (1×2×1), scriptler. Fizik onu hareket ettirir, onu hiç animasyonla oynatmıyoruz. Ölçeği artık 1,1,1. |
| `Player/Visual` | sahne | Boş bir pivot, ayak hizasında `0,-1,0`. Animator bunun üzerinde ve Apply Root Motion kapalı. |
| `Visual/Body`, `Visual/Nose` | sahne | Gördüğümüz küp ve burun. |
| `M4PlayerAnimator` | `W09/` | Her karede `MoveSpeed` değerini gönderir. Zıplamada `Jump` tetiğini, yük alınıp bırakılınca `Carrying` bool'unu ayarlar. |
| Klipler ve controller'lar | `Assets/Project/Art/Animations/Map4/` | `M4_Idle`, `M4_Walk`, `M4_CarryWalk`, `M4_Jump`, `M4_GameOver_Show` · `M4_Player.controller`, `M4_GameOverPanel.controller` |

**Animator:** `M4_Idle` ⇄ `M4_Walk` / `M4_CarryWalk` geçişleri `MoveSpeed > 0.5` veya `< 0.5` ile olur, `Carrying` ikisi arasında seçim yapar. Bu geçişlerde Has Exit Time kapalı, süre 0.1 s. `Any State → M4_Jump` geçişi `Jump` tetiğiyle olur, `M4_Jump → M4_Idle` ise klip bitince (Has Exit Time açık).

**Bitiş ekranı:** GameOverPanel'de Canvas Group ve Animator var, Update Mode **Unscaled Time**. Tur bitince `timeScale = 0` olsa da panel yarım saniyede belirir ve büyür.

## Feel notes

| Animasyon | Gövde ne yapıyor | Oyuncu ne anlıyor |
|---|---|---|
| `M4_Idle` | 1 s'de bir nefes alıyor (Scale Y 1 → 1.05) | "Canlıyım, seni bekliyorum." |
| `M4_Walk` | ±6° sağa sola yalpalıyor, saniyede 2 kez | "Yürüyorum, bu hızda." |
| `M4_CarryWalk` | Daha alçak ve geniş duruyor (0.92 / 1.05), ±4° yavaş yalpalıyor | "Elimde meyve var, ağırım." Kütle artınca zıplamanın zayıflamasıyla da uyumlu. |
| `M4_Jump` | Önce uzuyor (0.8×1.25), sonra basılıyor (1.15×0.85), ⅓ s'de oturuyor | "Kalktım… indim." |
| Tur sonu | Gövde donuyor (Animator Normal modda), panel belirip büyüyor | "Dünya durdu, sonuç bu." |

**Dikkat, birinci şahıs:** W07'den beri kamera gözde ve oyuncunun kendi gövdesi `ShadowsOnly`. Bu yüzden oyuncu animasyonu sadece **gölgede** görüyor. Freeze-Frame testi için Scene view'e ya da gölgeye bakılmalı.

**Ağır yük + zıplama:** Ağır meyveyle zıplama alçalıyor ama esneme aynı kalıyor. Bu fazla mı? Testte bakılacak.

### Freeze-Frame testi (oyunu hiç oynamamış biriyle)

| # | Duraklatılan an | "Oyuncu şu an ne yapıyor?" | Doğru mu? | Düzeltme |
|---|---|---|---|---|
| 1 | | | | |
| 2 | | | | |
| 3 | | | | |

## W10 — Ses ve Geri Bildirim

**Kurulum:** Map_4 açıkken menüden **Tools → Map4 → Hafta 10 Ses ve Geri Bildirim Kur**, ardından **Ctrl+S**. Bu adımı tekrar çalıştırmak bir şeyi bozmaz. Prefablar zaten varsa onlara dokunmaz, yani elle yapılan ayarlar kalır.

| Parça | Nerede | Ne yapar |
|---|---|---|
| Sesler | `Assets/Map4ACM/Audio/W10_Sounds/` | Ders paketindeki 6 wav dosyası (pickup, deliver, jump, hit, round_over, music_loop) |
| `M4_GameMixer` | `Assets/Map4ACM/Audio/` | Master altında Music ve SFX grupları var. `MusicVolume` ve `SfxVolume` script'e açık. |
| `Player` → Audio Source | sahne | Oyuncunun hoparlörü: 2D, Play On Awake kapalı, çıkışı SFX. Meyve blip'i, zıplama ve çarpma sesleri buradan çalar. |
| `Exit` → Audio Source | sahne | Teslim zili buradan çalar. |
| `Audio` | sahne | Müzik çalar (0.4 ses, Loop açık, çıkışı Music) ve `M4VolumeSettings` bu nesnede. |
| `GameOverPanel` → Audio Source | sahne | `round_over` Play On Awake ile çalar. Panel açılınca jingle gelir, timeScale 0 sesi durdurmaz. |
| `MusicSlider`, `SfxSlider` | GameOverPanel | Ses seviyesi `M4_music` / `M4_sfx` anahtarlarıyla PlayerPrefs'e kaydedilir. |
| `M4Burst.prefab` | `Assets/Map4ACM/` | 30 altın parçacık bir anda çıkar. Stop Action Destroy olduğu için kendini siler. |
| `M4Popup.prefab` + `M4Popup` | `Assets/Map4ACM/`, `W10/` | Dünyada duran 3D yazı: 1 s yükselir, solar ve silinir. Varsayılan rengi turuncu, kayıpta kırmızı. |

**Birinci şahıs farkı:** Derste patlama ve "+3" kargonun yanında çıkıyor. Bizde yük kafada ve görünmüyor, bu yüzden ikisi de **gözün 3 m önünde** çıkıyor (`M4Popup.InFrontOfEyes`). Slayttaki hız 6 parçacıkları yüzümüze fırlatıyordu, 4'e düşürüldü.

## Feedback notes

| Oyuncu… | Cevap | Büyüklük |
|---|---|---|
| meyve alır | kısa `pickup` blip'i | küçük: birkaç saniyede bir olur |
| zıplar | `jump`, yarım ses | en küçük: 50. seferde de rahatsız etmesin |
| diken böceğine çarpar | `hit` + kamera sarsıntısı (W05) + yük düştüyse kırmızı "-3" | orta: kötü bir olay, ses ve görüntü birlikte |
| çıkışta teslim eder | `deliver` zili + altın patlama + turuncu "+3" | büyük: oyunun amacı bu. Boş elle girince hiçbir şey olmaz. |
| 90 saniye oynar | döngüdeki müzik | arka plan |
| süre biter | `round_over` jingle'ı + bitiş ekranı | en büyük: dünya durur |
| sesi fazla bulur | bitiş ekranında hatırlanan iki slider | — |

### Gözler kapalı / ses kapalı testi (başka gruptan biriyle)

| Test | Fark edilmeyen an | Değişiklik |
|---|---|---|
| Gözler kapalı ("aldım!", "teslim!", "bitti!") | | |
| Ses kapalı (Game view → Mute Audio) | | |
