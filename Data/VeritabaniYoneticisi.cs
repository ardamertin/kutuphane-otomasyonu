using System.Globalization;
using System.Text;
using KutuphaneOtomasyonu.Models;
using Microsoft.Data.Sqlite;

namespace KutuphaneOtomasyonu.Data;

/// <summary>
/// Tüm SQLite veritabanı işlemlerini kapsülleyen sınıf. Bağlantı dizesi yapıcı metot ile alınır;
/// formlar SQL yazmaz, yalnızca bu sınıfın metotlarını model nesneleriyle çağırır.
/// </summary>
public class VeritabaniYoneticisi
{
    private const string TarihFormati = "yyyy-MM-dd";
    private readonly string _baglantiDizesi;

    public string BaglantiDizesi => _baglantiDizesi;

    public VeritabaniYoneticisi(string baglantiDizesi)
    {
        if (string.IsNullOrWhiteSpace(baglantiDizesi))
            throw new ArgumentException("Bağlantı dizesi boş olamaz.", nameof(baglantiDizesi));
        _baglantiDizesi = baglantiDizesi;
    }

    #region Yardımcı metotlar

    private SqliteConnection BaglantiAc()
    {
        var baglanti = new SqliteConnection(_baglantiDizesi);
        baglanti.Open();
        using var pragma = baglanti.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return baglanti;
    }

    private static SqliteCommand Komut(SqliteConnection baglanti, string sql, SqliteTransaction? islem = null,
                                       params (string Ad, object? Deger)[] parametreler)
    {
        var komut = baglanti.CreateCommand();
        komut.CommandText = sql;
        komut.Transaction = islem;
        foreach (var (ad, deger) in parametreler)
            komut.Parameters.AddWithValue(ad, deger ?? DBNull.Value);
        return komut;
    }

    private static string TarihYaz(DateTime tarih) => tarih.ToString(TarihFormati, CultureInfo.InvariantCulture);

    private static DateTime TarihOku(string metin) =>
        DateTime.ParseExact(metin, TarihFormati, CultureInfo.InvariantCulture);

    private static string MetinOku(SqliteDataReader r, int i) => r.IsDBNull(i) ? string.Empty : r.GetString(i);

    private static bool KisitIhlaliMi(SqliteException ex) => ex.SqliteErrorCode == 19; // SQLITE_CONSTRAINT

    #endregion

    #region Kurulum ve örnek veriler

    /// <summary>Veritabanı dosyası ve tablolar yoksa oluşturur; tablolar boşsa örnek veri ekler.</summary>
    public void VeritabaniniHazirla()
    {
        using (var baglanti = BaglantiAc())
        using (var komut = Komut(baglanti, @"
            CREATE TABLE IF NOT EXISTS Kitaplar (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                KitapAdi    TEXT    NOT NULL,
                Yazar       TEXT    NOT NULL,
                Kategori    TEXT    NOT NULL,
                Yayinevi    TEXT,
                BasimYili   INTEGER,
                StokAdedi   INTEGER NOT NULL DEFAULT 0 CHECK (StokAdedi >= 0)
            );

            CREATE TABLE IF NOT EXISTS Uyeler (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                AdSoyad     TEXT    NOT NULL,
                OgrenciNo   TEXT    NOT NULL UNIQUE,
                Telefon     TEXT,
                Eposta      TEXT,
                KayitTarihi TEXT    NOT NULL
            );

            CREATE TABLE IF NOT EXISTS OduncIslemleri (
                Id              INTEGER PRIMARY KEY AUTOINCREMENT,
                KitapId         INTEGER NOT NULL REFERENCES Kitaplar(Id),
                UyeId           INTEGER NOT NULL REFERENCES Uyeler(Id),
                OduncTarihi     TEXT    NOT NULL,
                SonTeslimTarihi TEXT    NOT NULL,
                IadeTarihi      TEXT    NULL,
                Durum           TEXT    NOT NULL DEFAULT 'Ödünçte'
                                CHECK (Durum IN ('Ödünçte', 'İade Edildi'))
            );

            CREATE INDEX IF NOT EXISTS IX_Odunc_Kitap ON OduncIslemleri(KitapId);
            CREATE INDEX IF NOT EXISTS IX_Odunc_Uye   ON OduncIslemleri(UyeId);
            CREATE INDEX IF NOT EXISTS IX_Odunc_Durum ON OduncIslemleri(Durum);"))
        {
            komut.ExecuteNonQuery();
        }

        if (KayitSayisi("Kitaplar") == 0 && KayitSayisi("Uyeler") == 0 && KayitSayisi("OduncIslemleri") == 0)
            OrnekVerileriEkle();
    }

    private long KayitSayisi(string tablo)
    {
        using var baglanti = BaglantiAc();
        using var komut = Komut(baglanti, $"SELECT COUNT(*) FROM {tablo}");
        return (long)komut.ExecuteScalar()!;
    }

    /// <summary>Test için 10 kitap, 5 üye ve 8 ödünç kaydı ekler (hepsi model nesneleri üzerinden).</summary>
    private void OrnekVerileriEkle()
    {
        var kitaplar = new[]
        {
            // Bilim kurgu
            new Kitap("Vakıf", "Isaac Asimov", "Bilim Kurgu", "İthaki Yayınları", 2021, 4),
            new Kitap("Dune", "Frank Herbert", "Bilim Kurgu", "İthaki Yayınları", 2020, 3),
            // Yapay zekâ
            new Kitap("Yapay Zekâ: Modern Bir Yaklaşım", "Stuart Russell, Peter Norvig", "Yapay Zekâ", "Pearson", 2021, 2),
            new Kitap("Hayat 3.0", "Max Tegmark", "Yapay Zekâ", "Pegasus Yayınları", 2019, 3),
            // Yazılım mimarisi
            new Kitap("Clean Architecture", "Robert C. Martin", "Yazılım Mimarisi", "Pearson", 2017, 3),
            new Kitap("Domain-Driven Design", "Eric Evans", "Yazılım Mimarisi", "Addison-Wesley", 2003, 2),
            new Kitap("Designing Data-Intensive Applications", "Martin Kleppmann", "Yazılım Mimarisi", "O'Reilly", 2017, 2),
            // Modern edebiyat
            new Kitap("Klara ile Güneş", "Kazuo Ishiguro", "Modern Edebiyat", "Yapı Kredi Yayınları", 2021, 3),
            new Kitap("Saatleri Ayarlama Enstitüsü", "Ahmet Hamdi Tanpınar", "Modern Edebiyat", "Dergâh Yayınları", 2019, 3),
            new Kitap("Benim Adım Kırmızı", "Orhan Pamuk", "Modern Edebiyat", "Yapı Kredi Yayınları", 2018, 2),
        };
        foreach (var kitap in kitaplar) KitapEkle(kitap);

        var bugun = DateTime.Today;
        var uyeler = new[]
        {
            new Uye("Defne Arslantürk", "150120013", "0541 218 47 30", "defne.arslanturk@ogrenci.mtk.edu.tr", bugun.AddMonths(-9)),
            new Uye("Kaan Yıldırımoğlu", "150121027", "0542 309 51 62", "kaan.yildirimoglu@ogrenci.mtk.edu.tr", bugun.AddMonths(-6)),
            new Uye("Ecrin Korkmazer", "150122041", "0543 417 26 84", "ecrin.korkmazer@ogrenci.mtk.edu.tr", bugun.AddMonths(-4)),
            new Uye("Barış Aydoğdu", "150123058", "0544 526 73 19", "baris.aydogdu@ogrenci.mtk.edu.tr", bugun.AddMonths(-2)),
            new Uye("Nehir Özkaynak", "150124066", "0545 634 98 25", "nehir.ozkaynak@ogrenci.mtk.edu.tr", bugun.AddDays(-20)),
        };
        foreach (var uye in uyeler) UyeEkle(uye);

        // (kitap, üye, kaç gün önce alındı, süre, kaç gün önce iade edildi | null = hâlâ ödünçte)
        var oduncler = new (int Kitap, int Uye, int GunOnce, int Sure, int? IadeGunOnce)[]
        {
            (1, 0, 58, 14, 46),   // Dune — zamanında iade
            (4, 1, 42, 14, 25),   // Clean Architecture — 3 gün geç iade
            (1, 2, 31, 14, 18),   // Dune — zamanında iade
            (6, 0, 24, 14, null), // Designing Data-Intensive Applications — ödünçte, gecikmiş
            (7, 3,  9, 14, null), // Klara ile Güneş — ödünçte
            (1, 4,  6, 14, null), // Dune — ödünçte
            (2, 1, 21, 14, null), // Yapay Zekâ: Modern Bir Yaklaşım — ödünçte, gecikmiş
            (4, 2,  2, 14, null), // Clean Architecture — ödünçte
        };
        foreach (var o in oduncler)
        {
            var oduncTarihi = bugun.AddDays(-o.GunOnce);
            var islem = new OduncIslem(kitaplar[o.Kitap].Id, uyeler[o.Uye].Id, oduncTarihi, oduncTarihi.AddDays(o.Sure));
            OduncVer(islem);
            if (o.IadeGunOnce.HasValue)
                IadeAl(islem.Id, bugun.AddDays(-o.IadeGunOnce.Value));
        }
    }

    #endregion

    #region Kitap işlemleri

    public List<Kitap> KitaplariGetir()
    {
        var liste = new List<Kitap>();
        using var baglanti = BaglantiAc();
        using var komut = Komut(baglanti,
            "SELECT Id, KitapAdi, Yazar, Kategori, Yayinevi, BasimYili, StokAdedi FROM Kitaplar ORDER BY Id");
        using var r = komut.ExecuteReader();
        while (r.Read())
        {
            liste.Add(new Kitap(r.GetInt32(0), r.GetString(1), r.GetString(2), MetinOku(r, 3), MetinOku(r, 4),
                                r.IsDBNull(5) ? 0 : r.GetInt32(5), r.GetInt32(6)));
        }
        return liste;
    }

    public List<Kitap> StoktakiKitaplariGetir() => KitaplariGetir()
        .Where(k => k.StokAdedi > 0)
        .OrderBy(k => k.KitapAdi, StringComparer.Create(new CultureInfo("tr-TR"), true))
        .ToList();

    public int KitapEkle(Kitap kitap)
    {
        var hata = kitap.Dogrula();
        if (hata != null) throw new InvalidOperationException(hata);

        using var baglanti = BaglantiAc();
        using var komut = Komut(baglanti, @"
            INSERT INTO Kitaplar (KitapAdi, Yazar, Kategori, Yayinevi, BasimYili, StokAdedi)
            VALUES (@adi, @yazar, @kategori, @yayinevi, @yil, @stok);
            SELECT last_insert_rowid();", null,
            ("@adi", kitap.KitapAdi), ("@yazar", kitap.Yazar), ("@kategori", kitap.Kategori),
            ("@yayinevi", kitap.Yayinevi), ("@yil", kitap.BasimYili), ("@stok", kitap.StokAdedi));
        kitap.Id = Convert.ToInt32(komut.ExecuteScalar());
        return kitap.Id;
    }

    public void KitapGuncelle(Kitap kitap)
    {
        var hata = kitap.Dogrula();
        if (hata != null) throw new InvalidOperationException(hata);
        if (kitap.YeniKayitMi) throw new InvalidOperationException("Güncellenecek kitap seçilmedi.");

        using var baglanti = BaglantiAc();
        using var komut = Komut(baglanti, @"
            UPDATE Kitaplar SET KitapAdi = @adi, Yazar = @yazar, Kategori = @kategori,
                   Yayinevi = @yayinevi, BasimYili = @yil, StokAdedi = @stok
            WHERE Id = @id", null,
            ("@adi", kitap.KitapAdi), ("@yazar", kitap.Yazar), ("@kategori", kitap.Kategori),
            ("@yayinevi", kitap.Yayinevi), ("@yil", kitap.BasimYili), ("@stok", kitap.StokAdedi), ("@id", kitap.Id));
        if (komut.ExecuteNonQuery() == 0) throw new InvalidOperationException("Kitap bulunamadı.");
    }

    /// <summary>
    /// Kitabı siler. Ödünçte olan kopyası varsa silmeye izin vermez; geçmiş (iade edilmiş) ödünç kayıtlarını
    /// da aynı işlem (transaction) içinde temizler.
    /// </summary>
    public void KitapSil(int kitapId)
    {
        using var baglanti = BaglantiAc();
        using var tx = baglanti.BeginTransaction();

        using (var kontrol = Komut(baglanti, "SELECT COUNT(*) FROM OduncIslemleri WHERE KitapId = @id AND Durum = @durum", tx,
                   ("@id", kitapId), ("@durum", OduncIslem.DurumOduncte)))
        {
            if ((long)kontrol.ExecuteScalar()! > 0)
                throw new InvalidOperationException("Bu kitabın ödünçte olan kopyaları var. Önce iade alınmalıdır.");
        }

        using (var gecmis = Komut(baglanti, "DELETE FROM OduncIslemleri WHERE KitapId = @id", tx, ("@id", kitapId)))
            gecmis.ExecuteNonQuery();
        using (var sil = Komut(baglanti, "DELETE FROM Kitaplar WHERE Id = @id", tx, ("@id", kitapId)))
        {
            if (sil.ExecuteNonQuery() == 0) throw new InvalidOperationException("Kitap bulunamadı.");
        }
        tx.Commit();
    }

    #endregion

    #region Üye işlemleri

    public List<Uye> UyeleriGetir()
    {
        var liste = new List<Uye>();
        using var baglanti = BaglantiAc();
        using var komut = Komut(baglanti,
            "SELECT Id, AdSoyad, OgrenciNo, Telefon, Eposta, KayitTarihi FROM Uyeler ORDER BY Id");
        using var r = komut.ExecuteReader();
        while (r.Read())
        {
            liste.Add(new Uye(r.GetInt32(0), r.GetString(1), r.GetString(2), MetinOku(r, 3), MetinOku(r, 4),
                              TarihOku(r.GetString(5))));
        }
        return liste;
    }

    public int UyeEkle(Uye uye)
    {
        var hata = uye.Dogrula();
        if (hata != null) throw new InvalidOperationException(hata);

        try
        {
            using var baglanti = BaglantiAc();
            using var komut = Komut(baglanti, @"
                INSERT INTO Uyeler (AdSoyad, OgrenciNo, Telefon, Eposta, KayitTarihi)
                VALUES (@ad, @no, @tel, @eposta, @tarih);
                SELECT last_insert_rowid();", null,
                ("@ad", uye.AdSoyad), ("@no", uye.OgrenciNo), ("@tel", uye.Telefon),
                ("@eposta", uye.Eposta), ("@tarih", TarihYaz(uye.KayitTarihi)));
            uye.Id = Convert.ToInt32(komut.ExecuteScalar());
            return uye.Id;
        }
        catch (SqliteException ex) when (KisitIhlaliMi(ex))
        {
            throw new InvalidOperationException($"{uye.OgrenciNo} numaralı öğrenci zaten kayıtlı.", ex);
        }
    }

    public void UyeGuncelle(Uye uye)
    {
        var hata = uye.Dogrula();
        if (hata != null) throw new InvalidOperationException(hata);
        if (uye.YeniKayitMi) throw new InvalidOperationException("Güncellenecek üye seçilmedi.");

        try
        {
            using var baglanti = BaglantiAc();
            using var komut = Komut(baglanti, @"
                UPDATE Uyeler SET AdSoyad = @ad, OgrenciNo = @no, Telefon = @tel, Eposta = @eposta, KayitTarihi = @tarih
                WHERE Id = @id", null,
                ("@ad", uye.AdSoyad), ("@no", uye.OgrenciNo), ("@tel", uye.Telefon),
                ("@eposta", uye.Eposta), ("@tarih", TarihYaz(uye.KayitTarihi)), ("@id", uye.Id));
            if (komut.ExecuteNonQuery() == 0) throw new InvalidOperationException("Üye bulunamadı.");
        }
        catch (SqliteException ex) when (KisitIhlaliMi(ex))
        {
            throw new InvalidOperationException($"{uye.OgrenciNo} numarası başka bir üyeye ait.", ex);
        }
    }

    /// <summary>Üyeyi siler. Elinde iade edilmemiş kitap varsa silmeye izin vermez.</summary>
    public void UyeSil(int uyeId)
    {
        using var baglanti = BaglantiAc();
        using var tx = baglanti.BeginTransaction();

        using (var kontrol = Komut(baglanti, "SELECT COUNT(*) FROM OduncIslemleri WHERE UyeId = @id AND Durum = @durum", tx,
                   ("@id", uyeId), ("@durum", OduncIslem.DurumOduncte)))
        {
            if ((long)kontrol.ExecuteScalar()! > 0)
                throw new InvalidOperationException("Bu üyenin iade etmediği kitaplar var. Önce iade alınmalıdır.");
        }

        using (var gecmis = Komut(baglanti, "DELETE FROM OduncIslemleri WHERE UyeId = @id", tx, ("@id", uyeId)))
            gecmis.ExecuteNonQuery();
        using (var sil = Komut(baglanti, "DELETE FROM Uyeler WHERE Id = @id", tx, ("@id", uyeId)))
        {
            if (sil.ExecuteNonQuery() == 0) throw new InvalidOperationException("Üye bulunamadı.");
        }
        tx.Commit();
    }

    #endregion

    #region Ödünç / iade işlemleri

    /// <summary>
    /// Kitabı ödünç verir: OduncIslemleri tablosuna kayıt ekler ve kitabın stoğunu 1 azaltır (tek transaction).
    /// </summary>
    public int OduncVer(OduncIslem islem)
    {
        var hata = islem.Dogrula();
        if (hata != null) throw new InvalidOperationException(hata);

        using var baglanti = BaglantiAc();
        using var tx = baglanti.BeginTransaction();

        using (var stok = Komut(baglanti, "SELECT StokAdedi FROM Kitaplar WHERE Id = @id", tx, ("@id", islem.KitapId)))
        {
            var sonuc = stok.ExecuteScalar();
            if (sonuc == null) throw new InvalidOperationException("Kitap bulunamadı.");
            if (Convert.ToInt32(sonuc) <= 0) throw new InvalidOperationException("Bu kitabın stoğu tükenmiş.");
        }

        using (var tekrar = Komut(baglanti,
                   "SELECT COUNT(*) FROM OduncIslemleri WHERE KitapId = @k AND UyeId = @u AND Durum = @durum", tx,
                   ("@k", islem.KitapId), ("@u", islem.UyeId), ("@durum", OduncIslem.DurumOduncte)))
        {
            if ((long)tekrar.ExecuteScalar()! > 0)
                throw new InvalidOperationException("Bu üye bu kitabı zaten ödünç almış ve henüz iade etmemiş.");
        }

        using (var ekle = Komut(baglanti, @"
                   INSERT INTO OduncIslemleri (KitapId, UyeId, OduncTarihi, SonTeslimTarihi, IadeTarihi, Durum)
                   VALUES (@k, @u, @odunc, @son, NULL, @durum);
                   SELECT last_insert_rowid();", tx,
                   ("@k", islem.KitapId), ("@u", islem.UyeId), ("@odunc", TarihYaz(islem.OduncTarihi)),
                   ("@son", TarihYaz(islem.SonTeslimTarihi)), ("@durum", OduncIslem.DurumOduncte)))
        {
            islem.Id = Convert.ToInt32(ekle.ExecuteScalar());
        }

        using (var dus = Komut(baglanti, "UPDATE Kitaplar SET StokAdedi = StokAdedi - 1 WHERE Id = @id", tx,
                   ("@id", islem.KitapId)))
            dus.ExecuteNonQuery();

        tx.Commit();
        islem.Durum = OduncIslem.DurumOduncte;
        return islem.Id;
    }

    /// <summary>
    /// İade alır: kaydın durumunu 'İade Edildi' yapar, iade tarihini yazar ve kitabın stoğunu 1 artırır.
    /// </summary>
    public void IadeAl(int islemId, DateTime iadeTarihi)
    {
        using var baglanti = BaglantiAc();
        using var tx = baglanti.BeginTransaction();

        int kitapId;
        using (var oku = Komut(baglanti, "SELECT KitapId, Durum, OduncTarihi FROM OduncIslemleri WHERE Id = @id", tx,
                   ("@id", islemId)))
        using (var r = oku.ExecuteReader())
        {
            if (!r.Read()) throw new InvalidOperationException("Ödünç kaydı bulunamadı.");
            if (r.GetString(1) != OduncIslem.DurumOduncte)
                throw new InvalidOperationException("Bu kitap zaten iade edilmiş.");
            if (iadeTarihi.Date < TarihOku(r.GetString(2)))
                throw new InvalidOperationException("İade tarihi ödünç tarihinden önce olamaz.");
            kitapId = r.GetInt32(0);
        }

        using (var guncelle = Komut(baglanti,
                   "UPDATE OduncIslemleri SET Durum = @durum, IadeTarihi = @tarih WHERE Id = @id", tx,
                   ("@durum", OduncIslem.DurumIadeEdildi), ("@tarih", TarihYaz(iadeTarihi)), ("@id", islemId)))
            guncelle.ExecuteNonQuery();

        using (var artir = Komut(baglanti, "UPDATE Kitaplar SET StokAdedi = StokAdedi + 1 WHERE Id = @id", tx,
                   ("@id", kitapId)))
            artir.ExecuteNonQuery();

        tx.Commit();
    }

    /// <summary>Ödünç kayıtlarını duruma, üyeye ve ödünç tarihi aralığına göre dinamik olarak filtreler.</summary>
    public List<OduncIslem> OduncIslemleriniGetir(RaporDurumu durum = RaporDurumu.Tumu, int? uyeId = null,
                                                   DateTime? baslangic = null, DateTime? bitis = null)
    {
        var sql = new StringBuilder(@"
            SELECT o.Id, o.KitapId, o.UyeId, o.OduncTarihi, o.SonTeslimTarihi, o.IadeTarihi, o.Durum,
                   k.KitapAdi, u.AdSoyad
            FROM OduncIslemleri o
            INNER JOIN Kitaplar k ON k.Id = o.KitapId
            INNER JOIN Uyeler   u ON u.Id = o.UyeId
            WHERE 1 = 1");
        var prm = new List<(string, object?)>();

        switch (durum)
        {
            case RaporDurumu.Oduncte:
                sql.Append(" AND o.Durum = @oduncte");
                prm.Add(("@oduncte", OduncIslem.DurumOduncte));
                break;
            case RaporDurumu.IadeEdildi:
                sql.Append(" AND o.Durum = @iade");
                prm.Add(("@iade", OduncIslem.DurumIadeEdildi));
                break;
            case RaporDurumu.Geciken:
                sql.Append(" AND o.Durum = @oduncte AND o.SonTeslimTarihi < @bugun");
                prm.Add(("@oduncte", OduncIslem.DurumOduncte));
                prm.Add(("@bugun", TarihYaz(DateTime.Today)));
                break;
        }
        if (uyeId.HasValue)
        {
            sql.Append(" AND o.UyeId = @uye");
            prm.Add(("@uye", uyeId.Value));
        }
        if (baslangic.HasValue)
        {
            sql.Append(" AND o.OduncTarihi >= @bas");
            prm.Add(("@bas", TarihYaz(baslangic.Value)));
        }
        if (bitis.HasValue)
        {
            sql.Append(" AND o.OduncTarihi <= @bit");
            prm.Add(("@bit", TarihYaz(bitis.Value)));
        }
        sql.Append(" ORDER BY o.OduncTarihi DESC, o.Id DESC");

        var liste = new List<OduncIslem>();
        using var baglanti = BaglantiAc();
        using var komut = Komut(baglanti, sql.ToString(), null, prm.ToArray());
        using var r = komut.ExecuteReader();
        while (r.Read())
        {
            var islem = new OduncIslem(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2),
                TarihOku(r.GetString(3)), TarihOku(r.GetString(4)),
                r.IsDBNull(5) ? null : TarihOku(r.GetString(5)), r.GetString(6))
            {
                KitapAdi = r.GetString(7),
                UyeAdSoyad = r.GetString(8)
            };
            liste.Add(islem);
        }
        return liste;
    }

    #endregion

    #region Raporlar ve istatistikler

    /// <summary>En çok ödünç alınan kitaplar (GROUP BY + COUNT).</summary>
    public List<KitapIstatistik> EnCokOduncAlinanKitaplar(int adet = 10)
    {
        var liste = new List<KitapIstatistik>();
        using var baglanti = BaglantiAc();
        using var komut = Komut(baglanti, @"
            SELECT k.Id, k.KitapAdi, k.Yazar, k.Kategori, COUNT(o.Id) AS OduncSayisi
            FROM OduncIslemleri o
            INNER JOIN Kitaplar k ON k.Id = o.KitapId
            GROUP BY k.Id, k.KitapAdi, k.Yazar, k.Kategori
            ORDER BY OduncSayisi DESC, k.KitapAdi ASC
            LIMIT @adet", null, ("@adet", adet));
        using var r = komut.ExecuteReader();
        var sira = 1;
        while (r.Read())
        {
            liste.Add(new KitapIstatistik(sira++, r.GetInt32(0), r.GetString(1), r.GetString(2),
                                          MetinOku(r, 3), r.GetInt32(4)));
        }
        return liste;
    }

    public OzetIstatistik OzetGetir()
    {
        using var baglanti = BaglantiAc();
        using var komut = Komut(baglanti, @"
            SELECT (SELECT COUNT(*) FROM Kitaplar),
                   (SELECT IFNULL(SUM(StokAdedi), 0) FROM Kitaplar),
                   (SELECT COUNT(*) FROM Uyeler),
                   (SELECT COUNT(*) FROM OduncIslemleri WHERE Durum = @oduncte),
                   (SELECT COUNT(*) FROM OduncIslemleri WHERE Durum = @oduncte AND SonTeslimTarihi < @bugun)",
            null, ("@oduncte", OduncIslem.DurumOduncte), ("@bugun", TarihYaz(DateTime.Today)));
        using var r = komut.ExecuteReader();
        r.Read();
        return new OzetIstatistik(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetInt32(3), r.GetInt32(4));
    }

    #endregion
}
