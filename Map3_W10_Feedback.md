# Map3 · 10. hafta geri bildirim notları

| Eylem | Ses | Ekrandaki karşılık |
| --- | --- | --- |
| Kargoyu al | Kısa, tonu hafif değişen pickup | Kargo taşıma noktasına geçer. |
| Mandalina topla | pickup | Mandalina kaybolur. |
| Zıpla | jump | Karakterin zıplama animasyonu oynar. |
| Tehlikeye dokun | hit | Taşınan kargo düşer ve kamera sarsılır. |
| Kargoyu teslim et | deliver | Kargonun konumunda 30 altın parçacık çıkar. +1 veya +3 yükselerek kaybolur. |
| Son 10 saniye | Döngüdeki müzik sürer. | Sayaç kırmızı olur. |
| Süreyi bitir veya hedef puana ulaş | round_over bir kez çalar. | Sonuç, en iyi skor, ses ayarları ve Tekrar Oyna görünür. |

## Unity Play Mode kontrolü

Alma ve teslim tetikleyicileri koddan çağrıldı. Hafif ve ağır kargo sırasıyla +1 ve +3 gösterdi. Toplam skor 4 oldu. Müzik, alış ve teslim kaynakları oynatma bildirdi. Oyun durduğunda yazı ve parçacıklar temizlendi. Müzik %50, efektler %0 ayarı yeniden başlatmada korundu. Testten sonra önceki kullanıcı değerleri geri yüklendi.

## Başka bir gruptan oyuncuyla yapılacak testler

1. **Gözler kapalı.** Bir dakika oynarken ekranı görmeyen kişiden kargo alma, teslim ve tur sonunu seslerinden tanımasını iste. Mandalina ile kargo alma aynı sesi kullanıyor. Karışan anları kaydet.
2. **Ses kapalı.** Unity Game görünümünde Mute Audio ile sesi kapat. Oyuncuya hafif ve ağır teslimin kaç puan verdiğini ve sürenin azaldığını ne zaman fark ettiğini sor.

| Deneme | Oyuncunun fark ettiği veya kaçırdığı an | Gerekli değişiklik |
| --- | --- | --- |
| Gözler kapalı | Henüz denenmedi | Testten sonra |
| Ses kapalı | Henüz denenmedi | Testten sonra |

## Ses kaynakları

Dr. Mehmet Kurucan’ın 10. hafta ders paketi W10_Sounds.zip içindeki pickup, deliver, jump, hit, music_loop ve round_over WAV dosyaları kullanıldı. Paketin README belgesine göre altı ses ders için sentezlendi ve kullanıma, değişikliğe ve paylaşıma açık.
