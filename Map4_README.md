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
