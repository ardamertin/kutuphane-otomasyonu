using KutuphaneOtomasyonu.Data;
using KutuphaneOtomasyonu.Models;
using KutuphaneOtomasyonu.Theme;

namespace KutuphaneOtomasyonu.Forms;

/// <summary>Dinamik filtreli ödünç raporu ve en çok ödünç alınan kitaplar (GROUP BY + COUNT).</summary>
public class RaporlarForm : Form
{
    private const string TumUyeler = "Tüm Üyeler";

    private readonly VeritabaniYoneticisi _db;
    private bool _yukleniyor = true;

    private readonly ComboBox _cmbDurum = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _cmbUye = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly CheckBox _chkTarih = new() { Text = "Tarih aralığına göre filtrele" };
    private readonly KoyuTarihSecici _dtpBaslangic = new() { Enabled = false };
    private readonly KoyuTarihSecici _dtpBitis = new() { Enabled = false };
    private readonly Button _btnTemizle = Tema.NotrButon("Filtreleri Temizle", 180);
    private readonly DataGridView _gridRapor = new();
    private readonly DataGridView _gridPopuler = new();
    private readonly Label _lblOzet = new();
    private readonly Label _lblPopulerAdi = new();
    private readonly Label _lblPopulerYazar = new();
    private readonly Label _lblPopulerSayi = new();

    public RaporlarForm(VeritabaniYoneticisi db)
    {
        _db = db;

        SuspendLayout();
        Tema.FormHazirla(this, "Raporlar", new Size(1300, 780));
        ArayuzuOlustur();
        ResumeLayout(false);
        PerformLayout();

        Load += (_, _) =>
        {
            UyeleriDoldur();
            _yukleniyor = false;
            Filtrele();
            PopulerKitaplariGoster();
        };
    }

    private void ArayuzuOlustur()
    {
        var govde = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(24, 18, 24, 18) };
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 162)); // filtre kartı
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));  // rapor başlığı + özet
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 56));   // rapor tablosu
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));  // popüler başlık
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 44));   // popüler kart + tablo

        // ---------- Üst: 2 satırlı kompakt filtre kartı ----------
        _cmbDurum.Items.AddRange(new object[] { "Tümü", "Sadece Ödünçte Olanlar", "İade Edilenler", "Gecikenler" });
        _cmbDurum.SelectedIndex = 0;
        _dtpBaslangic.Value = DateTime.Today.AddMonths(-1);
        _dtpBitis.Value = DateTime.Today;

        var kart = Tema.KompaktFormKarti(3, 200);
        kart.Controls.Add(Tema.AlanBlogu("Durum", _cmbDurum), 0, 0);
        kart.Controls.Add(Tema.AlanBlogu("Üye", _cmbUye), 1, 0);
        kart.Controls.Add(new Label
        {
            Text = "Filtreler değiştikçe rapor\notomatik olarak yenilenir.",
            ForeColor = Tema.Soluk, Font = Tema.Kucuk, AutoSize = true, Margin = new Padding(0, 26, 0, 0)
        }, 2, 0);
        kart.Controls.Add(Tema.ButonGrubu(_btnTemizle), 3, 0);
        kart.Controls.Add(Tema.AlanBlogu("Tarih Filtresi", _chkTarih), 0, 1);
        kart.Controls.Add(Tema.AlanBlogu("Başlangıç (ödünç tarihi)", _dtpBaslangic), 1, 1);
        kart.Controls.Add(Tema.AlanBlogu("Bitiş (ödünç tarihi)", _dtpBitis), 2, 1);
        govde.Controls.Add(kart, 0, 0);

        // ---------- Rapor başlığı + özet ----------
        var raporBasligi = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        raporBasligi.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raporBasligi.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        raporBasligi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        raporBasligi.Controls.Add(Tema.BolumEtiketi("Ödünç Hareketleri Raporu"), 0, 0);
        _lblOzet.AutoSize = true;
        _lblOzet.Font = Tema.NormalKalin;
        _lblOzet.ForeColor = Tema.Ikincil;
        _lblOzet.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
        _lblOzet.Margin = new Padding(0, 0, 0, 10);
        raporBasligi.Controls.Add(_lblOzet, 1, 0);
        govde.Controls.Add(raporBasligi, 0, 1);

        Tema.GridStili(_gridRapor);
        _gridRapor.CellFormatting += (_, e) => Tema.OduncSatiriBoya(_gridRapor, e);
        govde.Controls.Add(_gridRapor, 0, 2);

        // ---------- En çok ödünç alınanlar ----------
        var populerBaslik = Tema.BolumEtiketi("En Çok Ödünç Alınan Kitaplar");
        populerBaslik.Margin = new Padding(0, 0, 0, 8);
        govde.Controls.Add(populerBaslik, 0, 3);

        var populerSerit = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        populerSerit.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        populerSerit.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 380));
        populerSerit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        populerSerit.Controls.Add(PopulerKarti(), 0, 0);
        Tema.GridStili(_gridPopuler);
        populerSerit.Controls.Add(_gridPopuler, 1, 0);
        govde.Controls.Add(populerSerit, 0, 4);

        Controls.Add(govde);
        Controls.Add(Tema.BaslikPaneli("Raporlar", "Ödünç hareketlerini duruma, üyeye ve tarih aralığına göre filtreleyin; en popüler kitapları görün."));

        _cmbDurum.SelectedIndexChanged += (_, _) => Filtrele();
        _cmbUye.SelectedIndexChanged += (_, _) => Filtrele();
        _chkTarih.CheckedChanged += (_, _) =>
        {
            _dtpBaslangic.Enabled = _dtpBitis.Enabled = _chkTarih.Checked;
            Filtrele();
        };
        _dtpBaslangic.ValueChanged += (_, _) => Filtrele();
        _dtpBitis.ValueChanged += (_, _) => Filtrele();
        _btnTemizle.Click += (_, _) => FiltreleriTemizle();
    }

    /// <summary>En popüler kitabı ve ödünç sayısını öne çıkaran bilgi kartı.</summary>
    private Panel PopulerKarti()
    {
        var kart = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Kart, Margin = new Padding(0, 0, 16, 0) };
        kart.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 4, BackColor = Tema.Zumrut });
        kart.Controls.Add(new Label
        {
            Text = "★  EN POPÜLER KİTAP", Font = Tema.KucukKalin, ForeColor = Tema.Zumrut,
            AutoSize = true, Location = new Point(24, 20)
        });
        _lblPopulerAdi.Font = Tema.Gosterim(17F);
        _lblPopulerAdi.ForeColor = Tema.Baslik;
        _lblPopulerAdi.AutoSize = false;
        _lblPopulerAdi.AutoEllipsis = true;
        _lblPopulerAdi.Location = new Point(22, 44);
        _lblPopulerAdi.Size = new Size(336, 38);
        _lblPopulerYazar.ForeColor = Tema.Ikincil;
        _lblPopulerYazar.AutoSize = false;
        _lblPopulerYazar.AutoEllipsis = true;
        _lblPopulerYazar.Location = new Point(24, 84);
        _lblPopulerYazar.Size = new Size(334, 22);
        _lblPopulerSayi.Font = Tema.Kalin(11F);
        _lblPopulerSayi.ForeColor = Tema.KoyuMetin;
        _lblPopulerSayi.BackColor = Tema.Zumrut;
        _lblPopulerSayi.AutoSize = true;
        _lblPopulerSayi.Padding = new Padding(10, 6, 10, 6);
        _lblPopulerSayi.Location = new Point(24, 120);
        kart.Controls.Add(_lblPopulerAdi);
        kart.Controls.Add(_lblPopulerYazar);
        kart.Controls.Add(_lblPopulerSayi);
        return kart;
    }

    private void UyeleriDoldur()
    {
        try
        {
            _cmbUye.Items.Clear();
            _cmbUye.Items.Add(TumUyeler);
            foreach (var uye in _db.UyeleriGetir().OrderBy(u => u.AdSoyad, StringComparer.Create(Tema.Tr, true)))
                _cmbUye.Items.Add(uye);
            _cmbUye.SelectedIndex = 0;
        }
        catch (Exception ex) { Tema.Hata(this, ex); }
    }

    private void FiltreleriTemizle()
    {
        _yukleniyor = true;
        _cmbDurum.SelectedIndex = 0;
        _cmbUye.SelectedIndex = 0;
        _chkTarih.Checked = false;
        _dtpBaslangic.Value = DateTime.Today.AddMonths(-1);
        _dtpBitis.Value = DateTime.Today;
        _yukleniyor = false;
        Filtrele();
    }

    /// <summary>Seçili filtrelere göre raporu yeniden oluşturur (her filtre değişiminde otomatik çalışır).</summary>
    private void Filtrele()
    {
        if (_yukleniyor) return;
        try
        {
            var durum = _cmbDurum.SelectedIndex switch
            {
                1 => RaporDurumu.Oduncte,
                2 => RaporDurumu.IadeEdildi,
                3 => RaporDurumu.Geciken,
                _ => RaporDurumu.Tumu
            };
            int? uyeId = _cmbUye.SelectedItem is Uye uye ? uye.Id : null;
            DateTime? baslangic = null, bitis = null;
            if (_chkTarih.Checked)
            {
                baslangic = _dtpBaslangic.Value.Date;
                bitis = _dtpBitis.Value.Date;
                if (baslangic > bitis) (baslangic, bitis) = (bitis, baslangic);
            }

            var sonuc = _db.OduncIslemleriniGetir(durum, uyeId, baslangic, bitis);
            _gridRapor.DataSource = sonuc;
            Tema.KolonlariDuzenle(_gridRapor, "Id", "UyeAdSoyad", "KitapAdi", "OduncTarihi", "SonTeslimTarihi",
                                  "IadeTarihi", "Durum", "GecikmeGunu");
            _gridRapor.ClearSelection();

            var oduncte = sonuc.Count(o => o.Durum == OduncIslem.DurumOduncte);
            var iade = sonuc.Count - oduncte;
            var geciken = sonuc.Count(o => o.GecikmedeMi);
            _lblOzet.Text = $"{sonuc.Count} kayıt   ·   Ödünçte {oduncte}   ·   İade edilen {iade}   ·   Geciken {geciken}";
        }
        catch (Exception ex) { Tema.Hata(this, ex); }
    }

    private void PopulerKitaplariGoster()
    {
        try
        {
            var liste = _db.EnCokOduncAlinanKitaplar(10);
            _gridPopuler.DataSource = liste;
            Tema.KolonlariDuzenle(_gridPopuler, "Sira", "KitapAdi", "Yazar", "Kategori", "OduncSayisi");
            var sira = _gridPopuler.Columns["Sira"]!;
            sira.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            sira.Width = 64;
            var sayi = _gridPopuler.Columns["OduncSayisi"]!;
            sayi.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            sayi.DefaultCellStyle.ForeColor = Tema.Zumrut;
            sayi.DefaultCellStyle.Font = Tema.NormalKalin;
            _gridPopuler.ClearSelection();

            if (liste.Count > 0)
            {
                var enIyi = liste[0];
                _lblPopulerAdi.Text = enIyi.KitapAdi;
                _lblPopulerYazar.Text = $"{enIyi.Yazar}  ·  {enIyi.Kategori}";
                _lblPopulerSayi.Text = $"{enIyi.OduncSayisi} kez ödünç alındı";
            }
            else
            {
                _lblPopulerAdi.Text = "Henüz ödünç kaydı yok";
                _lblPopulerYazar.Text = "İlk ödünç işleminden sonra burada görünecek.";
                _lblPopulerSayi.Text = "0 kez";
            }
        }
        catch (Exception ex) { Tema.Hata(this, ex); }
    }
}
