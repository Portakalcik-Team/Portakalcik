# Portakalcık · Yapay zekâ asistanları için notlar

Bu dosya, projede çalışan yapay zekâ asistanları (Claude, Codex, Cursor, Copilot…) içindir. Bir ekip üyesi senden
kendi haritası için bir şey istediğinde önce burayı oku.

## Proje

- Unity 6 (6000.6), URP 17, Cinemachine 3, yeni Input System, TextMeshPro. Sınıf projesi, 10 kişilik ekip.
- 11 harita: `Assets/Scenes/Map_0.unity` (eğitim) … `Map_10.unity`. **Her haritanın bir sahibi var.**
- Oyunun kuralları (canavar canları, bölgesel hasar, portakal ekonomisi, puan, ölüm, harita ölçüleri):
  `Portakalcik_Oyun_Tasarimi.md` (güncel, bağlayıcı). `Portakalcik_Denge_Sistemi.md` ve
  `Portakalcik_Harita_Tasarimlari.md` eski v1.0 taslaklardır; çelişirlerse güncel döküman geçerlidir.

## En önemli kural: haritalar tamamen bağımsız

**Ortak kod, ortak HUD, ortak silah, ortak prefab YOK.** Her harita kendi oyuncusunu, ekranını (HUD), silahını,
canavarlarını, ağaçlarını ve çıkışını kendi klasöründe yapar. Böylece kimsenin değişikliği başkasını bozmaz.

1. **Sadece istenen haritanın klasörüne dokun.** Başka haritanın scriptine, sahnesine, prefab'ına, malzemesine yazma.
2. **Başka haritanın koduna bağımlı olma.** Başka haritadan bir şey beğendiysen kopyala ve kendi önekinle yeniden
   adlandır (ör. Map4'ün `M4MonsterAI`'ı → Map7'de `M7MonsterAI`), kendi klasörüne koy.
3. Sınıf adları harita önekiyle başlar (`M4…`, `Map7_…`, `M10…`): aynı adlı iki sınıf bütün projenin derlemesini bozar.
4. Ortak klasöre (`Assets/Project/Scripts/Shared` vb.) yeni şey ekleme.
5. Editör kurulumları **menü** olarak yazılır (`Tools/MapN/...`) ve **tekrar çalıştırılabilir** olmalı.
6. Kod yorumları Türkçe; çevredeki dosyanın üslubuna uy.

## Haritalar arası veri: ortak anahtarlar (kod değil)

Tek ortak şey, portakal/puan/can'ın bir haritadan diğerine geçtiği **PlayerPrefs anahtar adlarıdır**. Her harita
bunları **kendi koduyla** okur/yazar. Ayrıntı: tasarım dökümanı **2.7 Haritalar arası veri**.

| Anahtar | Ne zaman yazılır | Ne zaman okunur |
|---|---|---|
| `Portakalcik_Portakal`, `Portakalcik_Puan`, `Portakalcik_Can` | Çıkışta / ölümde | Harita açılırken (başka haritadan gelindiyse) |
| `Portakalcik_DususlaGeldi` (1/0) | Çıkışta (düşüşle bittiyse 1) | Açılırken: 1 ise gökten düşerek başla, sonra 0 yap |
| `Portakalcik_Giris_N_Portakal`, `Portakalcik_Giris_N_Puan` | N. seviye açılır açılmaz | Ölümde: N+1'de ölen, N'ye bu değerle döner (− ölünen seviye × 50) |

- Çıkışta `Map_<N+1>`, ölümde `Map_<N−1>` yüklenir (Seviye 1'de ölünce aynı seviye). Sahneler Build Settings'te.
- Doğrudan bir sahneden başlanırsa (editör testi) eski kayıtlar okunmaz: 0 portakal, 0 puan, 100 can.
- Örnek uygulama: `Assets/Project/Scripts/Map4_AhmetCan/Oyun/M4Session.cs` (okuma/yazma), `M4Level.cs` (çıkış, ölüm).

## Harita geçişi (düşüş) ve ölüm kuralı: her haritada kendi kopyası

Bütün haritalar Map4 gibi çalışır: çıkışta oyuncu deliğe düşer ve `Map_<N+1>` gökten düşerek başlar, ölünce bir alt
seviyeye o seviyenin giriş değerleriyle döner (− N × 50 puan). Her haritanın kendi önekli kopyası **kendi klasöründeki
`Gecis/`** altındadır (ortak kod değil):

| Dosya | Ne yapar |
|---|---|
| `<önek>LevelFlow.cs` | Oturum (portakal/puan/can, ortak anahtarlar), çıkış, ölüm, Seviye 10 sonu. Sahne açılınca kendiliğinden kurulur. |
| `<önek>LevelFlowHarita.cs` | Haritaya bağlanan kısım: oyuncu, değerlerin haritadaki yeri, çıkışta durdurulacaklar. **Haritanın sahibi burayı düzenler.** |
| `<önek>FallFx.cs`, `<önek>FallingHuman.cs` | Düşüş animasyonu, karartma, can çubuğu (canı akışta tutulan haritalar için) |
| `<önek>PauseMenu.cs` | ESC menüsü: Devam Et, Haritayı Yeniden Başlat (bu haritanın başı, girişteki portakal/puanla, ceza yok), Oyunu Baştan Başlat (kayıtlar silinir, Map_0). Akış kurar; Map4'te `Oyun/M4PauseMenu.cs`, Map7/Map9'da kendi `Level`/`Round`'ları. |
| `<önek>LevelExit.cs` + `Editor/<önek>ExitSetup.cs` | Çıkışı olmayan haritalarda çıkış tetikleyicisi (Map0, Map3, Map6; menü: `Çıkışı Kur`) |

- Haritanın kendi kodu çıkışta `<önek>LevelFlow.ExitReached()`, can bitince `<önek>LevelFlow.PlayerDied()` çağırır;
  canı akışta tutulan haritalarda (Map0, Map3, Map5, Map8) canavar `<önek>LevelFlow.Damage(n)` çağırır.
- Map7 ve Map9 kendi `Session`/`Level` dosyalarını kullanır; onlara yalnızca `FallFx`/`FallingHuman` eklendi.
- Geçiş sırasında oyuncu kapatılmaz, gizlenir (`FallFx.Hide`): o an doğan canavarlar `FindWithTag("Player")` ile bulabilsin.

## Örnek: Map4 (sadece örnek, ortak değil)

Map4'ün her şeyi kendi klasöründe: kod `Assets/Project/Scripts/Map4_AhmetCan`, varlıklar `Assets/Map4ACM`.
Tasarım dökümanının kurallarını eksiksiz uygular. Bir şeyi kendi haritana istiyorsan **kopyala, önekini değiştir,
kendi değerlerini ver**; Map4 dosyalarına bağlanma.

| Özellik | Map4 dosyaları |
|---|---|
| Oturum (portakal/puan/can, anahtarlar, ölüm kuralı) | `Oyun/M4Session.cs` |
| Seviye yöneticisi, haritalar arası düşüş, ölüm | `Oyun/M4Level.cs`, `Oyun/M4FallingHuman.cs` |
| Oyun ekranı (süre, puan, can, portakal, mini harita) | `Oyun/M4GameHUD.cs`, `Editor/M4HudSetup.cs`, `Assets/Map4ACM/Prefablar/M4_HUD.prefab` |
| Portakal ağacı (E basılı tut, portakallar tek tek düşer, sesler) | `Oyun/M4OrangeTree.cs`, `Editor/M4OrangeTreeSetup.cs` |
| Canavar yapay zekâsı (alanda gezin, görünce kovala, 0.9× hız, vur) | `M4MonsterAI.cs`, `M4MapData.cs` |
| Canavar canı, ölüm, puan (HP × 10) | `M4MonsterHealth.cs` |
| Bölgesel hasar: kafa 6 (+0.5 sn sersem), gövde 3, kol/bacak 2 | `M4HitZone.cs`, `M4Hitboxes.cs` |
| Portakal bazukası (sol tık, 15 m/s, stoktan 1) | `M4OrangeLauncher.cs`, `M4OrangeProjectile.cs`, `Editor/M4BazookaSetup.cs` |
| Silah duvara girmesin (ayrı kamera) | `M4WeaponCamera.cs` |
| Sesler: adım, canavar, sırayla hasar sesi | `M4Footsteps.cs`, `M4MonsterVoice.cs`, `M4PlayerVoice.cs`, `Editor/M4SoundSetup.cs` |
| Zıplama (metre cinsinden, hızlı iniş, kasa üstüne çıkma) | `W04/M4PlayerJump.cs`, `W04/M4PlayerMove.cs` |
| Çıkış girdabı (yaklaşınca çeker, merkezde düşüş) | `M4VortexPull.cs`, `Editor/M4VortexSetup.cs`, `Assets/Map4ACM/Girdap/` |
| .glb modeli prefab'a çevirme (projede glTF içe aktarıcı yok) | `Editor/M4GlbPrefabBuilder.cs` |

## Bilinen tuzaklar

- **Enter Play Mode ayarlarında Domain/Scene Reload kapalı:** static alanlar Play'ler arasında kalır.
  Static durum tutan sınıflarda `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` ile sıfırla.
- Editör kodunda Unity nesneleriyle `??` / `?.` kullanma (editördeki "sahte null"); `!= null` ile kontrol et.
- Hazır paketlerin Standard malzemeleri URP'de pembe görünür: URP/Lit'e çevir.
- glTF'in metal/pürüzlülük dokusunu doğrudan URP metal haritası yapma: kanallar farklı (glTF G = pürüzlülük, B = metal).
- Rigidbody'li oyuncu inişte duraksıyorsa sebep sürtünmedir: sürtünmesi 0, `frictionCombine = Minimum` fizik malzemesi ver.
- Yürüme scripti hızı her fizik adımında ayarlıyorsa `AddForce` ile itme/çekme etkisiz kalır; konumu kaydır.

## Git

- Herkes kendi dalında çalışır (`AhmetCan`, `OsmanEmre` …); birleşik sürüm `Test` → `main`.
- **Sadece kendi dosyalarını commit'le.** Unity'nin başka haritaların dosyalarında yaptığı yuvarlama farklarını
  (`_Color: 0.78431374 → 0.7843137`), `LiberationSans SDF - Fallback.asset`'i ve `ProjectSettings.asset`'teki
  `runInBackground` değişikliğini commit'leme.
- GitHub tek dosyada 100 MB, tek push'ta ~2 GB sınırı var: büyük paketlerin 4K dokularını 1024'e küçült,
  kullanılmayan demo dosyalarını ekleme.
- Proje ayarları (`ProjectSettings/*`) herkesin; katman/etiket eklemek `TagManager.asset`'te çakışır, önce haber ver.
  Dolu katmanlar: 3 Ground, 31 Silah (Map4 kullanıyor).
- Commit mesajları kısa ve Türkçe.
