# Sürü • Windows masaüstü

## [Proje raporunu burada oku →](RAPOR.md)

**YMH219 · Kahraman Kaya · 23 sayfa**  
[PDF’yi indir](https://github.com/nmrhk8375/Suru/raw/refs/heads/main/docs/Suru-NTP-230541024.pdf) · [PDF önizlemesi](docs/Suru-NTP-230541024.pdf) · [Uygulama ekranları](RAPOR.md#sayfa-11) · [Veritabanı](RAPOR.md#sayfa-17)

<a href="RAPOR.md"><img src="docs/sayfalar/sayfa-01.png" width="260" alt="Sürü proje raporu kapağı — tüm sayfaları aç"></a>

## Proje

Sürü, büyükbaş hayvan kayıtlarını, süt üretimini, sağlık kontrollerini ve gelir-gider takibini tek uygulamada toplar. YMH219 Nesne Tabanlı Programlama dersi için C# ve PostgreSQL ile geliştirilmiştir.

## Derleme

1. Visual Studio 2022, .NET masaüstü geliştirme araçları ve .NET Framework 4.8 Developer Pack ile `Suru.sln` dosyasını açın.
2. NuGet paketlerini geri yükleyin. Komut satırı alternatifi `nuget restore Suru.sln -PackagesDirectory packages`.
3. Lisanslı DevExpress 24.1 kurulumunuzdan proje referanslarında belirtilen DLL dosyalarını ve bağımlılıklarını `lib` klasörüne yerleştirin veya referans yollarını güncelleyin. Ticari DLL dosyaları depoya dahil edilmedi.
4. Release / Any CPU yapılandırmasıyla derleyin. Çalıştırılacak dosya `bin/Release/Suru.exe` altında oluşur.

Yeni hesaplar ve çiftlik verileri PostgreSQL içindeki `suru` şemasında tutulur. Eski hesaplar veya kayıtlar otomatik aktarılmaz. Her hesap ayrı bir çiftliği temsil eder.

## İlk kurulum

1. Windows 10 veya 11 üzerinde .NET Framework 4.8 ve erişilebilir bir PostgreSQL sunucusu kullanın. Şema PostgreSQL 16 ile sınandı.
2. PostgreSQL yöneticisiyle pgAdmin'den bir oturum açma rolü ve bu role ait boş bir veritabanı oluşturun. İkisine de `suru` adını verebilirsiniz. Role yönetici yetkisi vermeyin. Parolayı rolün özelliklerinden belirleyin.
3. Yeni veritabanına rol sahibi olarak bağlanın. pgAdmin Query Tool içinde `schema.sql` dosyasını açıp çalıştırın. Bu işlem yalnızca ilk kurulumda gerekir.
4. Uygulama varsayılan olarak localhost üzerindeki suru veritabanını ve suru rolünü kullanır. Parolayı Windows kullanıcı profilindeki PostgreSQL parola dosyasında tutabilirsiniz. Standart konum `%APPDATA%\postgresql\pgpass.conf` olup örnek satır `localhost:5432:suru:suru:PAROLANIZ` biçimindedir. Dosya erişimini ilgili Windows kullanıcısıyla sınırlayın. Farklı sunucu ve kullanıcı bilgileri için uygulama başlamadan önce `SURU_DB` ortam değişkenini Npgsql bağlantı dizesi olarak tanımlayın. Bu değişken yapılandırma dosyasındaki bağlantının tamamını geçersiz kılar.
5. `Suru.exe` dosyasını DLL dosyaları ve `Suru.exe.config` ile aynı klasörde çalıştırın. İlk açılışta e-posta ve en az sekiz karakterli parola girip **Hesap oluştur** düğmesine basın. Uygulamada hazır demo hesabı yoktur.

## Kullanım

- **Hayvanlar** ekranında önce küpe numarası ile kayıt oluşturun. Satırı seçip **Hayvan kartı** ile süt ve sağlık geçmişini inceleyin. Geçmişi olan hayvanları silmek engellenir.
- **Süt üretimi** ekranında her hayvan için günde bir satır bulunur. Sonraki sağımı mevcut satırı düzenleyerek ekleyin. Ana panel bugünün toplamını gösterir.
- **Sağlık** ekranında isteğe bağlı sonraki kontrol tarihini etkinleştirin. Geciken ve yedi gün içinde yapılacak kontroller ana panelde görünür. Görevi kapatmak için kaydı düzenleyip tamamlandı kutusunu işaretleyin.
- **Finans** ekranında tutar, miktar ile birim fiyatın çarpımıdır. Aylık net, o ayın gelirlerinden giderlerin çıkarılmasıyla hesaplanır.
- **Raporlar** son 12 takvim ayını içerir. PDF için **Yazdır / PDF** üzerinden Windows'taki **Microsoft Print to PDF** yazıcısını seçin.
- **Yenile** verileri sunucudan tekrar getirir. Aynı satır eşzamanlı düzenlenirse son kayıt geçerli olur.

## Kaynak ve testler

- `Program.cs` giriş ve düzenleme pencerelerini, `MainWindow.cs` paneli, listeleri ve raporları, `Symbols.cs` simgeleri, `Farm.cs` veri erişimini ve hesaplamaları içerir.
- `tests.sql` ayrı bir test veritabanında şema kurulduktan sonra çalıştırılır. Test işlemi geri alınır. `Tests/Smoke.cs` ayrı bir konsol giriş noktasıdır. Farm.cs ile birlikte Npgsql ve System.Configuration referanslarıyla derleyin. Yalnızca geçici veritabanıyla kullanın. SURU_DB ve SURU_TEST_ONLY=1 gerektirir, test hesapları bırakır.
- C# veri katmanı Linux üzerinde .NET 8 test sürecinde PostgreSQL 16 ile doğrulandı. Windows arayüzü, yüksek DPI ve yazdırma gerçek Windows ortamında henüz sınanmadı.
- Bu sürüm yerel ders projesi için tasarlanmıştır. Uygulama bağlantı rolünü paylaşır. Hesap ayrımı uygulamanın sorgularında sağlanır. Veritabanına doğrudan erişimi olan kullanıcılar için ayrı sunucu yetkilendirmesi gerekir.
