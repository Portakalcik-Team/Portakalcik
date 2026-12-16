# 🍊 Portakalcık — Oyun Tasarım Dokümanı

> **Tür:** 3D birinci şahıs labirent / keşif ve savaş oyunu · **Motor:** Unity · **Oyuncu:** Tek kişilik
> **Kontroller:** WASD + fare · **Seviye:** 10 seviye + 1 eğitim haritası

---

## 1. Oyunun Özeti

Oyuncu, portakal fırlatan bir "patates tabancası" taşıyan bir insandır. 10 labirent haritasında çıkışı arar. Labirentlerde gizli ağaçlardan portakal toplar ve bu portakallarla canavarlarla savaşır.

**Amaç:** Portakal toplamak, canavarlarla savaşmak ve çıkışa ulaşmak.

**Temel gerilimler:**
- **Savaş mı, kaç mı?** Savaşmak puan ve korunan ağaçları getirir ama portakal harcatır. Kaçmak portakalı korur ama o ağaçlar ve puan kaçar.
- **Hız mı, keşif mi?** Hızlı bitirmek süre bonusu getirir. Keşif ise daha çok ağaç, yani daha çok cephane demektir.

---

## 2. Oynanış

### 2.1 Portakal

- Oyundaki **tek meyve** ve **tek cephanedir**.
- Ağaçlardan **E tuşunu basılı tutarak** toplanır.
- Fare sol tık ile fırlatılır. Hasar, canavarın **vurulan bölgesine** göre değişir:

  | Bölge | Hasar | Ek etki |
  |---|---|---|
  | 🎯 Kafa | **6** (×2) | Canavar **0.5 sn sersemler**: durur, başlamış saldırısı boşa gider |
  | 🟠 Gövde | **3** (temel değer) | — |
  | 🦵 Kol / Bacak | **2** | — |

  Portakal ilk hangi bölgeye değerse o sayılır (gövdenin önündeki kola atılan portakal kola çarpar). Diken Böceği'nin kafası önündedir: önden atılan portakal kafaya, yandan ya da arkadan atılan gövdeye gelir. Böceğin zırhı yoktur.
- Iskalanan portakal kaybolur, tekrar toplanamaz.
- Seviye sonunda elde kalan portakalların **tamamı** sonraki seviyeye aktarılır. Stok sınırı yoktur.
- Seviye 1 **0 portakalla** başlar. Eğitim haritasındaki portakallar Seviye 1'e aktarılmaz.

### 2.2 Ağaçlar

Tek ağaç türü portakal ağacıdır. Ağaçlar çoğunlukla çıkmaz yollarda saklanır.

| Ağaç türü | Tanım | Verim |
|---|---|---|
| **Serbest ağaç** | Savaşmadan ulaşılabilir | Seviyenin portakal toplamından, korunan ağaçların payı düşüldükten sonra kalan miktar serbest ağaçlara dağıtılır |
| **Korunan ağaç** | Ancak bir canavarın bulunduğu koridordan geçerek ulaşılabilir | **Bekçi canavarı öldürmek için gereken portakal + 2**. Aynı bekçinin arkasında birden fazla ağaç varsa bu toplam ağaçlara bölünür |

> **Örnek:** Seviye 7'de Gölge Yarasa 15 HP'dir, 5 portakalla ölür. Arkasındaki ağaç **7 portakal** verir. Öldüren oyuncunun portakalı 2 artar ve canavar puanı alır. Öldürmeyen oyuncu o ağaca ulaşamaz.

### 2.3 Savaş

- Canavar öldürmek **isteğe bağlıdır**. Her haritada çıkışa savaşmadan ulaşılabilir.
- Öldürmenin karşılığı: **canavar puanı** ve (bekçiyse) **korunan ağacın portakalları**.
- Öldürmenin bedeli: harcanan portakal ve alınan hasar.
- Haritalarda kapı veya kısayol yoktur. Çıkış her zaman açıktır.

### 2.4 Can ve ölüm

- Oyuncu **100 HP** ile başlar. Canavarlar yaklaşınca saldırır.
- Ölen oyuncu **bir alt seviyenin başından** yeniden başlar.
- Portakal stoku ve puan, o alt seviyeye **ilk girildiği andaki** değerlere döner. Puandan ayrıca `öldüğü seviye × 50` düşülür.
- Yeniden oynanan seviyenin canavarları ve ağaçları sıfırlanır.
- **Seviye 1'de ölürse:** Seviye 1'in başından 0 portakal ve 0 puanla başlar. Puan 0'ın altına düşmez. Eğitim haritasına dönülmez.
- Game over yoktur.

> **Örnek:** Oyuncu 4. seviyeye 12 portakal ve 3.400 puanla girdi, 5. seviyeye 20 portakal ve 5.100 puanla geçti. 5. seviyede öldü.
> → 4. seviyenin başından **12 portakal** ve **3.400 − 5 × 50 = 3.150 puanla** yeniden başlar.

### 2.5 Mini harita

- **M** tuşuyla açılan **yuvarlak** harita.
- Yalnızca keşfedilen yollar görünür, gerisi karanlıktır (fog of war).
- Çıkışın yönü dairenin kenarında gösterilir ve oyuncunun baktığı yöne göre döner.

### 2.6 Seviye geçişi ve oyun sonu

1. Oyuncu çıkışa ulaşır.
2. **Bilgi ekranı** açılır: haritadaki canavar ve ağaç sayıları, seviye puanı, sonraki seviyeye aktarılan portakal.
3. Oyuncu onaylayınca sonraki seviye başlar.
4. 10. seviyenin sonunda kalan portakallar puana çevrilir. **Final ekranında** yerel liderlik tablosu ve oyuncunun sırası gösterilir.

### 2.7 Haritalar arası veri (ortak anahtarlar)

Her harita **tamamen bağımsızdır**: ortak script, ortak HUD, ortak silah ya da ortak prefab yoktur. Her harita kendi
oyuncusunu, ekranını, silahını ve canavarlarını kendi klasöründe yapar. Haritalar arasında taşınması gereken değerler
(portakal, puan, can, ölüm kuralı) yalnızca aşağıdaki **PlayerPrefs anahtarlarıyla** geçer. Her harita bu anahtarları
**kendi koduyla** okur ve yazar.

| Anahtar | Tür | Kim yazar | Kim okur |
|---|---|---|---|
| `Portakalcik_Portakal` | int | Çıkışta (ve ölümde) biten harita | Sonraki (ya da dönülen) harita, açılışta |
| `Portakalcik_Puan` | int | Aynı | Aynı |
| `Portakalcik_Can` | int (1–100) | Aynı | Aynı |
| `Portakalcik_DususlaGeldi` | int (1/0) | Çıkışta biten harita (düşüşle bittiyse 1) | Açılan harita: 1 ise gökten düşerek başlar, sonra 0 yapar |
| `Portakalcik_Giris_N_Portakal` | int | N. seviye, açılır açılmaz | Ölüm kuralı: N+1. seviyede ölen oyuncu N'ye bu değerle döner |
| `Portakalcik_Giris_N_Puan` | int | Aynı | Aynı (− ölünen seviye × 50) |

- **Çıkışta:** Portakal, Puan, Can ve DususlaGeldi yazılır, sonra `Map_<N+1>` yüklenir.
- **Ölümde:** Dönülecek seviyenin `Giris_` değerleri okunur, ceza düşülür. Sonuç Portakal ve Puan anahtarlarına yazılır, Can = 100, DususlaGeldi = 0. Sonra `Map_<N−1>` yüklenir.
- **Açılışta:** Harita başka bir haritadan gelindiyse anahtarları okur. Doğrudan o sahneden başlandıysa (editörde test) 0 portakal, 0 puan ve 100 can ile başlar; önceki oyunun kayıtlarını okumaz.
- **Seviye 1** her zaman 0 portakal ve 0 puanla başlar. Eğitim haritası (Map_0) anahtar yazmaz.
- Örnek uygulama: `Assets/Project/Scripts/Map4_AhmetCan/Oyun/M4Session.cs`.

---

## 3. Canavarlar

### 3.1 Türler

| # | Canavar | Hız (Oyuncu=1.0) | Saldırı Hızı | Özellik |
|---|---|---|---|---|
| 1 | 🐛 **Diken Böceği** | 0.4 (çok yavaş) | 2.0s | Kolay hedef, düşük hasar |
| 2 | 🦇 **Gölge Yarasa** | 1.2 (oyuncudan hızlı!) | 1.0s | Uçar, hızlı ama kırılgan |
| 3 | 🦊 **Orman Tilkisi** | 0.9 (neredeyse eşit) | 1.5s | Dengeli, kaçabilir |
| 4 | 🪨 **Kök Golemi** | 0.3 (çok yavaş) | 2.5s | Tank, yavaş ama güçlü |
| 5 | ⚔️ **Labirent Muhafızı** | 0.7 | 1.8s | Boss, sadece son seviyelerde |

### 3.2 Can (HP)

**Formül:** `TypeBase + (seviye - 1) × TypeGrowth`

| Canavar | Base HP | Büyüme/Seviye | Sv.1 | Sv.2 | Sv.3 | Sv.4 | Sv.5 | Sv.6 | Sv.7 | Sv.8 | Sv.9 | Sv.10 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 🐛 Diken Böceği | 6 | +1 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 | 15 |
| 🦇 Gölge Yarasa | 9 | +1 | 9 | 10 | 11 | 12 | 13 | 14 | 15 | 16 | 17 | 18 |
| 🦊 Orman Tilkisi | 12 | +2 | 12 | 14 | 16 | 18 | 20 | 22 | 24 | 26 | 28 | 30 |
| 🪨 Kök Golemi | 18 | +2 | 18 | 20 | 22 | 24 | 26 | 28 | 30 | 32 | 34 | 36 |
| ⚔️ Labirent Muhafızı | 24 | +3 | 24 | 27 | 30 | 33 | 36 | 39 | 42 | 45 | 48 | 51 |

### 3.3 Öldürmek için gereken portakal (HP ÷ 3, yukarı yuvarlanır)

> Bu tablo **gövde isabetini** (3 hasar) esas alır ve ekonomi hesaplarının (korunan ağaç +2, savaşmanın kârı) temelidir. Kafaya nişan alan oyuncu yaklaşık yarısı kadar portakal harcar; kol/bacağa atan ise yaklaşık 1.5 katı.

| Canavar | Sv.1 | Sv.3 | Sv.5 | Sv.7 | Sv.10 |
|---|---|---|---|---|---|
| 🐛 Diken Böceği | **2** | 3 | 4 | 4 | **5** |
| 🦇 Gölge Yarasa | **3** | 4 | 5 | 5 | **6** |
| 🦊 Orman Tilkisi | **4** | 6 | 7 | 8 | **10** |
| 🪨 Kök Golemi | **6** | 8 | 9 | 10 | **12** |
| ⚔️ Labirent Muhafızı | **8** | 10 | 12 | 14 | **17** |

### 3.4 Saldırı hasarı (oyuncuya)

**Formül:** `TypeBaseDMG + (seviye - 1) × TypeDMGGrowth`

| Canavar | Base DMG | Büyüme | Sv.1 | Sv.3 | Sv.5 | Sv.7 | Sv.10 |
|---|---|---|---|---|---|---|---|
| 🐛 Diken Böceği | 4 | +1 | **4** | 6 | 8 | 10 | **13** |
| 🦇 Gölge Yarasa | 6 | +1 | **6** | 8 | 10 | 12 | **15** |
| 🦊 Orman Tilkisi | 7 | +1.5 | **7** | 10 | 13 | 16 | **21** |
| 🪨 Kök Golemi | 10 | +2 | **10** | 14 | 18 | 22 | **28** |
| ⚔️ Labirent Muhafızı | 12 | +2 | **12** | 16 | 20 | 24 | **30** |

### 3.5 Oyuncu dayanıklılığı (100 HP ile kaç vuruş kaldırır?)

| Canavar | Sv.1 (vuruş) | Sv.5 (vuruş) | Sv.10 (vuruş) | Tehlike |
|---|---|---|---|---|
| 🐛 Diken Böceği | 25 vuruş | 12 vuruş | 7 vuruş | 🟢 Düşük |
| 🦇 Gölge Yarasa | 16 vuruş | 10 vuruş | 6 vuruş | 🟡 Orta (hızlı!) |
| 🦊 Orman Tilkisi | 14 vuruş | 7 vuruş | 4 vuruş | 🟡 Orta |
| 🪨 Kök Golemi | 10 vuruş | 5 vuruş | 3 vuruş | 🔴 Yüksek |
| ⚔️ Labirent Muhafızı | 8 vuruş | 5 vuruş | 3 vuruş | 🔴 Çok Yüksek |

### 3.6 Seviyelere göre canavar dağılımı

| Seviye | 🐛 Diken | 🦇 Yarasa | 🦊 Tilki | 🪨 Golem | ⚔️ Muhafız | Toplam |
|---|---|---|---|---|---|---|
| 1 | 2 | — | — | — | — | **2** |
| 2 | 2 | 1 | — | — | — | **3** |
| 3 | 1 | 1 | 1 | — | — | **3** |
| 4 | 3 | 2 | 2 | — | — | **7** |
| 5 | 2 | 2 | 2 | 2 | — | **8** |
| 6 | 4 | 2 | 2 | 2 | — | **10** |
| 7 | 2 | 4 | 2 | 2 | — | **10** |
| 8 | 2 | 5 | 5 | 2 | — | **14** |
| 9 | 3 | 5 | 3 | 3 | 1 | **15** |
| 10 | 3 | 6 | 6 | 3 | 1 | **19** |

Sayılar harita ölçeğiyle artar: her türün temel sayısı (Seviye 1 ölçeğindeki referans dağılım) seviyenin ölçeğiyle çarpılır ve yuvarlanır (x.5 yukarı). Örnek: Seviye 4 (1.6x) temel dağılımı 2 Diken, 1 Yarasa, 1 Tilki → 3, 2, 2.

Yeni canavar türleri kademeli olarak tanıtılır. Labirent Muhafızı **boss** olduğu için ölçekle çoğalmaz. Yalnızca Seviye 9 ve 10'da, birer tane çıkar.

---

## 4. Portakal Ekonomisi

Her seviyedeki toplam portakal, o seviyedeki tüm canavarları öldürmeye yeter ve biraz fazla kalır. Ağaç sayısı, canavar sayısı gibi ölçekle artar (temel ağaç sayısı × ölçek). Seviye fazlası da ölçekle büyür (temel fazla × ölçek), böylece büyük haritalarda stok daha hızlı birikir.

| Seviye | Ölçek | Ağaç | Toplam Portakal | Korunan ağaç verimi | Serbest ağaçlar toplamı | Gereken (tüm canavarlar) | Seviye fazlası | Biriken stok* |
|---|---|---|---|---|---|---|---|---|
| 1 | 1.0x | 2 | **6** | — | 6 (2 ağaç) | 4 | +2 | 2 |
| 2 | 1.2x | 4 | **17** | — | 17 (4 ağaç) | 10 | +7 | 9 |
| 3 | 1.4x | 4 | **20** | — | 20 (4 ağaç) | 13 | +7 | 16 |
| 4 | 1.6x | 5 | **32** | 5 | 27 (4 ağaç) | 29 | +3 | 19 |
| 5 | 1.8x | 7 | **63** | — | 63 (7 ağaç) | 50 | +13 | 32 |
| 6 | 2.0x | 8 | **70** | — | 70 (8 ağaç) | 62 | +8 | 40 |
| 7 | 2.2x | 11 | **73** | 7 | 66 (10 ağaç) | 64 | +9 | 49 |
| 8 | 2.4x | 14 | **129** | 7 | 122 (13 ağaç) | 107 | +22 | 71 |
| 9 | 2.6x | 16 | **137** | 7 (2 ağaç) | 130 (14 ağaç) | 127 | +10 | 81 |
| 10 | 2.8x | 20 | **189** | 13 | 176 (19 ağaç) | 164 | +25 | **106** |

\* *Biriken stok:* Oyuncu her seviyede tüm ağaçları toplayıp tüm canavarları hiç ıskalamadan öldürürse elinde kalan portakal. Iska yapan ya da canavarları atlayan oyuncunun stoku bundan farklı olur.

---

## 5. Puanlama

### 5.1 Puan kaynakları

| Puan Kaynağı | Hesaplama | Açıklama |
|---|---|---|
| ✅ **Seviye Tamamlama** | `500 + (seviye × 100)` | Seviyeyi bitirmek için temel puan |
| ⏱️ **Süre Bonusu** | `max(0, (ParSüresi - GeçenSüre)) × 3` | Her saniye erken bitirme = 3 puan |
| 👾 **Canavar Puanı** | `canavarın o seviyedeki HP'si × 10` | Her öldürülen canavar için |
| 🍊 **Kalan Portakal** | `oyun sonundaki stok × 20` | **Sadece oyunun sonunda bir kez** verilir. Stok seviyeler arasında taşındığı için her seviyede verilmez. |
| 💀 **Ölüm** | `alt seviyenin giriş puanı − (öldüğü seviye × 50)` | Alt seviyede ve öldüğü seviyede kazanılan puan silinir, üstüne küçük bir ceza düşülür |

**Savaşmak kârlı mı?** Bir canavarı öldürmek yaklaşık `HP ÷ 3` portakala mal olur. Bu portakallar oyun sonunda `HP ÷ 3 × 20 ≈ HP × 6.7` puan ederdi. Canavar ise `HP × 10` puan verir. Yani hiç ıskalamayan oyuncu her öldürmeden net kâr eder. İsabet oranı yaklaşık **%67**'nin altına düşerse öldürmek puan kaybettirir. Bekçi canavarlarda ise arkadaki ağacın +2 portakalı bu hesabı öldürme lehine çevirir.

### 5.2 Canavar puanı (HP × 10)

| Canavar | Sv.1 | Sv.3 | Sv.5 | Sv.7 | Sv.10 |
|---|---|---|---|---|---|
| 🐛 Diken Böceği | 60 | 80 | 100 | 120 | 150 |
| 🦇 Gölge Yarasa | 90 | 110 | 130 | 150 | 180 |
| 🦊 Orman Tilkisi | 120 | 160 | 200 | 240 | 300 |
| 🪨 Kök Golemi | 180 | 220 | 260 | 300 | 360 |
| ⚔️ Labirent Muhafızı | — | — | — | — | 510 (Sv.9: 480) |

### 5.3 Par süreleri

Par süresi de ölçekle artar: `Par = temel par × ölçek`. Temel par Seviye 1'de 120 sn, sonraki her seviyede 30 sn fazla (Seviye 10'da 420 sn).

| Seviye | Ölçek | Par Süresi | Dakika |
|---|---|---|---|
| 1 | 1.0x | 120 saniye | 2 dk |
| 2 | 1.2x | 180 saniye | 3 dk |
| 3 | 1.4x | 252 saniye | 4 dk 12 sn |
| 4 | 1.6x | 336 saniye | 5 dk 36 sn |
| 5 | 1.8x | 432 saniye | 7 dk 12 sn |
| 6 | 2.0x | 540 saniye | 9 dk |
| 7 | 2.2x | 660 saniye | 11 dk |
| 8 | 2.4x | 792 saniye | 13 dk 12 sn |
| 9 | 2.6x | 936 saniye | 15 dk 36 sn |
| 10 | 2.8x | 1176 saniye | 19 dk 36 sn |

### 5.4 Ölüm cezası

Asıl kayıp, iki seviyede kazanılan puanın silinmesidir. Tablodaki ceza bunun üstüne düşülür.

| Öldüğü Seviye | Ek Ceza |
|---|---|
| 1 | -50 puan |
| 2 | -100 puan |
| 3 | -150 puan |
| 4 | -200 puan |
| 5 | -250 puan |
| 6 | -300 puan |
| 7 | -350 puan |
| 8 | -400 puan |
| 9 | -450 puan |
| 10 | -500 puan |

### 5.5 En yüksek puan

> En iyi senaryo: Ölmeden, her seviyeyi par süresinden `60 sn × ölçek` erken bitirip, tüm canavarları hiç ıskalamadan öldürmek.

| Seviye | Tamamlama | Süre bonusu (erken bitirilen) | Canavar Puanı (hepsi) | **Seviye Maks** |
|---|---|---|---|---|
| 1 | 600 | 180 (60 sn) | 120 | **900** |
| 2 | 700 | 216 (72 sn) | 240 | **1.156** |
| 3 | 800 | 252 (84 sn) | 350 | **1.402** |
| 4 | 900 | 288 (96 sn) | 870 | **2.058** |
| 5 | 1.000 | 324 (108 sn) | 1.380 | **2.704** |
| 6 | 1.100 | 360 (120 sn) | 1.720 | **3.180** |
| 7 | 1.200 | 396 (132 sn) | 1.920 | **3.516** |
| 8 | 1.300 | 432 (144 sn) | 3.000 | **4.732** |
| 9 | 1.400 | 468 (156 sn) | 3.610 | **5.478** |
| 10 | 1.500 | 504 (168 sn) | 4.920 | **6.924** |
| **Oyun sonu** | | | Kalan portakal: 106 × 20 | **2.120** |

**Toplam oyun en yüksek puanı: ~34.170**

### 5.6 Rütbeler

| Derece | Puan Aralığı | Seviye |
|---|---|---|
| 🥇 S Rank | 30.500+ | Efsanevi |
| 🥈 A Rank | 23.500 - 30.499 | Harika |
| 🥉 B Rank | 17.000 - 23.499 | İyi |
| 📋 C Rank | 10.000 - 16.999 | Orta |
| 📋 D Rank | 0 - 9.999 | Geliştirilmeli |

---

## 6. Seviye Özet Tablosu

| Sv. | Ölçek | Canavar | Ağaç | Portakal | Gereken | Biriken stok | Par Süre | Tamamlama Puanı | Ölüm Cezası |
|---|---|---|---|---|---|---|---|---|---|
| 1 | 1.0x | 2 | 2 | 6 | 4 | 2 | 2 dk | 600 | -50 |
| 2 | 1.2x | 3 | 4 | 17 | 10 | 9 | 3 dk | 700 | -100 |
| 3 | 1.4x | 3 | 4 | 20 | 13 | 16 | 4 dk 12 sn | 800 | -150 |
| 4 | 1.6x | 7 | 5 | 32 | 29 | 19 | 5 dk 36 sn | 900 | -200 |
| 5 | 1.8x | 8 | 7 | 63 | 50 | 32 | 7 dk 12 sn | 1.000 | -250 |
| 6 | 2.0x | 10 | 8 | 70 | 62 | 40 | 9 dk | 1.100 | -300 |
| 7 | 2.2x | 10 | 11 | 73 | 64 | 49 | 11 dk | 1.200 | -350 |
| 8 | 2.4x | 14 | 14 | 129 | 107 | 71 | 13 dk 12 sn | 1.300 | -400 |
| 9 | 2.6x | 15 | 16 | 137 | 127 | 81 | 15 dk 36 sn | 1.400 | -450 |
| 10 | 2.8x | 19 | 20 | 189 | 164 | 106 | 19 dk 36 sn | 1.500 | -500 |

---

## 7. Ölçüler (Unity, 1 birim = 1 m)

| Öğe | Ölçü |
|---|---|
| Karakter | 1.8 m boy, 0.5 m yarıçap (Capsule Collider). Kamera 1.6 m (göz hizası) |
| Hareket hızı | Yürüme 5 m/s, depar 8 m/s |
| Duvar | 3.5 m yükseklik, 1 m kalınlık |
| Koridor | 3 m genişlik |
| Ağaç | 2.5 m yükseklik, 1.5 × 1.5 m taban |
| Portakal (mermi) | 0.2 m çaplı küre, fırlatma hızı ~15 m/s |
| 🐛 Diken Böceği | 0.5 m yükseklik, 1 m genişlik (yerde sürünür) |
| 🦇 Gölge Yarasa | 1.5 m yükseklikte uçar, 1 m kanat açıklığı |
| 🦊 Orman Tilkisi | 1 m yükseklik, 1.5 m uzunluk (hızlı, dar hitbox) |
| 🪨 Kök Golemi | 2.5 m yükseklik, 1.5 m genişlik (geniş ve yavaş hitbox) |
| ⚔️ Labirent Muhafızı | 3 m yükseklik (koridoru neredeyse kaplar) |

Bu ölçüler harita ölçeğiyle büyümez.

---

## 8. Haritalar

> **🤖 AI ve tasarımcılar için not:**
> - Her seviyenin **dış ölçüsü (dıştan dışa kenar uzunluğu) SABİTTİR** ve 8.3'teki tablodaki değere birebir eşit olmalıdır. Daha küçük ya da daha büyük yapılamaz.
> - Haritanın **içeriği tamamen serbesttir**: labirentin şekli, koridorların yolu, başlangıç ve çıkışın yeri, ağaçların ve canavarların tam konumu tasarımcıya kalmıştır.
> - Bu dökümandaki 13×13 çizimler **bağlayıcı değildir**. Yalnızca bir fikir/örnek yerleşim sunar. Birebir kopyalanması gerekmez.
> - Bir ağaç tasarımda bir canavarın arkasında kalırsa **korunan ağaç** olur. Verimini 8.2'deki 5. kurala göre hesapla, kalan portakalı serbest ağaçlara dağıt (6. kural). Seviyenin portakal toplamı değişmez. Seviye tablolarındaki korunan ağaçlar yalnızca örnek çizime göredir.
> - Uyulması zorunlu olanlar şunlardır: dış ölçü, seviyenin canavar sayısı ve türleri, ağaç sayısı ve portakal toplamı, 8.2'deki kurallar ve Bölüm 7'deki ölçüler.

### 8.1 Haritaların hazırlanması

Her harita, sorumlusu tarafından serbestçe tasarlanır. Haritanın **dış ölçüsü sabittir**, içi serbesttir. Bu bölüm yalnızca şunları sabitler: **dış ölçü**, konacak **canavarlar** (sayı ve tür), **ağaç sayısı** ve **portakal toplamı**. Her seviyedeki 13×13 çizim bir **örnek yerleşimdir** ve bağlayıcı değildir. Canavarların ve ağaçların nasıl yerleştirilebileceğine dair bir fikir verir. Çizimde gösterilmeyen ek canavar ve ağaçlar da dahil, tüm yerleşim tasarımcıya kalmıştır.

### 8.2 Harita kuralları

1. **Dış ölçü sabit:** Haritanın dıştan dışa kenar uzunluğu, 8.3'teki tabloda o seviye için verilen değere **tam olarak** eşit olmalı. Harita kare şeklindedir. İçerideki yerleşim serbesttir.
2. **Canavarlar ve ağaçlar:** Seviyenin ölçekli toplam canavar sayısı (türlere göre) ve ağaç sayısı eksiksiz konur. Nereye konacakları tasarımcıya kalmıştır. Örnek çizimdeki yerler yalnızca öneridir. Canavarlar ve ağaçlar haritaya dengeli dağıtılmalı, tek bir bölgede kümelenmemeli.
3. **Çıkışa savaşmadan ulaşılabilmeli.** Başlangıçtan çıkışa, hiçbir canavarın durduğu koridordan geçmeyen en az bir yol olmalı. Canavar öldürmek isteğe bağlıdır.
4. **Kapı ve kısayol yok.** Canavar öldürmek hiçbir kapıyı açmaz. Çıkış her zaman açıktır.
5. **Korunan ağaç kuralı:** Bir ağaca ancak bir canavarın (veya birkaç canavarın) bulunduğu koridordan geçerek ulaşılabiliyorsa, o ağacın verimi **bekçi canavarları öldürmek için gereken portakal + 2** olur. Örnek: Sv.7'de Yarasa 5 portakalla ölür → arkasındaki ağaç 7 portakal verir. Öldüren oyuncunun portakalı artar, öldürmeyen o ağacı alamaz. Aynı bekçinin arkasında birden fazla ağaç varsa bu toplam ağaçlara bölünür.
6. **Serbest ağaçlar:** Seviyenin geri kalan portakalı (Bölüm 4'teki seviye toplamı − korunan ağaçlar) savaşmadan ulaşılan ağaçlara dağıtılır. Seviye 1 sıfır portakalla başladığı için her seviyede en az bir serbest ağaç olmalı.
7. Ağaçlar tercihen **çıkmaz yollarda** saklanır. Keşfi ödüllendirir.
8. Koridor genişliği (3 m), duvar yüksekliği (3.5 m) ve karakter ölçüleri **ölçekle büyümez** (Bölüm 7). Ölçek büyüdükçe harita genişler, koridorlar aynı kalır, yani labirent daha çok hücre içerir.

### 8.3 Ölçek

**Temel ölçek:** Seviye 1 = **1x** = 13×13 hücrelik grid, hücre 3 m → **39 × 39 m**.
**Formül:** `Ölçek = 1 + (seviye − 1) × 0.2` (1x, 1.2x, 1.4x, 1.6x, …). Ölçek, haritanın **kenar uzunluğuna** uygulanır.
**Kural:** Tablodaki dış ölçü **sabittir**. Harita bu ölçüden ne küçük ne büyük olabilir. Ölçünün içindeki her şey serbesttir.

| Seviye | Ölçek | Dış ölçü (sabit, dıştan dışa) | Yaklaşık grid (3 m hücre) |
|---|---|---|---|
| 0 (Eğitim) | 1.0x | **39 × 39 m** | 13 × 13 |
| 1 | **1.0x** | **39 × 39 m** | 13 × 13 |
| 2 | **1.2x** | **46.8 × 46.8 m** | 15 × 15 |
| 3 | **1.4x** | **54.6 × 54.6 m** | 18 × 18 |
| 4 | **1.6x** | **62.4 × 62.4 m** | 20 × 20 |
| 5 | **1.8x** | **70.2 × 70.2 m** | 23 × 23 |
| 6 | **2.0x** | **78 × 78 m** | 26 × 26 |
| 7 | **2.2x** | **85.8 × 85.8 m** | 28 × 28 |
| 8 | **2.4x** | **93.6 × 93.6 m** | 31 × 31 |
| 9 | **2.6x** | **101.4 × 101.4 m** | 33 × 33 |
| 10 | **2.8x** | **109.2 × 109.2 m** | 36 × 36 |

### 8.4 Sembol rehberi

```
█ = Duvar                    Canavarlar:
. = Yol (yürünebilir alan)   1 = 🐛 Diken Böceği
S = Giriş (Start)            2 = 🦇 Gölge Yarasa
E = Çıkış (Exit)             3 = 🦊 Orman Tilkisi
p = 🍊 Portakal Ağacı        4 = 🪨 Kök Golemi
                             5 = ⚔️ Labirent Muhafızı
```

---

## 9. Seviyeler

### 9.1 Karşılaştırma

| Sv. | Tema | Ölçek | Canavar | Ağaç | Korunan ağaç | Toplam portakal | Zorluk |
|---|---|---|---|---|---|---|---|
| 0 | İlk Hasat (Eğitim) | ≤1.0x | 2 | 3 | — | 8 | ☆☆☆☆☆ |
| 1 | İlk Adım | 1.0x | 2 | 2 | — | 6 | ★☆☆☆☆ |
| 2 | Çatallanma | 1.2x | 3 | 4 | — | 17 | ★★☆☆☆ |
| 3 | Labirent Başlıyor | 1.4x | 3 | 4 | — | 20 | ★★☆☆☆ |
| 4 | Artı Kesişim | 1.6x | 7 | 5 | 1 | 32 | ★★★☆☆ |
| 5 | Spiral | 1.8x | 8 | 7 | — | 63 | ★★★☆☆ |
| 6 | Izgara Tuzak | 2.0x | 10 | 8 | — | 70 | ★★★★☆ |
| 7 | Zigzag Kabusu | 2.2x | 10 | 11 | 1 | 73 | ★★★★☆ |
| 8 | Dallanma Ağacı | 2.4x | 14 | 14 | 1 | 129 | ★★★★★ |
| 9 | Muhafız Kalesi | 2.6x | 15 | 16 | 2 | 137 | ★★★★★ |
| 10 | Son Labirent | 2.8x | 19 | 20 | 1 | 189 | ★★★★★ |

---

### 🎓 Seviye 0 — "İlk Hasat" (Eğitim Haritası)

**Tema:** Oyunun nasıl oynandığını adım adım öğreten, tek yollu (yılan şeklinde) eğitim seviyesi  
**Zorluk:** ☆☆☆☆☆ (Eğitim)  
**Ölçek:** **1.0x**, dış ölçü sabit: **39 × 39 m** (içerik serbest)  
**Amaç:** Her istasyon tek bir mekanik öğretir. Sondaki çatalda oyuncu ilk kez "savaş mı, kaç mı" kararı verir.

```text
█ █ █ █ █ █ █ █ █ █ █ █ █
█ S . . . . . . . . . p █
█ █ █ █ █ █ █ █ █ █ █ . █
█ . . . . . 1 . . . . . █
█ . █ █ █ █ █ █ █ █ █ █ █
█ . . . . . . . . . . . █
█ █ █ p █ █ █ █ █ █ █ . █
█ . . . . . . . . . . . █
█ . █ █ █ █ █ █ █ █ █ █ █
█ . . . . . 1 . . . . . E
█ . █ █ █ █ █ █ █ █ █ . █
█ . . . . . p . . . . . █
█ █ █ █ █ █ █ █ █ █ █ █ █
```

| # | İstasyon | Konum (satır, sütun) | Öğrettiği | Ekran İpucu |
|---|---|---|---|---|
| 1 | Başlangıç koridoru | (1, 1–10) | Hareket: WASD, fare, Shift, Space | "WASD ile yürü, fareyle etrafa bak" |
| 2 | Portakal ağacı | (1, 11) | **E'yi basılı tutarak** hasat, portakal sayacı | "Ağaca yaklaş ve [E]'yi basılı tut. Portakal hem cephanen hem puanın!" |
| 3 | Diken Böceği | (3, 6) | Nişan alıp atış, gözlerin rengi | "Gözleri kırmızıya dönerse seni fark etmiştir. Sol tıkla portakal at!" |
| 4 | Gizli ağaç | (6, 3) | Çıkmaz yollar ödül saklar | "Çıkmaz yollara bak, ağaçlar oralarda saklanır" |
| 5 | Yol çatalı | (9, 1) | Savaş mı, kaç mı kararı | "Kısa yolda bir canavar var. Uzun yol güvenli, üstelik bir ağaç daha var." |
| 6 | Çıkış | (9, 12) | Çıkışa ulaşmak seviyeyi bitirir | "Elindeki portakallar bir sonraki seviyeye taşınır. İsabetli at!" |

| Öğe | Miktar | Konum Stratejisi |
|---|---|---|
| 🐛 Diken Böceği | 2 | 1. canavar tek koridorda (atışı öğretir, eğitimde bilerek zorunlu), 2. canavar çataldan sonraki kısa yolda (isteğe bağlı) |
| 🍊 Portakal Ağacı | 3 | Biri ilk koridorun sonunda, biri yan cepte, biri uzun yolda (kaçmayı seçene ödül) |

**Yol seçimi:**
- Çataldan (9, 1) sağa giden yol kısa (11 hücre) ama Diken'in koridorundan geçiyor.
- Aşağıdan dolaşan yol uzun (15 hücre), canavarsız ve yolda bir ağaç var.

**Eğitime özel denge değerleri:**

| Parametre | Değer | Neden |
|---|---|---|
| Başlangıç portakalı | **0** | Oyuncu hasat etmek zorunda kalsın |
| Ağaç verimleri | **4 / 2 / 2** (ilk koridor / yan cep / uzun yol) | İlk ağaç zorunlu Diken için yeter (2 vuruş + 2 ıska payı). Korunan ağaç kuralı eğitimde uygulanmaz. |
| Diken Böceği | Sv.1 değerleri: 6 HP, 4 hasar | Ölmek neredeyse imkânsız (25 vuruş gerekir) |
| Ölüm cezası / Par süresi | Yok | Baskı olmasın; puan ekranı sadece bilgi versin |
| Stok aktarımı | Yok | Eğitimden kalan portakallar Seviye 1'e geçmez |

---

### 🟢 Seviye 1 — "İlk Adım" (Kolay)

**Tema:** Basit U şekli, öğretici seviye  
**Zorluk:** ★☆☆☆☆  
**Ölçek:** **1.0x** (temel ölçek), dış ölçü sabit: **39 × 39 m** (içerik serbest)  
**Par süresi:** 120 sn (2 dk)

```text
█ █ █ █ █ █ █ █ █ █ █ █ █
█ S . . . . . . . . . . █
█ . █ █ █ █ █ █ █ █ █ . █
█ . █ . . . . . . . █ . █
█ . █ . █ █ █ █ █ . █ . █
█ . █ . p . 1 . . . . . █
█ . █ . █ █ █ █ █ █ █ . █
█ . . . . . . . . . █ . █
█ . █ █ █ █ █ █ █ . █ . █
█ . █ . . . 1 . . . █ . █
█ . █ . █ █ █ █ █ . █ . █
█ p . . . . . . . . . . E
█ █ █ █ █ █ █ █ █ █ █ █ █
```

**Haritadaki canavarlar (ölçekli toplam):** 2 🐛 Diken = **2**.

**Örnek çizimdeki canavarlar** (konumlar öneridir):

| Canavar | Konum (satır, sütun) | Bölge | HP | Öldürmek için | Rolü |
|---|---|---|---|---|---|
| 🐛 Diken Böceği | (5, 6) | merkez | 6 | 2 portakal | Serbest |
| 🐛 Diken Böceği | (9, 6) | alt orta | 6 | 2 portakal | Serbest |

**Portakal ağaçları** (örnek çizimdeki ağaçlar + ek ağaçlar; konumlar öneridir, verim ve toplam sabittir):

| Konum (satır, sütun) | Bölge | Erişim | Verim |
|---|---|---|---|
| (5, 4) | orta sol | Serbest | 3 |
| (11, 1) | alt sol | Serbest | 3 |
| **Toplam (2 ağaç)** | | | **6** |

İki Diken Böceği serbest dolaşıyor. İki ağaca da savaşmadan ulaşılıyor. Oyuncu 0 portakalla başlıyor, önce ağaç bulup sonra ilk savaşına karar veriyor.

---

### 🟢 Seviye 2 — "Çatallanma" (Kolay)

**Tema:** İlk defa çoklu yol seçimi  
**Zorluk:** ★★☆☆☆  
**Ölçek:** **1.2x**, dış ölçü sabit: **46.8 × 46.8 m** (içerik serbest)  
**Par süresi:** 180 sn (3 dk)

```text
█ █ █ █ █ █ █ █ █ █ █ █ █
█ S . . . . █ . . . . . █
█ . █ █ █ . █ . █ █ █ . █
█ . █ . . . . . █ . p . █
█ . █ . █ █ █ █ █ . █ . █
█ . 1 . . . . . █ . . . █
█ █ █ █ █ . █ . █ █ █ . █
█ . . . p . █ . █ . 1 . █
█ . █ █ █ . █ . █ . █ . █
█ . . . █ . 2 . . . █ . █
█ . █ . █ █ █ █ █ . █ . █
█ p . . . . . . . . . . E
█ █ █ █ █ █ █ █ █ █ █ █ █
```

**Haritadaki canavarlar (ölçekli toplam):** 2 🐛 Diken · 1 🦇 Yarasa = **3**.

**Örnek çizimdeki canavarlar** (konumlar öneridir):

| Canavar | Konum (satır, sütun) | Bölge | HP | Öldürmek için | Rolü |
|---|---|---|---|---|---|
| 🐛 Diken Böceği | (5, 2) | orta sol | 7 | 3 portakal | Serbest |
| 🐛 Diken Böceği | (7, 10) | orta sağ | 7 | 3 portakal | Serbest |
| 🦇 Gölge Yarasa | (9, 6) | alt orta | 10 | 4 portakal | Serbest |

**Portakal ağaçları** (örnek çizimdeki ağaçlar + ek ağaçlar; konumlar öneridir, verim ve toplam sabittir):

| Konum (satır, sütun) | Bölge | Erişim | Verim |
|---|---|---|---|
| (3, 10) | üst sağ | Serbest | 5 |
| (7, 4) | orta sol | Serbest | 4 |
| (11, 1) | alt sol | Serbest | 4 |
| ➕ Ek 1 ağaç | haritanın geri kalanı | Serbest | her biri 4 (toplam 4) |
| **Toplam (4 ağaç)** | | | **17** |

İlk Gölge Yarasa. Yarasa oyuncudan hızlı (1.2), kaçmak zor. Savaşmak mı yoksa onun bulunduğu koridordan uzak durmak mı?

---

### 🟡 Seviye 3 — "Labirent Başlıyor" (Orta)

**Tema:** İlk gerçek labirent hissi, yeni canavar: Tilki  
**Zorluk:** ★★☆☆☆  
**Ölçek:** **1.4x**, dış ölçü sabit: **54.6 × 54.6 m** (içerik serbest)  
**Par süresi:** 252 sn (4 dk 12 sn)

```text
█ █ █ █ █ █ █ █ █ █ █ █ █
█ S █ . . . █ . . . . . █
█ . █ . █ . █ . █ █ █ . █
█ . . . █ . p . . . █ . █
█ █ █ . █ █ █ █ █ . █ . █
█ 1 . . . . . . . . █ . █
█ . █ █ █ █ █ . █ █ █ . █
█ . . . █ . 3 . . . . . █
█ █ █ . █ . █ █ █ █ █ . █
█ . . . █ . █ . 2 . . . █
█ . █ . █ . █ . █ █ █ . █
█ p . . . . p . . . . . E
█ █ █ █ █ █ █ █ █ █ █ █ █
```

**Haritadaki canavarlar (ölçekli toplam):** 1 🐛 Diken · 1 🦇 Yarasa · 1 🦊 Tilki = **3**.

**Örnek çizimdeki canavarlar** (konumlar öneridir):

| Canavar | Konum (satır, sütun) | Bölge | HP | Öldürmek için | Rolü |
|---|---|---|---|---|---|
| 🐛 Diken Böceği | (5, 1) | orta sol | 8 | 3 portakal | Serbest |
| 🦇 Gölge Yarasa | (9, 8) | alt sağ | 11 | 4 portakal | Serbest |
| 🦊 Orman Tilkisi | (7, 6) | merkez | 16 | 6 portakal | Serbest |

**Portakal ağaçları** (örnek çizimdeki ağaçlar + ek ağaçlar; konumlar öneridir, verim ve toplam sabittir):

| Konum (satır, sütun) | Bölge | Erişim | Verim |
|---|---|---|---|
| (3, 6) | üst orta | Serbest | 5 |
| (11, 1) | alt sol | Serbest | 5 |
| (11, 6) | alt orta | Serbest | 5 |
| ➕ Ek 1 ağaç | haritanın geri kalanı | Serbest | her biri 5 (toplam 5) |
| **Toplam (4 ağaç)** | | | **20** |

Orman Tilkisi kaçabilir! Iskaladığın atış = boşa portakal (ıskalanan portakal kaybolur).

---

### 🟡 Seviye 4 — "Artı Kesişim" (Orta)

**Tema:** Merkezi kavşak, 4 yöne dallanma  
**Zorluk:** ★★★☆☆  
**Ölçek:** **1.6x**, dış ölçü sabit: **62.4 × 62.4 m** (içerik serbest)  
**Par süresi:** 336 sn (5 dk 36 sn)

```text
█ █ █ █ █ █ █ █ █ █ █ █ █
█ S █ . . . █ . p . █ . █
█ . █ . █ . █ . █ . █ . █
█ . . . . . █ 1 . . █ . █
█ █ █ █ █ . █ . █ █ █ . █
█ . . . p . . . 1 . . . █
█ . █ █ █ . █ . █ █ █ █ █
█ . . . . . █ . . . 2 . █
█ █ █ █ █ . █ █ █ . █ . █
█ . . . █ . █ . . 3 . . █
█ . █ . █ . █ █ █ █ █ . █
█ p . . . . . . . . . . E
█ █ █ █ █ █ █ █ █ █ █ █ █
```

**Haritadaki canavarlar (ölçekli toplam):** 3 🐛 Diken · 2 🦇 Yarasa · 2 🦊 Tilki = **7**. Örnek çizimde 4 tanesi gösterildi, kalan **3** canavarın yerini tasarımcı seçer.

**Örnek çizimdeki canavarlar** (konumlar öneridir):

| Canavar | Konum (satır, sütun) | Bölge | HP | Öldürmek için | Rolü |
|---|---|---|---|---|---|
| 🐛 Diken Böceği | (3, 7) | üst orta | 9 | 3 portakal | Ağaç bekçisi → (1, 8) |
| 🐛 Diken Böceği | (5, 8) | orta sağ | 9 | 3 portakal | Serbest |
| 🦇 Gölge Yarasa | (7, 10) | orta sağ | 12 | 4 portakal | Serbest |
| 🦊 Orman Tilkisi | (9, 9) | alt sağ | 18 | 6 portakal | Serbest |

**Portakal ağaçları** (örnek çizimdeki ağaçlar + ek ağaçlar; konumlar öneridir, verim ve toplam sabittir):

| Konum (satır, sütun) | Bölge | Erişim | Verim |
|---|---|---|---|
| (1, 8) | üst sağ | 🔒 Korunan: Diken Böceği (3, 7) | **5** (3 + 2) |
| (5, 4) | orta sol | Serbest | 7 |
| (11, 1) | alt sol | Serbest | 7 |
| ➕ Ek 2 ağaç | haritanın geri kalanı | Serbest | her biri 6–7 (toplam 13) |
| **Toplam (5 ağaç)** | | | **32** |

İlk **korunan ağaç**. Merkezdeki kavşakta 4 yöne gidilebilir. Hangi yolun çıkışa gittiğini mini haritadaki çıkış göstergesiyle bul.

---

### 🟠 Seviye 5 — "Spiral" (Zor)

**Tema:** Dıştan içe spiral, yeni canavar: Kök Golemi  
**Zorluk:** ★★★☆☆  
**Ölçek:** **1.8x**, dış ölçü sabit: **70.2 × 70.2 m** (içerik serbest)  
**Par süresi:** 432 sn (7 dk 12 sn)

```text
█ █ █ █ █ █ █ █ █ █ █ █ █
█ S . . p . █ . . . . . █
█ . █ █ █ . █ . █ █ █ . █
█ . █ . . . . . █ . p . █
█ . █ . █ █ █ █ █ █ █ . █
█ . 1 . . . 4 . . . █ . █
█ . █ █ █ █ █ █ █ █ █ . █
█ . . . . . 3 . . . . . █
█ . █ . █ █ █ █ █ █ █ . █
█ . █ . . . █ . . 2 . . █
█ . █ █ █ . █ . █ █ █ . █
█ p . . . . . . p . . . E
█ █ █ █ █ █ █ █ █ █ █ █ █
```

**Haritadaki canavarlar (ölçekli toplam):** 2 🐛 Diken · 2 🦇 Yarasa · 2 🦊 Tilki · 2 🪨 Golem = **8**. Örnek çizimde 4 tanesi gösterildi, kalan **4** canavarın yerini tasarımcı seçer.

**Örnek çizimdeki canavarlar** (konumlar öneridir):

| Canavar | Konum (satır, sütun) | Bölge | HP | Öldürmek için | Rolü |
|---|---|---|---|---|---|
| 🐛 Diken Böceği | (5, 2) | orta sol | 10 | 4 portakal | Serbest |
| 🦇 Gölge Yarasa | (9, 9) | alt sağ | 13 | 5 portakal | Serbest |
| 🦊 Orman Tilkisi | (7, 6) | merkez | 20 | 7 portakal | Serbest |
| 🪨 Kök Golemi | (5, 6) | merkez | 26 | 9 portakal | Serbest |

**Portakal ağaçları** (örnek çizimdeki ağaçlar + ek ağaçlar; konumlar öneridir, verim ve toplam sabittir):

| Konum (satır, sütun) | Bölge | Erişim | Verim |
|---|---|---|---|
| (1, 4) | üst sol | Serbest | 9 |
| (3, 10) | üst sağ | Serbest | 9 |
| (11, 1) | alt sol | Serbest | 9 |
| (11, 8) | alt sağ | Serbest | 9 |
| ➕ Ek 3 ağaç | haritanın geri kalanı | Serbest | her biri 9 (toplam 27) |
| **Toplam (7 ağaç)** | | | **63** |

Yeni tehlike: Kök Golemi! Yavaş ama 10+ hasar. Spiralin içinde, yavaş olduğu için kaçılabilir.

---

### 🟠 Seviye 6 — "Izgara Tuzak" (Zor)

**Tema:** Grid benzeri yapı, çok sayıda çıkmaz  
**Zorluk:** ★★★★☆  
**Ölçek:** **2.0x**, dış ölçü sabit: **78 × 78 m** (içerik serbest)  
**Par süresi:** 540 sn (9 dk)

```text
█ █ █ █ █ █ █ █ █ █ █ █ █
█ S █ . p . █ . █ . . . █
█ . █ 2 █ . █ . █ . █ . █
█ . . . . . 1 . . . █ . █
█ █ █ . █ █ █ . █ █ █ . █
█ . p . █ . 4 . . . p . █
█ . █ . █ █ █ . █ █ █ . █
█ . 3 . . . . . █ . 1 . █
█ . █ █ █ █ █ . █ . █ . █
█ . . . . . . . █ . . . █
█ . █ . █ █ █ . █ . █ . █
█ p . . . . . . . . . . E
█ █ █ █ █ █ █ █ █ █ █ █ █
```

**Haritadaki canavarlar (ölçekli toplam):** 4 🐛 Diken · 2 🦇 Yarasa · 2 🦊 Tilki · 2 🪨 Golem = **10**. Örnek çizimde 5 tanesi gösterildi, kalan **5** canavarın yerini tasarımcı seçer.

**Örnek çizimdeki canavarlar** (konumlar öneridir):

| Canavar | Konum (satır, sütun) | Bölge | HP | Öldürmek için | Rolü |
|---|---|---|---|---|---|
| 🐛 Diken Böceği | (3, 6) | üst orta | 11 | 4 portakal | Serbest |
| 🐛 Diken Böceği | (7, 10) | orta sağ | 11 | 4 portakal | Serbest |
| 🦇 Gölge Yarasa | (2, 3) | üst sol | 14 | 5 portakal | Serbest |
| 🦊 Orman Tilkisi | (7, 2) | orta sol | 22 | 8 portakal | Serbest |
| 🪨 Kök Golemi | (5, 6) | merkez | 28 | 10 portakal | Serbest |

**Portakal ağaçları** (örnek çizimdeki ağaçlar + ek ağaçlar; konumlar öneridir, verim ve toplam sabittir):

| Konum (satır, sütun) | Bölge | Erişim | Verim |
|---|---|---|---|
| (1, 4) | üst sol | Serbest | 9 |
| (5, 2) | orta sol | Serbest | 9 |
| (5, 10) | orta sağ | Serbest | 9 |
| (11, 1) | alt sol | Serbest | 9 |
| ➕ Ek 4 ağaç | haritanın geri kalanı | Serbest | her biri 8–9 (toplam 34) |
| **Toplam (8 ağaç)** | | | **70** |

Izgaraya benzer yapı. Her yöne gidilebilir gibi görünür ama çoğu çıkmaz! Mini haritayı dikkatli kullanmak şart.

---

### 🔴 Seviye 7 — "Zigzag Kabusu" (Çok Zor)

**Tema:** Dar zigzag koridorlar, pusu noktaları  
**Zorluk:** ★★★★☆  
**Ölçek:** **2.2x**, dış ölçü sabit: **85.8 × 85.8 m** (içerik serbest)  
**Par süresi:** 660 sn (11 dk)

```text
█ █ █ █ █ █ █ █ █ █ █ █ █
█ S █ . █ . █ p █ . █ . █
█ . █ . █ . █ . █ . █ . █
█ . . . 4 . . . 2 . . . █
█ █ █ . █ . █ █ █ . █ █ █
█ . p . █ . . . █ . 3 . █
█ . █ █ █ . █ █ █ █ █ . █
█ . 2 . . . █ . p . 1 . █
█ . █ █ █ █ █ . █ █ █ . █
█ . . . █ . . . █ . . . █
█ . █ . █ . █ . █ . █ . █
█ p . . . . p . . . . . E
█ █ █ █ █ █ █ █ █ █ █ █ █
```

**Haritadaki canavarlar (ölçekli toplam):** 2 🐛 Diken · 4 🦇 Yarasa · 2 🦊 Tilki · 2 🪨 Golem = **10**. Örnek çizimde 5 tanesi gösterildi, kalan **5** canavarın yerini tasarımcı seçer.

**Örnek çizimdeki canavarlar** (konumlar öneridir):

| Canavar | Konum (satır, sütun) | Bölge | HP | Öldürmek için | Rolü |
|---|---|---|---|---|---|
| 🐛 Diken Böceği | (7, 10) | orta sağ | 12 | 4 portakal | Serbest |
| 🦇 Gölge Yarasa | (3, 8) | üst sağ | 15 | 5 portakal | Serbest |
| 🦇 Gölge Yarasa | (7, 2) | orta sol | 15 | 5 portakal | Ağaç bekçisi → (1, 7) |
| 🦊 Orman Tilkisi | (5, 10) | orta sağ | 24 | 8 portakal | Serbest |
| 🪨 Kök Golemi | (3, 4) | üst sol | 30 | 10 portakal | Serbest |

**Portakal ağaçları** (örnek çizimdeki ağaçlar + ek ağaçlar; konumlar öneridir, verim ve toplam sabittir):

| Konum (satır, sütun) | Bölge | Erişim | Verim |
|---|---|---|---|
| (1, 7) | üst orta | 🔒 Korunan: Gölge Yarasa (7, 2) | **7** (5 + 2) |
| (5, 2) | orta sol | Serbest | 7 |
| (7, 8) | orta sağ | Serbest | 7 |
| (11, 1) | alt sol | Serbest | 7 |
| (11, 6) | alt orta | Serbest | 7 |
| ➕ Ek 6 ağaç | haritanın geri kalanı | Serbest | her biri 6–7 (toplam 38) |
| **Toplam (11 ağaç)** | | | **73** |

Dar koridorlarda canavarlara denk gelmek kolay. Zigzag yapı sürekli yön değiştirir. Mini harita hayati önem taşır!

---

### 🔴 Seviye 8 — "Dallanma Ağacı" (Çok Zor)

**Tema:** Ağaç gibi dallanma, her dal farklı risk/ödül  
**Zorluk:** ★★★★★  
**Ölçek:** **2.4x**, dış ölçü sabit: **93.6 × 93.6 m** (içerik serbest)  
**Par süresi:** 792 sn (13 dk 12 sn)

```text
█ █ █ █ █ █ █ █ █ █ █ █ █
█ S █ . █ . . . █ . . . █
█ . █ . █ . █ . █ . █ . █
█ . . . . . 2 . . . p . █
█ █ █ . █ █ █ . █ █ █ . █
█ . p . █ . 3 . . . █ . █
█ . █ . █ █ █ █ █ █ █ . █
█ . 2 . . . █ . p . 4 . █
█ . █ █ █ █ █ . █ . █ . █
█ . . 1 p . 3 . . . █ . █
█ . █ . █ █ █ . █ . █ . █
█ p . . . . p . . . . . E
█ █ █ █ █ █ █ █ █ █ █ █ █
```

**Haritadaki canavarlar (ölçekli toplam):** 2 🐛 Diken · 5 🦇 Yarasa · 5 🦊 Tilki · 2 🪨 Golem = **14**. Örnek çizimde 6 tanesi gösterildi, kalan **8** canavarın yerini tasarımcı seçer.

**Örnek çizimdeki canavarlar** (konumlar öneridir):

| Canavar | Konum (satır, sütun) | Bölge | HP | Öldürmek için | Rolü |
|---|---|---|---|---|---|
| 🐛 Diken Böceği | (9, 3) | alt sol | 13 | 5 portakal | Ağaç bekçisi → (9, 4) |
| 🦇 Gölge Yarasa | (3, 6) | üst orta | 16 | 6 portakal | Serbest |
| 🦇 Gölge Yarasa | (7, 2) | orta sol | 16 | 6 portakal | Serbest |
| 🦊 Orman Tilkisi | (5, 6) | merkez | 26 | 9 portakal | Serbest |
| 🦊 Orman Tilkisi | (9, 6) | alt orta | 26 | 9 portakal | Serbest |
| 🪨 Kök Golemi | (7, 10) | orta sağ | 32 | 11 portakal | Serbest |

**Portakal ağaçları** (örnek çizimdeki ağaçlar + ek ağaçlar; konumlar öneridir, verim ve toplam sabittir):

| Konum (satır, sütun) | Bölge | Erişim | Verim |
|---|---|---|---|
| (3, 10) | üst sağ | Serbest | 10 |
| (5, 2) | orta sol | Serbest | 10 |
| (7, 8) | orta sağ | Serbest | 10 |
| (9, 4) | alt sol | 🔒 Korunan: Diken Böceği (9, 3) | **7** (5 + 2) |
| (11, 1) | alt sol | Serbest | 10 |
| (11, 6) | alt orta | Serbest | 10 |
| ➕ Ek 8 ağaç | haritanın geri kalanı | Serbest | her biri 9 (toplam 72) |
| **Toplam (14 ağaç)** | | | **129** |

Her dalda farklı canavarlar bekliyor. Hangi dala girip hangisinden uzak duracağını seç.

---

### 🔴 Seviye 9 — "Muhafız Kalesi" (Çok Zor)

**Tema:** Labirent Muhafızı ilk kez çıkıyor! İç içe geçmiş yapı  
**Zorluk:** ★★★★★  
**Ölçek:** **2.6x**, dış ölçü sabit: **101.4 × 101.4 m** (içerik serbest)  
**Par süresi:** 936 sn (15 dk 36 sn)

```text
█ █ █ █ █ █ █ █ █ █ █ █ █
█ S █ . █ . █ . p . █ . █
█ . █ . █ . █ . █ . █ . █
█ . . . . . 2 . . . p 1 █
█ █ █ . █ █ █ . █ █ █ . █
█ . p . █ . 3 . . . █ . █
█ . █ . █ █ █ █ █ █ █ . █
█ . 2 . . . █ . 5 . p . █
█ . █ █ █ █ █ . █ . █ . █
█ . . . p . 4 . . . █ . █
█ . █ . █ █ █ . █ . █ . █
█ p . . . . . . . . . . E
█ █ █ █ █ █ █ █ █ █ █ █ █
```

**Haritadaki canavarlar (ölçekli toplam):** 3 🐛 Diken · 5 🦇 Yarasa · 3 🦊 Tilki · 3 🪨 Golem · 1 ⚔️ Muhafız = **15**. Örnek çizimde 6 tanesi gösterildi, kalan **9** canavarın yerini tasarımcı seçer.

**Örnek çizimdeki canavarlar** (konumlar öneridir):

| Canavar | Konum (satır, sütun) | Bölge | HP | Öldürmek için | Rolü |
|---|---|---|---|---|---|
| 🐛 Diken Böceği | (3, 11) | üst sağ | 14 | 5 portakal | Ağaç bekçisi → (1, 8), (3, 10) |
| 🦇 Gölge Yarasa | (3, 6) | üst orta | 17 | 6 portakal | Serbest |
| 🦇 Gölge Yarasa | (7, 2) | orta sol | 17 | 6 portakal | Serbest |
| 🦊 Orman Tilkisi | (5, 6) | merkez | 28 | 10 portakal | Serbest |
| 🪨 Kök Golemi | (9, 6) | alt orta | 34 | 12 portakal | Serbest |
| ⚔️ Labirent Muhafızı | (7, 8) | orta sağ | 48 | 16 portakal | Serbest |

**Portakal ağaçları** (örnek çizimdeki ağaçlar + ek ağaçlar; konumlar öneridir, verim ve toplam sabittir):

| Konum (satır, sütun) | Bölge | Erişim | Verim |
|---|---|---|---|
| (1, 8) | üst sağ | 🔒 Korunan: Diken Böceği (3, 11) | **4** (5 + 2, 2 ağaca bölünür: toplam 7) |
| (3, 10) | üst sağ | 🔒 Korunan: Diken Böceği (3, 11) | **3** (5 + 2, 2 ağaca bölünür: toplam 7) |
| (5, 2) | orta sol | Serbest | 10 |
| (7, 10) | orta sağ | Serbest | 10 |
| (9, 4) | alt sol | Serbest | 10 |
| (11, 1) | alt sol | Serbest | 10 |
| ➕ Ek 10 ağaç | haritanın geri kalanı | Serbest | her biri 9 (toplam 90) |
| **Toplam (16 ağaç)** | | | **137** |

**BOSS:** Labirent Muhafızı 48 HP (16 portakal vuruşu). Öldürmek zorunlu değil. Öldüren 480 canavar puanı alır.

---

### ⚫ Seviye 10 — "Son Labirent" (EFSANE)

**Tema:** En karmaşık yapı, tüm canavarlar, final!  
**Zorluk:** ★★★★★  
**Ölçek:** **2.8x**, dış ölçü sabit: **109.2 × 109.2 m** (içerik serbest)  
**Par süresi:** 1176 sn (19 dk 36 sn)

```text
█ █ █ █ █ █ █ █ █ █ █ █ █
█ S █ . █ p █ . █ . █ . █
█ . █ . █ . █ . █ . █ . █
█ . . . 2 1 . . 3 . p . █
█ █ █ . █ . █ . █ █ █ . █
█ . p . █ 3 . . █ . 2 . █
█ . █ █ █ . █ █ █ █ █ . █
█ . 4 . . . █ p 5 . . . █
█ . █ █ █ █ █ . █ . █ . █
█ . p . . . █ . . . █ . █
█ . █ . █ █ █ . █ . █ . █
█ p . . . . p . . . . . E
█ █ █ █ █ █ █ █ █ █ █ █ █
```

**Haritadaki canavarlar (ölçekli toplam):** 3 🐛 Diken · 6 🦇 Yarasa · 6 🦊 Tilki · 3 🪨 Golem · 1 ⚔️ Muhafız = **19**. Örnek çizimde 7 tanesi gösterildi, kalan **12** canavarın yerini tasarımcı seçer.

**Örnek çizimdeki canavarlar** (konumlar öneridir):

| Canavar | Konum (satır, sütun) | Bölge | HP | Öldürmek için | Rolü |
|---|---|---|---|---|---|
| 🐛 Diken Böceği | (3, 5) | üst orta | 15 | 5 portakal | Ağaç bekçisi → (1, 5) |
| 🦇 Gölge Yarasa | (3, 4) | üst sol | 18 | 6 portakal | Ağaç bekçisi → (1, 5) |
| 🦇 Gölge Yarasa | (5, 10) | orta sağ | 18 | 6 portakal | Serbest |
| 🦊 Orman Tilkisi | (3, 8) | üst sağ | 30 | 10 portakal | Serbest |
| 🦊 Orman Tilkisi | (5, 5) | merkez | 30 | 10 portakal | Serbest |
| 🪨 Kök Golemi | (7, 2) | orta sol | 36 | 12 portakal | Serbest |
| ⚔️ Labirent Muhafızı | (7, 8) | orta sağ | 51 | 17 portakal | Serbest |

**Portakal ağaçları** (örnek çizimdeki ağaçlar + ek ağaçlar; konumlar öneridir, verim ve toplam sabittir):

| Konum (satır, sütun) | Bölge | Erişim | Verim |
|---|---|---|---|
| (1, 5) | üst orta | 🔒 Korunan: Gölge Yarasa (3, 4) + Diken Böceği (3, 5) | **13** (11 + 2) |
| (3, 10) | üst sağ | Serbest | 10 |
| (5, 2) | orta sol | Serbest | 10 |
| (7, 7) | merkez | Serbest | 10 |
| (9, 2) | alt sol | Serbest | 10 |
| (11, 1) | alt sol | Serbest | 10 |
| (11, 6) | alt orta | Serbest | 9 |
| ➕ Ek 13 ağaç | haritanın geri kalanı | Serbest | her biri 9 (toplam 117) |
| **Toplam (20 ağaç)** | | | **189** |

Tüm canavar türleri burada. Labirent Muhafızı 51 HP (17 vuruş). Tüm canavarları öldürmek 164 portakal ister. Ağaçların hepsini bulamayan oyuncu, önceki seviyelerden getirdiği stoka muhtaç kalır!
