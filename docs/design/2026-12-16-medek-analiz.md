# MEDEK Sınav Analizi ve Sürekli İyileştirme Yazılımı — Tasarım Dokümanı

> [!IMPORTANT]
> Bu doküman kodlama öncesi onay kapısıdır. Onaylandıktan sonra küçük adımlı uygulama planı çıkarılıp proje kurulumuna geçilecektir. Kullanıcının doğrudan belirtmediği teknik tercihler **"benim kararım"** olarak işaretlenmiştir.

---

## 1. Amaç ve Neden
Yükseköğretim / Meslek Yüksekokulu programlarında **MEDEK** akreditasyon süreçleri için öğretim elemanlarının ders öğrenme çıktıları (**DÖÇ**) ve program çıktıları (**PÇ**) kazanım düzeylerini sınav verileri üzerinden otomatik hesaplaması, eksik öğrenmeleri önceliklendirmesi ve **PUKÖ** sürekli iyileştirme döngüsünü kanıtlarıyla takip etmesi amacıyla kalıcı bir web yazılımı geliştirilecektir.

---

## 2. Görsel Tema (`Adsız tasarım (4).pdf` Referansı)
Kullanıcının seçtiği referans tasarıma sadık **Brutalist / Swiss Editorial Siyah-Beyaz** arayüz dili uygulanacaktır:
- **Renk Paleti:** Saf siyah zemin (`#050505` / `#000000`), koyu kömür ikincil yüzeyler (`#0E0E0E` / `#141414`), ince çerçeve çizgileri (`rgba(255,255,255,0.14)`), kırık beyaz (`#E5E5E5`) başlıklar ve yüksek kontrastlı gövde metni (`#F5F5F5` / `#A3A3A3`).
- **Tipografi** *(benim kararım: Türkçe glyph desteği tam Google Fonts eşleşmesi)*:
  - **Display Başlıklar:** `Montserrat` (Weight 900), tümü büyük harf, sıkı harf aralığı (`-0.05em`), sıkı satır yüksekliği (`0.88`), karakteristik nokta kullanımı (`MEDEK.`, `DÖÇ—PÇ.`, `ANALİZ.`, `PUKÖ.`).
  - **Gövde Metni:** `Inter` (Weight 300–500).
  - **Sayısal / Kod Alanları:** `JetBrains Mono` (puanlar, yüzdeler, PÇ/DÖÇ kodları).
- **Yerleşim:** Keskin `0px` köşeler, üst bilgi çubuğu (sol: sistem adı, sağ: aktif akademik dönem/tarih), 3 sütunlu sade alt bilgi çubuğu, madde işaretli büyük harf gezinme (`• GENEL BAKIŞ`, `• DERS & ÇIKTILAR`, `• MATRİS`, `• SINAV & PUAN`, `• ANALİZ`, `• İYİLEŞTİRME`).
- **Veri Semantiği:** Ana atmosfer monokrom siyah-beyaz kalır; yalnızca kazanım eşiği etiketleri ve ısı haritası hücrelerinde okunabilirlik için dengeli durum vurguları (Çok İyi / Yeterli / Geliştirilmeli / Kritik) kullanılır.

---

## 3. Kapsam

### Hedefler (Bu Sürümde Teslim Edilecekler)
1. **Kimlik Doğrulama & Rol Yönetimi:** Yönetici ve Öğretim Elemanı girişi *(benim kararım: ASP.NET Core Cookie Authentication + PBKDF2 parola özeti; örnek hesaplarla doğrudan test edilebilir)*.
2. **13 Tablolu SQL Server Veritabanı:** Rapordaki tüm tablolar (`Kullanicilar`, `Programlar`, `ProgramCiktilari`, `Dersler`, `DersOgrenmeCiktilari`, `CiktiIliskileri`, `Ogrenciler`, `Sinavlar`, `Sorular`, `SoruCiktiIliskileri`, `OgrenciCevaplari`, `AnalizSonuclari`, `IyilestirmeFaaliyetleri`) + birincil/yabancı anahtarlar ve benzersizlik kısıtları.
3. **Hazır Örnek Veriler (Seed):**
   - Rapordaki örnek Program (*Bilgisayar Programcılığı*), Ders (*Veritabanı Programlama*), `PÇ1–PÇ5`, `DÖÇ1–DÖÇ5`, `5×5` DÖÇ–PÇ matrisi, 5 sorulu Vize sınavı ve 5 öğrenci puanı.
   - *(Benim kararım)* Vize–Final karşılaştırma ve dönem gelişim grafiklerinin ilk açılışta dolu ve anlamlı görünmesi için aynı derse ait örnek bir Final sınavı ve örnek PUKÖ iyileştirme kayıtları da seed verisine eklenecektir.
4. **Sınav, Soru Eşleştirme ve Puan Girişi:**
   - Bir sorunun 1 veya daha fazla DÖÇ ile eşleştirilmesi ve katkı yüzdesi toplamının **tam `%100`** olma zorunluluğu.
   - Öğrenci puan girişinde **boş (`NULL`)** ile **`0` puan** ayrımı; soru maksimum puanını aşan girişlerin hem arayüzde hem API'de engellenmesi.
   - **Excel (`.xlsx`) şablon indirme ve toplu puan yükleme**.
5. **Doğrulanmış Analiz Motoru:**
   - **Soru Analizi:** Aritmetik ortalama (`NULL` hariç değerlendirilen öğrenciler), başarı yüzdesi, sıralama.
   - **DÖÇ Kazanım Yüzdesi:** Katkı yüzdesiyle ağırlıklandırılmış öğrenci puanı / ağırlıklandırılmış maksimum puan (`× 100`). Eşleşmiş sorusu veya puanı olmayan DÖÇ için yüzde yerine **"Ölçülmedi / Veri yok"** döndürülür.
   - **Ders Bazlı PÇ Katkı Göstergesi:** `Σ(DÖÇ kazanım % × DÖÇ–PÇ ağırlığı) / Σ(ölçülen DÖÇ ağırlıkları)`. Ölçülmeyen DÖÇ'ler paydaya katılmaz; program geneli için diğer derslerle birleştirme notu raporda gösterilir.
   - **Özelleştirilebilir Kazanım Eşikleri:** Varsayılan `%85–100` Çok İyi, `%70–84.99` Yeterli, `%50–69.99` Geliştirilmeli, `%0–49.99` Kritik.
6. **Grafikler ve Dışa Aktarma:**
   - Chart.js grafikleri: Soru başarı (sütun), DÖÇ kazanım (yatay çubuk), PÇ katkı (sütun), En yüksek/düşük sıralı görünüm, Vize–Final karşılaştırma (gruplandırılmış sütun), Dönem gelişim (çizgi), DÖÇ–PÇ ısı haritası (heatmap).
   - **Excel (`.xlsx`)** ve **PDF (`.pdf`)** analiz raporu dışa aktarma (ders, program, sınav türü, dönem, öğrenci sayısı, formül/eşikler ve analiz tarihi içerir).
7. **Eksik Öğrenmeler & PUKÖ Modülü:**
   - Düşükten yükseğe öncelikli çıktı listesi, kural tabanlı iyileştirme önerileri, öğretim elemanı düzenleme, sorumlu kişi, hedef tarih, durum (`Planlandı` / `Uygulandı` / `İzlendi`) ve sonraki sınav etkisi takibi.
8. **Otomatik Doğrulama Testleri (xUnit):** Rapordaki Bölüm 13 hesaplama ve veri doğrulama kurallarının tamamı için test paketi.

### Kapsam Dışı (İlk Sürüm Non-Goals)
- Harici üniversite OBS entegrasyonu veya LDAP/SSO.
- Yapay zekâ (LLM) tabanlı serbest metin öneri üretimi (rapora uygun olarak kural tabanlı öneriler kullanılacak).
- E-posta / SMS bildirim altyapısı.

---

## 4. Seçilen Mimari ve Teknoloji Kararları

| Katman | Seçim | Kaynak |
| :--- | :--- | :--- |
| **Backend** | C# ASP.NET Core 10 Web API | Kullanıcı seçimi |
| **ORM & Veritabanı** | Entity Framework Core 10 + SQL Server LocalDB (`(localdb)\MSSQLLocalDB`) | Kullanıcı seçimi |
| **Frontend** | React + TypeScript + Vite (derlenip `wwwroot` içinden tek sunucuda servis edilir) | Kullanıcı seçimi |
| **Grafikler** | `chart.js` + `react-chartjs-2` (raporda önerilen kütüphane) | Benim kararım |
| **Excel İçe/Dışa Aktarma** | `ClosedXML` (.NET) | Benim kararım |
| **PDF Raporlama** | `QuestPDF` (Community lisans — yüksek kaliteli editorial PDF) | Benim kararım |
| **Testler** | `xUnit` (hesaplama motoru + doğrulama kuralları) | Benim kararım |
| **Proje Klasörü** | `medek-analiz/` | Benim kararım |

```mermaid
flowchart LR
    UI["React + TS + Chart.js (Adsız Tasarım 4 Tema)"] -->|REST JSON / Cookie Auth| API["ASP.NET Core 10 Web API"]
    API --> Calc["Analiz & PUKÖ Motoru"]
    API --> Export["Excel (ClosedXML) & PDF (QuestPDF)"]
    API --> EF["EF Core 10 (13 Tablo)"]
    EF --> DB[("SQL Server LocalDB: MedekAnalizDb")]
```

---

## 5. Kısıtlar ve Dikkat Edilecek Noktalar
- **Windows LocalDB:** `(localdb)\MSSQLLocalDB` örneği doğrulandı; uygulama ilk çalıştırmada veritabanını otomatik oluşturup (`Migrate` / `EnsureCreated` + `DbSeeder`) örnek verileri yükleyecektir.
- **Veri Tutarlılığı:** `OgrenciCevaplari` tablosunda `(OgrenciId, SoruId)` benzersiz indeksi, `SoruCiktiIliskileri` için toplam `%100` doğrulaması ve `AlinanPuan` için `[0, MaksimumPuan]` + `NULL` izni zorunlu tutulacaktır.
- **Akreditasyon Şeffaflığı:** Rapordaki uyarı notu (yüzdelerin tanımlı ölçme modeline dayalı göstergeler olduğu ve diğer ders kanıtlarıyla birlikte yorumlanması gerektiği) PDF/Excel raporlarında ve analiz ekranında açıkça yer alacaktır.

---

## 6. Onay
Bu tasarım senin beklentilerinle uyuşuyor mu? Değiştirmek veya eklemek istediğin bir detay varsa söyle; onayladığında adım adım geliştirme planına ve kuruluma geçeceğim.
