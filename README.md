# MEDEK. — Öğrenme ve Program Çıktıları Analiz Sistemi

MEDEK (Mesleki Eğitim Değerlendirme ve Akreditasyon Derneği) akreditasyon süreçleri kapsamında sınav verilerinden **Soru**, **Ders Öğrenme Çıktısı (DÖÇ)** ve **Program Çıktısı (PÇ)** kazanım analizlerini üreten, eksik öğrenmeleri önceliklendiren ve **PUKÖ** sürekli iyileştirme döngüsünü izleyen tam yığın (full-stack) web uygulaması.

## Teknoloji Yığını
- **Backend:** C# ASP.NET Core 10 Web API, Entity Framework Core 10
- **Veritabanı:** Microsoft SQL Server LocalDB (`(localdb)\MSSQLLocalDB` → `MedekAnalizDb`, 13 tablo)
- **Frontend:** React 19 + TypeScript + Vite + Chart.js (Editorial Siyah-Beyaz tema)
- **Raporlama & Aktarım:** `ClosedXML` (Excel şablon/içe aktarım & rapor), `QuestPDF` (PDF analiz raporu)
- **Doğrulama Testleri:** `xUnit` (`tests/Medek.Tests`)

## Hızlı Çalıştırma
Klasördeki `BASLAT.bat` dosyasına çift tıklayabilir veya terminalden çalıştırabilirsiniz:
```powershell
cd medek-analiz
dotnet run --project src/Medek.Api
```
Uygulama ilk açılışta `MedekAnalizDb` veritabanını, 13 tabloyu ve rapordaki örnek verileri (Bilgisayar Programcılığı, `BLP204`, PÇ1–5, DÖÇ1–5, DÖÇ–PÇ matrisi, Vize/Final sınavları, 5 öğrenci ve PUKÖ kayıtları) otomatik olarak oluşturur.

Tarayıcıda açın: `http://localhost:5080`

### Hazır Test Hesapları
| Rol | E-posta | Parola |
| :--- | :--- | :--- |
| Öğretim Elemanı | `hoca@medek.edu.tr` | `Medek2026!` |
| Yönetici | `admin@medek.edu.tr` | `Medek2026!` |

## Testleri Çalıştırma
```powershell
dotnet test tests/Medek.Tests/Medek.Tests.csproj
```

## Frontend Geliştirme (İsteğe Bağlı)
```powershell
cd client
npm run dev    # http://localhost:5173 (API proxy: 5080)
npm run build  # src/Medek.Api/wwwroot içine derler
```

## Çevrimiçi demo (GitHub Pages)
Tarayıcıda hemen denemek için: **https://mehmetusa1.github.io/medek-analiz/** (giriş ekranında deneme hesapları yazılıdır).

Demo sunucusuzdur: aynı arayüz, örnek verilerin önceden alınmış kopyasıyla çalışır. Salt okunurdur; kayıt/silme işlemleri
yapılmaz ve PDF/Excel dosyaları örnek sınavlar için önceden üretilmiştir. Tam sürüm için yukarıdaki "Hızlı Çalıştırma" adımları kullanılır.
Demo yeniden derlemek için: `cd client && npm run build:demo` (veri kopyası `client/public/demo/`). `main`e her gönderimde Actions otomatik yayınlar.
