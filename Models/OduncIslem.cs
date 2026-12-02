using System.ComponentModel;

namespace KutuphaneOtomasyonu.Models;

/// <summary>OduncIslemleri tablosundaki bir ödünç/iade kaydını temsil eder.</summary>
public class OduncIslem : BaseEntity
{
    public const string DurumOduncte = "Ödünçte";
    public const string DurumIadeEdildi = "İade Edildi";

    [Browsable(false)]
    public int KitapId { get; set; }

    [Browsable(false)]
    public int UyeId { get; set; }

    // Listeleme için JOIN ile doldurulan, tabloda tutulmayan gösterim alanları
    [DisplayName("Üye")]
    public string UyeAdSoyad { get; set; } = string.Empty;

    [DisplayName("Kitap")]
    public string KitapAdi { get; set; } = string.Empty;

    [DisplayName("Ödünç Tarihi")]
    public DateTime OduncTarihi { get; set; } = DateTime.Today;

    [DisplayName("Son Teslim")]
    public DateTime SonTeslimTarihi { get; set; } = DateTime.Today.AddDays(15);

    [DisplayName("İade Tarihi")]
    public DateTime? IadeTarihi { get; set; }

    [DisplayName("Durum")]
    public string Durum { get; set; } = DurumOduncte;

    /// <summary>Teslim tarihini kaç gün aştığı (iade edildiyse iade gününe göre).</summary>
    [DisplayName("Gecikme (Gün)")]
    public int GecikmeGunu
    {
        get
        {
            var referans = IadeTarihi ?? DateTime.Today;
            var gun = (referans.Date - SonTeslimTarihi.Date).Days;
            return gun > 0 ? gun : 0;
        }
    }

    [Browsable(false)]
    public bool GecikmedeMi => Durum == DurumOduncte && DateTime.Today > SonTeslimTarihi.Date;

    /// <summary>Parametresiz yapıcı metot.</summary>
    public OduncIslem()
    {
    }

    /// <summary>Yeni bir ödünç verme işlemi için parametreli yapıcı metot.</summary>
    public OduncIslem(int kitapId, int uyeId, DateTime oduncTarihi, DateTime sonTeslimTarihi)
    {
        KitapId = kitapId;
        UyeId = uyeId;
        OduncTarihi = oduncTarihi.Date;
        SonTeslimTarihi = sonTeslimTarihi.Date;
        IadeTarihi = null;
        Durum = DurumOduncte;
    }

    /// <summary>Veritabanından okunan tam kayıt için parametreli yapıcı metot.</summary>
    public OduncIslem(int id, int kitapId, int uyeId, DateTime oduncTarihi, DateTime sonTeslimTarihi,
                      DateTime? iadeTarihi, string durum)
        : this(kitapId, uyeId, oduncTarihi, sonTeslimTarihi)
    {
        Id = id;
        IadeTarihi = iadeTarihi?.Date;
        Durum = durum;
    }

    public override string? Dogrula()
    {
        if (KitapId <= 0) return "Lütfen bir kitap seçin.";
        if (UyeId <= 0) return "Lütfen bir üye seçin.";
        if (OduncTarihi.Date > DateTime.Today) return "Ödünç tarihi ileri bir tarih olamaz.";
        if (SonTeslimTarihi.Date <= OduncTarihi.Date) return "Son teslim tarihi ödünç tarihinden sonra olmalıdır.";
        if (Durum != DurumOduncte && Durum != DurumIadeEdildi) return "Geçersiz durum değeri.";
        return null;
    }

    public override string ToString() => $"#{Id} {KitapAdi} → {UyeAdSoyad} ({Durum})";
}
