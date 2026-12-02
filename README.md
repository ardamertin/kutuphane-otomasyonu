# 📚 Kütüphane Otomasyonu

C# **Windows Forms** ve taşınabilir **SQLite** veritabanı ile geliştirilmiş bir kütüphane yönetim uygulaması.
Kitap ve üye kayıtları, ödünç verme / iade alma ve filtrelenebilir raporlar tek bir masaüstü uygulamasında toplanmıştır.

## Özellikler

- **Kurulumsuz veritabanı:** İlk açılışta `kutuphane.db` dosyası ve 3 tablo otomatik oluşturulur.
  Test için **10 kitap, 5 üye ve 8 ödünç kaydı** (iade edilmiş, ödünçte ve gecikmiş örnekler) eklenir.
- **OOP mimarisi:** `BaseEntity` soyut sınıfından türeyen `Kitap`, `Uye`, `OduncIslem` modelleri.
  Tüm modellerde parametresiz ve parametreli yapıcı metotlar (constructor) bulunur; formlar veritabanı
  işlemlerini `new Kitap(...)`, `new Uye(...)`, `new OduncIslem(...)` nesneleri üzerinden yapar.
- **Kapsüllenmiş veri katmanı:** Tüm SQL işlemleri, bağlantı dizesini yapıcı metotla alan
  `VeritabaniYoneticisi` sınıfındadır. Parametreli sorgular (SQL injection koruması) ve stok değişen
  işlemlerde **transaction** kullanılır.
- **Modern arayüz:** Koyu yan menü, renkli başlık bantları, istatistik kartları, düz (flat) butonlar ve
  gecikmiş kayıtları kırmızıyla vurgulayan tablolar.

## Veritabanı Şeması

| Tablo | Kolonlar |
|---|---|
| `Kitaplar` | `Id`, `KitapAdi`, `Yazar`, `Kategori`, `Yayinevi`, `BasimYili`, `StokAdedi` |
| `Uyeler` | `Id`, `AdSoyad`, `OgrenciNo` (benzersiz), `Telefon`, `Eposta`, `KayitTarihi` |
| `OduncIslemleri` | `Id`, `KitapId` → Kitaplar, `UyeId` → Uyeler, `OduncTarihi`, `SonTeslimTarihi`, `IadeTarihi`, `Durum` (`'Ödünçte'` / `'İade Edildi'`) |

## Formlar (Ekranlar)

| # | Form | Açıklama |
|---|---|---|
| 1 | `AnaForm` | Karşılama paneli; **Toplam Kitap, Toplam Üye, Aktif Ödünç, Geciken** kartları, hızlı erişim kutucukları, yan menü ve son ödünç hareketleri. |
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
└── Forms/
    ├── Tema.cs                    # Ortak renkler, yazı tipleri, kontrol üreticileri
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
