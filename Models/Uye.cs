using System.ComponentModel;
using System.Text.RegularExpressions;

namespace KutuphaneOtomasyonu.Models;

/// <summary>Uyeler tablosundaki bir kaydı temsil eder.</summary>
public class Uye : BaseEntity
{
    [DisplayName("Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [DisplayName("Öğrenci No")]
    public string OgrenciNo { get; set; } = string.Empty;

    [DisplayName("Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [DisplayName("E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [DisplayName("Kayıt Tarihi")]
    public DateTime KayitTarihi { get; set; } = DateTime.Today;

    /// <summary>Parametresiz yapıcı metot.</summary>
    public Uye()
    {
    }

    /// <summary>Yeni üye kaydı için parametreli yapıcı metot.</summary>
    public Uye(string adSoyad, string ogrenciNo, string telefon, string eposta, DateTime kayitTarihi)
    {
        AdSoyad = (adSoyad ?? string.Empty).Trim();
        OgrenciNo = (ogrenciNo ?? string.Empty).Trim();
        Telefon = (telefon ?? string.Empty).Trim();
        Eposta = (eposta ?? string.Empty).Trim();
        KayitTarihi = kayitTarihi.Date;
    }

    /// <summary>Var olan (Id'si bilinen) bir üye için parametreli yapıcı metot.</summary>
    public Uye(int id, string adSoyad, string ogrenciNo, string telefon, string eposta, DateTime kayitTarihi)
        : this(adSoyad, ogrenciNo, telefon, eposta, kayitTarihi)
    {
        Id = id;
    }

    public override string? Dogrula()
    {
        if (string.IsNullOrWhiteSpace(AdSoyad)) return "Ad Soyad boş bırakılamaz.";
        if (string.IsNullOrWhiteSpace(OgrenciNo)) return "Öğrenci numarası boş bırakılamaz.";
        if (!Regex.IsMatch(OgrenciNo, @"^\d{4,15}$")) return "Öğrenci numarası yalnızca rakamlardan oluşmalı (4-15 hane).";
        if (Telefon.Length > 0 && !Regex.IsMatch(Telefon, @"^[0-9 ()+\-]{7,20}$")) return "Telefon numarası geçersiz.";
        if (Eposta.Length > 0 && !Regex.IsMatch(Eposta, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) return "E-posta adresi geçersiz.";
        if (KayitTarihi.Date > DateTime.Today) return "Kayıt tarihi ileri bir tarih olamaz.";
        return null;
    }

    public override string ToString() => $"{AdSoyad}  ({OgrenciNo})";
}
