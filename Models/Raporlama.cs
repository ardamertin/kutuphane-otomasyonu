using System.ComponentModel;

namespace KutuphaneOtomasyonu.Models;

/// <summary>Rapor ekranındaki durum filtresi seçenekleri.</summary>
public enum RaporDurumu
{
    Tumu,
    Oduncte,
    IadeEdildi,
    Geciken
}

/// <summary>"En çok ödünç alınan kitaplar" sorgusunun (GROUP BY + COUNT) bir satırı.</summary>
public class KitapIstatistik
{
    [DisplayName("Sıra")]
    public int Sira { get; set; }

    [Browsable(false)]
    public int KitapId { get; set; }

    [DisplayName("Kitap Adı")]
    public string KitapAdi { get; set; } = string.Empty;

    [DisplayName("Yazar")]
    public string Yazar { get; set; } = string.Empty;

    [DisplayName("Kategori")]
    public string Kategori { get; set; } = string.Empty;

    [DisplayName("Ödünç Sayısı")]
    public int OduncSayisi { get; set; }

    public KitapIstatistik()
    {
    }

    public KitapIstatistik(int sira, int kitapId, string kitapAdi, string yazar, string kategori, int oduncSayisi)
    {
        Sira = sira;
        KitapId = kitapId;
        KitapAdi = kitapAdi;
        Yazar = yazar;
        Kategori = kategori;
        OduncSayisi = oduncSayisi;
    }
}

/// <summary>Ana formdaki özet kartlarında gösterilen anlık istatistikler.</summary>
public class OzetIstatistik
{
    public int KitapCesidi { get; }
    public int ToplamKopya { get; }
    public int UyeSayisi { get; }
    public int AktifOdunc { get; }
    public int Geciken { get; }

    public OzetIstatistik(int kitapCesidi, int toplamKopya, int uyeSayisi, int aktifOdunc, int geciken)
    {
        KitapCesidi = kitapCesidi;
        ToplamKopya = toplamKopya;
        UyeSayisi = uyeSayisi;
        AktifOdunc = aktifOdunc;
        Geciken = geciken;
    }
}
