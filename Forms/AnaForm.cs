using KutuphaneOtomasyonu.Data;
using KutuphaneOtomasyonu.Models;
using KutuphaneOtomasyonu.Theme;
using Timer = System.Windows.Forms.Timer;

namespace KutuphaneOtomasyonu.Forms;

/// <summary>
/// Yönetim paneli: solda sabit dikey navigasyon menüsü, sağda başlık + canlı saat,
/// 2x2 özet istatistik kartları ve "Son Ödünç İşlemleri" canlı tablosu.
/// </summary>
public class AnaForm : Form
{
    private const int CanliYenilemeSaniyesi = 30;

    private readonly VeritabaniYoneticisi _db;

    private readonly IstatistikKarti _kartKitap = new("Toplam Kitap", "K", Tema.Zumrut);
    private readonly IstatistikKarti _kartUye = new("Kayıtlı Üye", "Ü", Tema.ZumrutAcik);
    private readonly IstatistikKarti _kartOdunc = new("Aktif Ödünç", "Ö", Tema.Kehribar);
    private readonly IstatistikKarti _kartGeciken = new("Geciken İade", "!", Tema.Mercan);
    private readonly DataGridView _gridSon = new();
    private readonly Label _lblSaat = new();
    private readonly Label _lblTarih = new();
    private readonly Label _lblSonGuncelleme = new();
    private readonly Timer _saatZamanlayici = new() { Interval = 1000 };
    private readonly Timer _canliZamanlayici = new() { Interval = CanliYenilemeSaniyesi * 1000 };

    public AnaForm(VeritabaniYoneticisi db)
    {
        _db = db;

        SuspendLayout();
        Tema.FormHazirla(this, "Marmara Teknik Kütüphane Yönetim Sistemi", new Size(1300, 780));
        StartPosition = FormStartPosition.CenterScreen;
        ArayuzuOlustur();
        ResumeLayout(false);
        PerformLayout();

        _saatZamanlayici.Tick += (_, _) => SaatiGuncelle();
        _canliZamanlayici.Tick += (_, _) => VerileriYenile();
        Load += (_, _) =>
        {
            SaatiGuncelle();
            VerileriYenile();
            _saatZamanlayici.Start();
            _canliZamanlayici.Start();
        };
        FormClosed += (_, _) =>
        {
            _saatZamanlayici.Dispose();
            _canliZamanlayici.Dispose();
        };
    }

    private void ArayuzuOlustur()
    {
        // ================= Sağ: Yönetim Paneli (Dashboard) =================
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
            Padding = new Padding(32, 22, 32, 24), BackColor = Tema.Arkaplan
        };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));   // başlık + saat
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 336));  // 2x2 kartlar
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));   // tablo başlığı
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // canlı tablo

        // --- Başlık ve saat/tarih göstergesi ---
        var ust = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        ust.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));

        var baslikAlani = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };
        baslikAlani.Controls.Add(new Label
        {
            Text = "YÖNETİM PANELİ", Font = Tema.KucukKalin, ForeColor = Tema.Zumrut, AutoSize = true,
            Location = new Point(2, 4)
        });
        baslikAlani.Controls.Add(new Label
        {
            Text = "Marmara Teknik Kütüphane Yönetim Sistemi", Font = Tema.Gosterim(19F), ForeColor = Tema.Baslik,
            AutoSize = true, Location = new Point(0, 24)
        });
        baslikAlani.Controls.Add(new Label
        {
            Text = "Koleksiyon, üyeler ve ödünç hareketlerinin anlık özeti", Font = Tema.Yazi(9.5F),
            ForeColor = Tema.Ikincil, AutoSize = true, Location = new Point(2, 62)
        });

        var saatAlani = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0), BackColor = Tema.Arkaplan };
        _lblSaat.Font = Tema.Gosterim(24F);
        _lblSaat.ForeColor = Tema.Baslik;
        _lblSaat.TextAlign = ContentAlignment.MiddleRight;
        _lblSaat.Dock = DockStyle.Top;
        _lblSaat.Height = 50;
        _lblTarih.Font = Tema.Yazi(9.5F);
        _lblTarih.ForeColor = Tema.Ikincil;
        _lblTarih.TextAlign = ContentAlignment.TopRight;
        _lblTarih.Dock = DockStyle.Top;
        _lblTarih.Height = 24;
        saatAlani.Controls.Add(_lblTarih);
        saatAlani.Controls.Add(_lblSaat);

        ust.Controls.Add(baslikAlani, 0, 0);
        ust.Controls.Add(saatAlani, 1, 0);
        panel.Controls.Add(ust, 0, 0);

        // --- 2x2 geniş özet kartları ---
        var kartlar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Margin = new Padding(0) };
        kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        kartlar.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        kartlar.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        _kartKitap.Margin = new Padding(0, 0, 8, 8);
        _kartUye.Margin = new Padding(8, 0, 0, 8);
        _kartOdunc.Margin = new Padding(0, 8, 8, 0);
        _kartGeciken.Margin = new Padding(8, 8, 0, 0);
        kartlar.Controls.Add(_kartKitap, 0, 0);
        kartlar.Controls.Add(_kartUye, 1, 0);
        kartlar.Controls.Add(_kartOdunc, 0, 1);
        kartlar.Controls.Add(_kartGeciken, 1, 1);
        panel.Controls.Add(kartlar, 0, 1);

        // --- Canlı tablo başlığı ---
        var tabloBasligi = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        tabloBasligi.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tabloBasligi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tabloBasligi.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tabloBasligi.Controls.Add(Tema.BolumEtiketi("Son Ödünç İşlemleri"), 0, 0);
        _lblSonGuncelleme.AutoSize = true;
        _lblSonGuncelleme.Font = Tema.Kucuk;
        _lblSonGuncelleme.ForeColor = Tema.Zumrut;
        _lblSonGuncelleme.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
        _lblSonGuncelleme.Margin = new Padding(0, 0, 0, 10);
        tabloBasligi.Controls.Add(_lblSonGuncelleme, 1, 0);
        panel.Controls.Add(tabloBasligi, 0, 2);

        Tema.GridStili(_gridSon);
        _gridSon.CellFormatting += (_, e) => Tema.OduncSatiriBoya(_gridSon, e);
        panel.Controls.Add(_gridSon, 0, 3);

        // ================= Sol: Dikey navigasyon menüsü (Sidebar) =================
        var kenar = new Panel { Dock = DockStyle.Left, Width = 248, BackColor = Tema.Kart };

        var marka = new Panel { Dock = DockStyle.Top, Height = 100, BackColor = Tema.Kart };
        marka.Controls.Add(new Label
        {
            Text = "MTK", Font = Tema.Gosterim(12F), ForeColor = Tema.KoyuMetin, BackColor = Tema.Zumrut,
            TextAlign = ContentAlignment.MiddleCenter, Size = new Size(48, 48), Location = new Point(22, 26)
        });
        marka.Controls.Add(new Label
        {
            Text = "Marmara Teknik", Font = Tema.Gosterim(12.5F), ForeColor = Tema.Baslik,
            AutoSize = true, Location = new Point(80, 26)
        });
        marka.Controls.Add(new Label
        {
            Text = "Kütüphane Sistemi", Font = Tema.Kucuk, ForeColor = Tema.Ikincil,
            AutoSize = true, Location = new Point(81, 52)
        });

        var menu = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
            Padding = new Padding(0, 8, 0, 0), BackColor = Tema.Kart
        };
        menu.Controls.Add(MenuEtiketi("GENEL"));
        menu.Controls.Add(MenuButonu("Yönetim Paneli", "▣", (_, _) => VerileriYenile(), aktif: true));
        menu.Controls.Add(MenuEtiketi("İŞLEMLER"));
        menu.Controls.Add(MenuButonu("Kitap İşlemleri", "▤", (_, _) => FormAc(new KitapIslemleriForm(_db))));
        menu.Controls.Add(MenuButonu("Üye İşlemleri", "◉", (_, _) => FormAc(new UyeIslemleriForm(_db))));
        menu.Controls.Add(MenuButonu("Ödünç İşlemleri", "⇄", (_, _) => FormAc(new OduncIslemlerForm(_db))));
        menu.Controls.Add(MenuEtiketi("ANALİZ"));
        menu.Controls.Add(MenuButonu("Raporlar", "▥", (_, _) => FormAc(new RaporlarForm(_db))));

        var alt = new Panel { Dock = DockStyle.Bottom, Height = 92, BackColor = Tema.Kart };
        var cikis = MenuButonu("Çıkış", "⏻", (_, _) => Close());
        cikis.ForeColor = Tema.GecikmeMetin;
        cikis.Location = new Point(0, 0);
        alt.Controls.Add(cikis);
        alt.Controls.Add(new Label
        {
            Text = "v2.0  ·  SQLite  ·  kutuphane.db", Font = Tema.Kucuk, ForeColor = Tema.Soluk,
            AutoSize = true, Location = new Point(24, 60)
        });

        kenar.Controls.Add(menu);
        kenar.Controls.Add(alt);
        kenar.Controls.Add(marka);
        kenar.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 1, BackColor = Tema.Cizgi });

        Controls.Add(panel);
        Controls.Add(kenar);
    }

    private static Label MenuEtiketi(string metin) => new()
    {
        Text = metin, Font = Tema.KucukKalin, ForeColor = Tema.Soluk, AutoSize = true,
        Margin = new Padding(24, 14, 0, 6)
    };

    private static Button MenuButonu(string metin, string simge, EventHandler tikla, bool aktif = false)
    {
        var buton = new Button
        {
            Text = $"  {simge}    {metin}",
            Size = new Size(247, 46),
            FlatStyle = FlatStyle.Flat,
            BackColor = aktif ? Tema.KartAcik : Tema.Kart,
            ForeColor = aktif ? Tema.Zumrut : Tema.Ikincil,
            Font = aktif ? Tema.NormalKalin : Tema.Normal,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0),
            Margin = new Padding(0),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        buton.FlatAppearance.BorderSize = 0;
        buton.FlatAppearance.MouseOverBackColor = Tema.KartAcik;
        buton.FlatAppearance.MouseDownBackColor = Tema.GirisOdak;
        if (aktif) buton.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 4, BackColor = Tema.Zumrut });
        buton.MouseEnter += (_, _) => { if (!aktif) buton.ForeColor = Tema.Baslik; };
        buton.MouseLeave += (_, _) => { if (!aktif) buton.ForeColor = Tema.Ikincil; };
        buton.Click += tikla;
        return buton;
    }

    private void SaatiGuncelle()
    {
        var simdi = DateTime.Now;
        _lblSaat.Text = simdi.ToString("HH:mm:ss", Tema.Tr);
        _lblTarih.Text = simdi.ToString("d MMMM yyyy, dddd", Tema.Tr);
    }

    /// <summary>Kartları ve canlı tabloyu veritabanından tazeler.</summary>
    public void VerileriYenile()
    {
        try
        {
            var ozet = _db.OzetGetir();
            var aktifKayitlar = _db.OduncIslemleriniGetir(RaporDurumu.Oduncte);
            var aktifUye = aktifKayitlar.Select(o => o.UyeId).Distinct().Count();
            var toplamKopya = ozet.ToplamKopya + ozet.AktifOdunc;

            _kartKitap.Guncelle(ozet.KitapCesidi, $"{ozet.ToplamKopya} kopya rafta, {ozet.AktifOdunc} kopya dolaşımda",
                                Oran(ozet.ToplamKopya, toplamKopya), "Raf doluluğu");
            _kartUye.Guncelle(ozet.UyeSayisi, $"{aktifUye} üyenin elinde kitap var",
                              Oran(aktifUye, ozet.UyeSayisi), "Aktif okur");
            _kartOdunc.Guncelle(ozet.AktifOdunc, ozet.Geciken > 0 ? $"{ozet.Geciken} kayıt teslim tarihini aştı" : "Tüm ödünçler zamanında",
                                Oran(ozet.AktifOdunc, toplamKopya), "Dolaşım oranı");
            _kartGeciken.Guncelle(ozet.Geciken, ozet.Geciken > 0 ? "İade hatırlatması gönderilmeli" : "Gecikmiş iade yok",
                                  Oran(ozet.Geciken, ozet.AktifOdunc), "Gecikme oranı");

            _gridSon.DataSource = _db.OduncIslemleriniGetir().Take(10).ToList();
            Tema.KolonlariDuzenle(_gridSon, "Id", "UyeAdSoyad", "KitapAdi", "OduncTarihi", "SonTeslimTarihi",
                                  "IadeTarihi", "Durum", "GecikmeGunu");
            _gridSon.ClearSelection();

            _lblSonGuncelleme.Text = $"●  Canlı  ·  son güncelleme {DateTime.Now:HH:mm:ss}  ·  {CanliYenilemeSaniyesi} sn'de bir yenilenir";
        }
        catch (Exception ex)
        {
            _canliZamanlayici.Stop();
            Tema.Hata(this, ex);
        }
    }

    private static float Oran(int pay, int payda) => payda <= 0 ? 0F : (float)pay / payda;

    private void FormAc(Form form)
    {
        using (form) form.ShowDialog(this);
        VerileriYenile();
    }
}
