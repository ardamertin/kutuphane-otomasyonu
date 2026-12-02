using System.ComponentModel;

namespace KutuphaneOtomasyonu.Models;

/// <summary>Kitaplar tablosundaki bir kaydı temsil eder.</summary>
public class Kitap : BaseEntity
{
    [DisplayName("Kitap Adı")]
    public string KitapAdi { get; set; } = string.Empty;

    [DisplayName("Yazar")]
    public string Yazar { get; set; } = string.Empty;

    [DisplayName("Kategori")]
    public string Kategori { get; set; } = string.Empty;

    [DisplayName("Yayınevi")]
    public string Yayinevi { get; set; } = string.Empty;

    [DisplayName("Basım Yılı")]
    public int BasimYili { get; set; }

    [DisplayName("Stok")]
    public int StokAdedi { get; set; }

    /// <summary>Parametresiz yapıcı metot.</summary>
    public Kitap()
    {
    }

    /// <summary>Yeni bir kitap kaydı oluşturmak için parametreli yapıcı metot.</summary>
    public Kitap(string kitapAdi, string yazar, string kategori, string yayinevi, int basimYili, int stokAdedi)
    {
        KitapAdi = (kitapAdi ?? string.Empty).Trim();
        Yazar = (yazar ?? string.Empty).Trim();
        Kategori = (kategori ?? string.Empty).Trim();
        Yayinevi = (yayinevi ?? string.Empty).Trim();
        BasimYili = basimYili;
        StokAdedi = stokAdedi;
    }

    /// <summary>Var olan (Id'si bilinen) bir kitap için parametreli yapıcı metot.</summary>
    public Kitap(int id, string kitapAdi, string yazar, string kategori, string yayinevi, int basimYili, int stokAdedi)
        : this(kitapAdi, yazar, kategori, yayinevi, basimYili, stokAdedi)
    {
        Id = id;
    }

    public override string? Dogrula()
    {
        if (string.IsNullOrWhiteSpace(KitapAdi)) return "Kitap adı boş bırakılamaz.";
        if (string.IsNullOrWhiteSpace(Yazar)) return "Yazar adı boş bırakılamaz.";
        if (string.IsNullOrWhiteSpace(Kategori)) return "Kategori boş bırakılamaz.";
        if (BasimYili < 1450 || BasimYili > DateTime.Today.Year) return $"Basım yılı 1450 ile {DateTime.Today.Year} arasında olmalıdır.";
        if (StokAdedi < 0) return "Stok adedi negatif olamaz.";
        return null;
    }

    public override string ToString() => $"{KitapAdi} — {Yazar}  (Stok: {StokAdedi})";
}
