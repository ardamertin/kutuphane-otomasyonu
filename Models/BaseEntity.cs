using System.ComponentModel;

namespace KutuphaneOtomasyonu.Models;

/// <summary>
/// Tüm varlık (tablo) sınıflarının ortak atası. Birincil anahtar (Id) ve
/// doğrulama sözleşmesi burada tanımlanır; alt sınıflar kalıtım yoluyla devralır.
/// </summary>
public abstract class BaseEntity
{
    [DisplayName("No")]
    public int Id { get; set; }

    /// <summary>Henüz veritabanına kaydedilmemiş nesneler için true döner.</summary>
    [Browsable(false)]
    public bool YeniKayitMi => Id == 0;

    protected BaseEntity()
    {
    }

    protected BaseEntity(int id)
    {
        Id = id;
    }

    /// <summary>
    /// Nesnenin veritabanına yazılmadan önce geçerli olup olmadığını kontrol eder.
    /// Geçerliyse null, değilse kullanıcıya gösterilecek hata mesajını döndürür.
    /// </summary>
    public abstract string? Dogrula();
}
