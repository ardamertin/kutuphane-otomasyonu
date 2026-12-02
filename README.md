# 📚 Kütüphane Otomasyonu

C# **Windows Forms** ve taşınabilir **SQLite** veritabanı ile geliştirilmiş bir kütüphane yönetim uygulaması.
Kitap ve üye kayıtları, ödünç verme / iade alma ve filtrelenebilir raporlar tek bir masaüstü uygulamasında toplanmıştır.

## Özellikler

- **Kurulumsuz veritabanı:** İlk açılışta `kutuphane.db` dosyası ve 3 tablo otomatik oluşturulur.
  Test için bilim kurgu, yapay zekâ, yazılım mimarisi ve modern edebiyat alanlarından **10 kitap, 5 üye ve 8 ödünç kaydı** (iade edilmiş, ödünçte ve gecikmiş örnekler) eklenir.
- **OOP mimarisi:** `BaseEntity` soyut sınıfından türeyen `Kitap`, `Uye`, `OduncIslem` modelleri.
  Tüm modellerde parametresiz ve parametreli yapıcı metotlar (constructor) bulunur; formlar veritabanı
  işlemlerini `new Kitap(...)`, `new Uye(...)`, `new OduncIslem(...)` nesneleri üzerinden yapar.
- **Kapsüllenmiş veri katmanı:** Tüm SQL işlemleri, bağlantı dizesini yapıcı metotla alan
  `VeritabaniYoneticisi` sınıfındadır. Parametreli sorgular (SQL injection koruması) ve stok değişen
  işlemlerde **transaction** kullanılır.
- **Koyu Antrasit & Zümrüt Yeşili teması (Modern Nordik Kütüphane):** antrasit zemin (`#181A1F`),
  kömür grisi kartlar (`#22252C`), zümrüt vurgu (`#10B981`), kehribar güncelleme (`#F59E0B`) ve
  mercan kırmızısı silme/uyarı (`#EF4444`) renkleri; `Segoe UI Variable` yazı tipi hiyerarşisi,
  koyu başlık çubuğu ve kaydırma çubukları, zebra satırlı koyu tablolar.
- **Yerleşim:** Ana form solda sabit dikey menü + sağda yönetim paneli (canlı saat, 2x2 özet kartları,
  30 sn'de bir yenilenen son işlemler tablosu); alt formlarda üstte 2 satırlı kompakt form kartı,
  altta tam genişlikte tablo.

## Veritabanı Şeması

| Tablo | Kolonlar |
|---|---|
| `Kitaplar` | `Id`, `KitapAdi`, `Yazar`, `Kategori`, `Yayinevi`, `BasimYili`, `StokAdedi` |
| `Uyeler` | `Id`, `AdSoyad`, `OgrenciNo` (benzersiz), `Telefon`, `Eposta`, `KayitTarihi` |
| `OduncIslemleri` | `Id`, `KitapId` → Kitaplar, `UyeId` → Uyeler, `OduncTarihi`, `SonTeslimTarihi`, `IadeTarihi`, `Durum` (`'Ödünçte'` / `'İade Edildi'`) |

## Formlar (Ekranlar)

| # | Form | Açıklama |
|---|---|---|
| 1 | `AnaForm` | "Marmara Teknik Kütüphane Yönetim Sistemi" yönetim paneli: sol dikey menü, canlı saat/tarih, **Toplam Kitap, Kayıtlı Üye, Aktif Ödünç, Geciken İade** 2x2 kartları ve canlı "Son Ödünç İşlemleri" tablosu. |
| 2 | `KitapIslemleriForm` | Kitap **ekleme, güncelleme, silme**, `DataGridView` listeleme, satıra tıklayınca alanların dolması ve kitap adı / yazar / kategoriye göre **anlık arama**. |
| 3 | `UyeIslemleriForm` | Üye **kaydı, güncelleme, silme**, arama ve listeleme (öğrenci no tekrarını engeller). |
| 4 | `OduncIslemlerForm` | ComboBox ile üye ve **stoğu > 0 olan** kitap seçimi. **Ödünç Ver** stoğu 1 azaltır; **İade Al** durumu `İade Edildi` yapar, `IadeTarihi` yazar ve stoğu 1 artırır. |
| 5 | `RaporlarForm` | Duruma (`Tümü`, `Sadece Ödünçte Olanlar`, `İade Edilenler`, `Gecikenler`), üyeye ve tarih aralığına göre **dinamik filtreleme**; `GROUP BY` + `COUNT` ile **en çok ödünç alınan kitaplar** tablosu ve en popüler kitap kartı. |

## Proje Yapısı

```
KutuphaneOtomasyonu/
├── KutuphaneOtomasyonu.sln
├── KutuphaneOtomasyonu.csproj
├── Program.cs                     # Giriş noktası, veritabanını hazırlar
├── Models/
│   ├── BaseEntity.cs              # Ortak soyut ata sınıf (Id, Dogrula)
│   ├── Kitap.cs
│   ├── Uye.cs
│   ├── OduncIslem.cs
│   └── Raporlama.cs               # RaporDurumu, KitapIstatistik, OzetIstatistik
├── Data/
│   └── VeritabaniYoneticisi.cs    # Tüm SQLite işlemleri
├── Theme/
│   ├── Tema.cs                    # Renk paleti, yazı tipleri, koyu mod ve kontrol üreticileri
│   ├── IstatistikKarti.cs         # Yönetim panelindeki 2x2 özet kartı
│   └── KoyuTarihSecici.cs         # Koyu temaya uygun tarih seçici
└── Forms/
    ├── AnaForm.cs
    ├── KitapIslemleriForm.cs
    ├── UyeIslemleriForm.cs
    ├── OduncIslemlerForm.cs
    └── RaporlarForm.cs
```

## Gereksinimler

- Windows 10 / 11
- [.NET SDK](https://dotnet.microsoft.com/download) 8.0 veya daha yeni bir sürüm
  (proje `net8.0-windows` hedefler; `RollForward=Major` sayesinde yalnızca .NET 9/10/11 yüklü makinelerde de çalışır)
- Ek kurulum gerekmez: SQLite, `Microsoft.Data.Sqlite` NuGet paketiyle birlikte gelir.

## Kurulum ve Çalıştırma

```powershell
git clone <depo-adresi>
cd KutuphaneOtomasyonu
dotnet build
dotnet run
```

Visual Studio ile: `KutuphaneOtomasyonu.sln` dosyasını açıp **F5** ile başlatın.

Veritabanı, derlenen uygulamanın yanında (`bin/Debug/net8.0-windows/kutuphane.db`) oluşturulur.
Örnek verilere dönmek için uygulama kapalıyken bu dosyayı silmeniz yeterlidir; bir sonraki açılışta yeniden oluşturulur.

## Kullanılan Teknolojiler

- C# 12 / .NET 8 Windows Forms
- SQLite — `Microsoft.Data.Sqlite` 8.0.11
