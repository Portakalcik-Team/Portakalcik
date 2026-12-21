# Map3 · 11. hafta · Düşmanlar ve dalgalar

## Düşman kuralları

**Avcı.** Mor kapsülün beyaz vizörü baktığı yönü gösterir. Kargo taşımayan oyuncu devriyeyi güvenle geçebilir. Kargo taşıyan oyuncu 8 metreden yakına geldiğinde ve arada duvar olmadığında takip başlar. Düşman, oyuncu köşeyi dönerse son gördüğü noktaya kadar gider. Oyuncu 12 metre uzaklaşırsa, kargoyu bırakırsa veya teslim ederse düşman yeniden dört devriye noktası arasından hedef seçer.

**Nöbetçi.** Turkuaz gövdesi ve çift beyaz şeridiyle ayırt edilir. Çıktığı kapıyla yürünebilir en kısa yoldan ulaşabileceği devriye noktası arasında gidip gelir. Kargoyu 5 metreden yakında görürse peşine düşer. Mesafe 7 metreye çıkınca, oyuncu kargoyu bırakınca veya görüşü bir duvar kesince takibi hemen bırakıp kendi kapısına döner. Bu yüzden duvarın arkasına geçmek nöbetçiden kurtulmanın en hızlı yoludur.

Temasta mevcut M3Hazard kargoyu düşürür ve kamera sarsıntısını tetikler. Düşman oyuncuyu fiziksel olarak itmez. Kaçmak için bir köşeyi dönmek, mesafeyi açmak veya E ile kargoyu bırakmak mümkün.

## Zorluk eğrisi

| Dalga | Geçen süre | Sayaç | Kapı | Yeni düşmanlar | Toplam | Yeni gelenlerin hızı |
| --- | --- | --- | --- | ---: | ---: | ---: |
| 1 | 10 sn | 1:20 | 1 | 1 avcı | 1 | 3 m/sn |
| 2 | 35 sn | 0:55 | 2 ve 3 | 1 avcı + 1 nöbetçi | 3 | 3,5 m/sn |
| 3 | 60 sn | 0:30 | 1 ve 2 | 1 avcı + 1 nöbetçi | 5 | 4,2 m/sn |

İlk 10 saniye ekranda ilk dalganın başlamasına kalan süre görünür. Daha sonra sağ üstte mevcut dalga ve bir sonraki dalgaya kalan saniye yazılır. Son 5 saniye kalın ve koyu kırmızı gösterilir. Üçüncü dalga geldiğinde sadece Dalga 3/3 kalır. Mevcut hareketli tehlikeler korunuyor. Her dalgada sağ üstte Dalga sayacı güncelleniyor ve SFX grubundan hit.wav çalıyor. Önceki düşmanların hızı değişmiyor. Oyuncunun en yüksek hızı 5 m/sn.

## Map3 uyarlaması

Örnek sahnenin kapılarını labirentin açık koridorlarına taşıdım. Her dalgada ilk kapıya dönmek yerine sırayı sürdürdüm. Böylece iki düşmanlı dalgalarda üçüncü kapı da kullanılıyor. Başlangıçtan üç kapıya, dört devriye noktasına, teslim alanına ve ağır kargo platformuna tam rota doğrulandı.

Duvar, zemin veya rampa değişirse Map3_Arena üzerindeki NavMesh Surface bileşeninden Bake işlemini tekrarla. NavMesh verisi Map_3 sahnesinin yanındaki Map_3 klasöründe bulunuyor.

## Üç tur testi

Tur bittiğinde Unity Console, 0–30, 30–60 ve 60–90. saniyelerdeki teslim sayılarını ayrı ayrı gösterir. Ağır kargo üç puan kazandırsa da bir teslimat sayılır.

Unity Play Mode’da üç ayrı 90 saniyelik turu oyun zamanını üç kat hızlandırarak çalıştırdım. Test oyuncusu NavMesh üzerinden en yakın kargoya ve ardından teslim alanına yöneldi. Oyuncunun fizik gövdesini en fazla 5 m/sn ile hareket ettirdi. Alma, düşürme ve teslim işlemleri oyunun kendi çarpışma ve tetikleyicileriyle gerçekleşti.

İlk denemede otomatik oyuncu düşürdüğü kutunun alma alanından çıkmadan yeniden almaya çalıştı. Üç turda da son bölümde teslim yapamadı. Test oyuncusunun kutudan uzaklaşıp tekrar yaklaşmasını sağladım. Oyunun kargo kurallarını değiştirmedim. Aşağıdaki ölçümler geri sayım ve nöbetçiler eklendikten sonra tekrarlanan üç otomatik koşuya ait. Test oyuncusu çoğunlukla kuzey koridorunu kullandı ve nöbetçilerin takibine girmedi.

| Tur | İlk 30 sn | Orta 30 sn | Son 30 sn | Toplam teslim |
| --- | ---: | ---: | ---: | ---: |
| 1 | 1 | 3 | 2 | 6 |
| 2 | 2 | 1 | 4 | 7 |
| 3 | 2 | 1 | 3 | 6 |

Üç turda da 10, 35 ve 60. saniyelerde dalga göstergesi değişti, uyarı kaynağı ses çaldı ve NavMesh üzerindeki yeni düşmanların toplamı sırasıyla 1, 3 ve 5 oldu. Her turun son bölümünde teslim yapılabildiği için örnekteki hızları korudum. Labirentin dar koridorlarında art arda kargo kaybı yaşanabildi. Otomatik oyuncu kısa rotayı izleyip düşmanlardan kaçınmadığı için bu ölçüm insan oyuncunun öğrenmesini veya zorluğu nasıl algıladığını göstermiyor.

Kendi denemende WASD ile hareket et. Önce kargosuz yaklaş, ardından kargoyla görüş alanına gir. Duvar arkasına geçip yön değiştir. E ile kargoyu bırakınca takibin bittiğini gözlemle. Üç tur sonunda Console kayıtlarını karşılaştır. Son 30 saniyede sürekli sıfır teslim çıkarsa Map3_Waves üzerindeki üçüncü dalganın hızını azaltarak tekrar dene.

## Nöbetçi ve geri sayım kontrolü

Ayrı Play Mode denemesinde nöbetçi kargosuz oyuncuyu takip etmedi. Kargolu oyuncu 6 metredeyken takibe başlamadı, 4 metrede başladı, 6 metreye uzaklaşınca takibi sürdürdü ve 8 metrede kapısına yöneldi. Duvar görüşü kestiğinde geri döndü. Yeniden gördüğünde takip etti ve temasta kargo düştü. Sayaç ilk 60 saniyenin her birinde iki satıra sığdı. Her dalgadan önceki son 5 saniyede uyarı rengi göründü ve üçüncü dalgada kalan süre yazısı kalktı.
