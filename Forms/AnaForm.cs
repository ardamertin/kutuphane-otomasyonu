using KutuphaneOtomasyonu.Data;
using KutuphaneOtomasyonu.Models;

namespace KutuphaneOtomasyonu.Forms;

/// <summary>Karşılama paneli: özet istatistik kartları, hızlı erişim ve son ödünç hareketleri.</summary>
public class AnaForm : Form
{
    private readonly VeritabaniYoneticisi _db;

    private readonly IstatistikKarti _kartKitap = new("Toplam Kitap", Tema.Birincil);
    private readonly IstatistikKarti _kartUye = new("Toplam Üye", Tema.Mavi);
    private readonly IstatistikKarti _kartOdunc = new("Aktif Ödünç", Tema.Turuncu);
    private readonly IstatistikKarti _kartGeciken = new("Geciken", Tema.Kirmizi);
    private readonly DataGridView _gridSon = new();
    private readonly Label _lblTarih = new();

    public AnaForm(VeritabaniYoneticisi db)
    {
        _db = db;

        SuspendLayout();
        Tema.FormHazirla(this, "Kütüphane Otomasyonu", new Size(1280, 780));
        StartPosition = FormStartPosition.CenterScreen;
        ArayuzuOlustur();
        ResumeLayout(false);
        PerformLayout();

        Load += (_, _) => VerileriYenile();
    }

    private void ArayuzuOlustur()
    {
        // ---------- İçerik alanı ----------
        var icerik = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Padding = new Padding(30, 24, 30, 24),
            BackColor = Tema.Arkaplan
        };
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));  // karşılama
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 130)); // kartlar
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));  // "Hızlı Erişim"
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));  // kutucuklar
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));  // "Son hareketler"
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // tablo

        // Karşılama
        var karsilama = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };
        karsilama.Controls.Add(new Label
        {
            Text = "Hoş Geldiniz", Font = new Font("Segoe UI Semibold", 22F), ForeColor = Tema.Metin,
            AutoSize = true, Location = new Point(0, 0)
        });
        karsilama.Controls.Add(new Label
        {
            Text = "Kütüphanenizin anlık özeti — kitap, üye ve ödünç hareketleri tek ekranda.",
            ForeColor = Tema.Gri, AutoSize = true, Location = new Point(3, 44)
        });
        _lblTarih.AutoSize = true;
        _lblTarih.Font = Tema.YaziKalin;
        _lblTarih.ForeColor = Tema.Gri;
        _lblTarih.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        karsilama.Controls.Add(_lblTarih);
        karsilama.Resize += (_, _) => _lblTarih.Location = new Point(karsilama.Width - _lblTarih.Width, 14);
        icerik.Controls.Add(karsilama, 0, 0);

        // İstatistik kartları
        var kartlar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Margin = new Padding(0, 0, 0, 10) };
        for (var i = 0; i < 4; i++) kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        kartlar.Controls.Add(_kartKitap, 0, 0);
        kartlar.Controls.Add(_kartUye, 1, 0);
        kartlar.Controls.Add(_kartOdunc, 2, 0);
        kartlar.Controls.Add(_kartGeciken, 3, 0);
        _kartGeciken.Margin = new Padding(0);
        icerik.Controls.Add(kartlar, 0, 1);

        // Hızlı erişim
        icerik.Controls.Add(BolumBasligi("Hızlı Erişim"), 0, 2);
        var kutucuklar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Margin = new Padding(0) };
        for (var i = 0; i < 4; i++) kutucuklar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        kutucuklar.Controls.Add(Kutucuk("Kitap İşlemleri", "Ekle · Güncelle · Sil · Ara", Tema.Birincil, KitapFormuAc), 0, 0);
        kutucuklar.Controls.Add(Kutucuk("Üye İşlemleri", "Kayıt · Güncelle · Sil · Ara", Tema.Mavi, UyeFormuAc), 1, 0);
        kutucuklar.Controls.Add(Kutucuk("Ödünç İşlemleri", "Ödünç ver · İade al", Tema.Turuncu, OduncFormuAc), 2, 0);
        var sonKutucuk = Kutucuk("Raporlar", "Filtre · Popüler kitaplar", Tema.Mor, RaporFormuAc);
        sonKutucuk.Margin = new Padding(0);
        kutucuklar.Controls.Add(sonKutucuk, 3, 0);
        icerik.Controls.Add(kutucuklar, 0, 3);

        // Son hareketler
        icerik.Controls.Add(BolumBasligi("Son Ödünç Hareketleri"), 0, 4);
        Tema.GridStili(_gridSon);
        _gridSon.Margin = new Padding(0);
        _gridSon.CellFormatting += SatirRenklendir;
        icerik.Controls.Add(_gridSon, 0, 5);

        // ---------- Sol menü ----------
        var kenar = new Panel { Dock = DockStyle.Left, Width = 250, BackColor = Tema.Kenar };

        var logo = new Panel { Dock = DockStyle.Top, Height = 96, BackColor = Tema.Kenar };
        var logoIsaret = new Label
        {
            Text = "K", Font = new Font("Segoe UI Semibold", 18F), ForeColor = Color.White, BackColor = Tema.Birincil,
            TextAlign = ContentAlignment.MiddleCenter, Size = new Size(46, 46), Location = new Point(22, 25)
        };
        logo.Controls.Add(logoIsaret);
        logo.Controls.Add(new Label
        {
            Text = "Kütüphane", Font = new Font("Segoe UI Semibold", 14F), ForeColor = Color.White,
            AutoSize = true, Location = new Point(78, 22)
        });
        logo.Controls.Add(new Label
        {
            Text = "Otomasyon Sistemi", Font = Tema.KucukYazi, ForeColor = Tema.Gri,
            AutoSize = true, Location = new Point(80, 50)
        });

        var menu = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
            Padding = new Padding(0, 12, 0, 0), BackColor = Tema.Kenar
        };
        menu.Controls.Add(MenuEtiketi("MENÜ"));
        var anaSayfa = MenuButonu("Ana Sayfa", (_, _) => VerileriYenile());
        anaSayfa.BackColor = Tema.KenarHover;
        anaSayfa.ForeColor = Color.White;
        menu.Controls.Add(anaSayfa);
        menu.Controls.Add(MenuButonu("Kitap İşlemleri", (_, _) => KitapFormuAc()));
        menu.Controls.Add(MenuButonu("Üye İşlemleri", (_, _) => UyeFormuAc()));
        menu.Controls.Add(MenuButonu("Ödünç İşlemleri", (_, _) => OduncFormuAc()));
        menu.Controls.Add(MenuButonu("Raporlar", (_, _) => RaporFormuAc()));

        var cikis = MenuButonu("Çıkış", (_, _) => Close());
        cikis.Dock = DockStyle.Bottom;
        cikis.ForeColor = Color.FromArgb(252, 165, 165);

        kenar.Controls.Add(menu);
        kenar.Controls.Add(cikis);
        kenar.Controls.Add(logo);

        Controls.Add(icerik);
        Controls.Add(kenar);
    }

    private static Label BolumBasligi(string metin) => new()
    {
        Text = metin, Font = Tema.BolumBasligi, ForeColor = Tema.Metin, AutoSize = true,
        Anchor = AnchorStyles.Left | AnchorStyles.Bottom, Margin = new Padding(0, 0, 0, 8)
    };

    private static Label MenuEtiketi(string metin) => new()
    {
        Text = metin, Font = Tema.KucukKalin, ForeColor = Tema.Gri, AutoSize = true,
        Margin = new Padding(26, 4, 0, 8)
    };

    private static Button MenuButonu(string metin, EventHandler tikla)
    {
        var buton = new Button
        {
            Text = "   " + metin,
            Size = new Size(250, 48),
            FlatStyle = FlatStyle.Flat,
            BackColor = Tema.Kenar,
            ForeColor = Tema.KenarMetin,
            Font = Tema.Yazi,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(14, 0, 0, 0),
            Margin = new Padding(0),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        buton.FlatAppearance.BorderSize = 0;
        buton.FlatAppearance.MouseOverBackColor = Tema.KenarHover;
        buton.FlatAppearance.MouseDownBackColor = Tema.Birincil;
        buton.Click += tikla;
        return buton;
    }

    private static Button Kutucuk(string baslik, string aciklama, Color renk, Action ac)
    {
        var buton = Tema.Buton(baslik + "\n" + aciklama, renk);
        buton.Dock = DockStyle.Fill;
        buton.Margin = new Padding(0, 0, 16, 0);
        buton.TextAlign = ContentAlignment.MiddleLeft;
        buton.Padding = new Padding(18, 0, 0, 0);
        buton.Font = new Font("Segoe UI Semibold", 11F);
        buton.Click += (_, _) => ac();
        return buton;
    }

    private void SatirRenklendir(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || _gridSon.Rows[e.RowIndex].DataBoundItem is not OduncIslem islem || e.CellStyle == null) return;
        if (islem.GecikmedeMi)
        {
            e.CellStyle.BackColor = Tema.GecikmeArka;
            e.CellStyle.ForeColor = Tema.GecikmeMetin;
        }
        else if (_gridSon.Columns[e.ColumnIndex].Name == nameof(OduncIslem.Durum) && islem.Durum == OduncIslem.DurumIadeEdildi)
        {
            e.CellStyle.ForeColor = Tema.IadeMetin;
        }
    }

    /// <summary>Kartları ve son hareketler tablosunu veritabanından tazeler.</summary>
    public void VerileriYenile()
    {
        try
        {
            var ozet = _db.OzetGetir();
            _kartKitap.Guncelle(ozet.KitapCesidi, $"{ozet.ToplamKopya} kopya rafta");
            _kartUye.Guncelle(ozet.UyeSayisi, "kayıtlı öğrenci");
            _kartOdunc.Guncelle(ozet.AktifOdunc, "şu an ödünçteki kitap");
            _kartGeciken.Guncelle(ozet.Geciken, ozet.Geciken > 0 ? "teslim tarihi geçmiş!" : "gecikme yok");

            _gridSon.DataSource = _db.OduncIslemleriniGetir().Take(12).ToList();
            _gridSon.ClearSelection();
            Tema.KolonlariDuzenle(_gridSon, "Id", "UyeAdSoyad", "KitapAdi", "OduncTarihi", "SonTeslimTarihi",
                                  "IadeTarihi", "Durum", "GecikmeGunu");

            _lblTarih.Text = DateTime.Today.ToString("dd MMMM yyyy, dddd", Tema.Tr);
            _lblTarih.Location = new Point(_lblTarih.Parent!.Width - _lblTarih.Width, 14);
        }
        catch (Exception ex)
        {
            Tema.Hata(this, ex);
        }
    }

    private void FormAc(Form form)
    {
        using (form) form.ShowDialog(this);
        VerileriYenile();
    }

    private void KitapFormuAc() => FormAc(new KitapIslemleriForm(_db));
    private void UyeFormuAc() => FormAc(new UyeIslemleriForm(_db));
    private void OduncFormuAc() => FormAc(new OduncIslemlerForm(_db));
    private void RaporFormuAc() => FormAc(new RaporlarForm(_db));
}
