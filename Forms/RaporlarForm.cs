using KutuphaneOtomasyonu.Data;
using KutuphaneOtomasyonu.Models;

namespace KutuphaneOtomasyonu.Forms;

/// <summary>Dinamik filtreli ödünç raporu ve en çok ödünç alınan kitaplar (GROUP BY + COUNT).</summary>
public class RaporlarForm : Form
{
    private const string TumUyeler = "Tüm Üyeler";

    private readonly VeritabaniYoneticisi _db;
    private bool _yukleniyor = true;

    private readonly ComboBox _cmbDurum = new() { Width = 210, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _cmbUye = new() { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly CheckBox _chkTarih = new() { Text = "Tarih aralığı", AutoSize = true, Margin = new Padding(16, 6, 6, 0) };
    private readonly DateTimePicker _dtpBaslangic = new() { Width = 120, Format = DateTimePickerFormat.Short, Enabled = false };
    private readonly DateTimePicker _dtpBitis = new() { Width = 120, Format = DateTimePickerFormat.Short, Enabled = false };
    private readonly Button _btnTemizle = Tema.Buton("Temizle", Tema.Gri, 100, 32);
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
        Tema.FormHazirla(this, "Raporlar", new Size(1360, 780));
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
        var govde = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(20) };
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));

        // ---------- Sol: filtrelenebilir ödünç raporu ----------
        var sol = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = new Padding(0, 0, 18, 0) };
        sol.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        sol.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        sol.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sol.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        sol.Controls.Add(Tema.BolumEtiketi("Ödünç Hareketleri Raporu"), 0, 0);

        var filtreKart = Tema.KartPaneli(new Padding(18, 12, 18, 8));
        filtreKart.Margin = new Padding(0, 0, 0, 14);
        var filtreAkis = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true };
        _cmbDurum.Items.AddRange(new object[] { "Tümü", "Sadece Ödünçte Olanlar", "İade Edilenler", "Gecikenler" });
        _cmbDurum.SelectedIndex = 0;
        _dtpBaslangic.Value = DateTime.Today.AddMonths(-1);
        _dtpBitis.Value = DateTime.Today;

        filtreAkis.Controls.Add(FiltreEtiketi("Durum"));
        filtreAkis.Controls.Add(_cmbDurum);
        filtreAkis.Controls.Add(FiltreEtiketi("Üye", 16));
        filtreAkis.Controls.Add(_cmbUye);
        filtreAkis.SetFlowBreak(_cmbUye, true);
        filtreAkis.Controls.Add(_chkTarih);
        filtreAkis.Controls.Add(_dtpBaslangic);
        filtreAkis.Controls.Add(new Label { Text = "–", AutoSize = true, Margin = new Padding(6, 6, 6, 0) });
        filtreAkis.Controls.Add(_dtpBitis);
        _btnTemizle.Margin = new Padding(16, 0, 0, 0);
        filtreAkis.Controls.Add(_btnTemizle);
        _chkTarih.Margin = new Padding(0, 14, 8, 0);
        _dtpBaslangic.Margin = new Padding(0, 10, 0, 0);
        _dtpBitis.Margin = new Padding(0, 10, 0, 0);
        _btnTemizle.Margin = new Padding(16, 8, 0, 0);
        filtreKart.Controls.Add(filtreAkis);
        sol.Controls.Add(filtreKart, 0, 1);

        Tema.GridStili(_gridRapor);
        _gridRapor.Margin = new Padding(0);
        _gridRapor.CellFormatting += RaporSatirRenklendir;
        sol.Controls.Add(_gridRapor, 0, 2);

        _lblOzet.AutoSize = true;
        _lblOzet.Font = Tema.YaziKalin;
        _lblOzet.ForeColor = Tema.Gri;
        _lblOzet.Margin = new Padding(0, 10, 0, 0);
        sol.Controls.Add(_lblOzet, 0, 3);

        // ---------- Sağ: en popüler kitap ve sıralama ----------
        var sag = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = new Padding(0) };
        sag.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        sag.RowStyles.Add(new RowStyle(SizeType.Absolute, 168));
        sag.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        sag.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        sag.Controls.Add(Tema.BolumEtiketi("En Popüler Kitap"), 0, 0);

        var populerKart = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Mor, Margin = new Padding(0, 0, 0, 14) };
        populerKart.Controls.Add(new Label
        {
            Text = "EN ÇOK ÖDÜNÇ ALINAN", Font = Tema.KucukKalin, ForeColor = Color.FromArgb(221, 214, 254),
            AutoSize = true, Location = new Point(22, 16)
        });
        _lblPopulerAdi.Font = new Font("Segoe UI Semibold", 17F);
        _lblPopulerAdi.ForeColor = Color.White;
        _lblPopulerAdi.AutoSize = false;
        _lblPopulerAdi.AutoEllipsis = true;
        _lblPopulerAdi.Location = new Point(20, 38);
        _lblPopulerAdi.Size = new Size(440, 36);
        _lblPopulerAdi.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
        _lblPopulerYazar.ForeColor = Color.FromArgb(237, 233, 254);
        _lblPopulerYazar.AutoSize = true;
        _lblPopulerYazar.Location = new Point(23, 76);
        _lblPopulerSayi.Font = new Font("Segoe UI Semibold", 11F);
        _lblPopulerSayi.ForeColor = Tema.Mor;
        _lblPopulerSayi.BackColor = Color.White;
        _lblPopulerSayi.AutoSize = true;
        _lblPopulerSayi.Padding = new Padding(10, 5, 10, 5);
        _lblPopulerSayi.Location = new Point(22, 108);
        populerKart.Controls.Add(_lblPopulerAdi);
        populerKart.Controls.Add(_lblPopulerYazar);
        populerKart.Controls.Add(_lblPopulerSayi);
        sag.Controls.Add(populerKart, 0, 1);

        sag.Controls.Add(Tema.BolumEtiketi("En Çok Ödünç Alınan Kitaplar"), 0, 2);
        Tema.GridStili(_gridPopuler);
        _gridPopuler.Margin = new Padding(0);
        sag.Controls.Add(_gridPopuler, 0, 3);

        govde.Controls.Add(sol, 0, 0);
        govde.Controls.Add(sag, 1, 0);

        Controls.Add(govde);
        Controls.Add(Tema.BaslikPaneli("Raporlar", "Ödünç hareketlerini duruma, üyeye ve tarih aralığına göre filtreleyin.", Tema.Mor));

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

    private static Label FiltreEtiketi(string metin, int solBosluk = 0) => new()
    {
        Text = metin, Font = Tema.YaziKalin, AutoSize = true, Margin = new Padding(solBosluk, 6, 8, 0)
    };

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
            _lblOzet.Text = $"Toplam {sonuc.Count} kayıt   ·   Ödünçte: {oduncte}   ·   İade edilen: {iade}   ·   Geciken: {geciken}";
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
            sira.Width = 52;
            _gridPopuler.Columns["KitapAdi"]!.FillWeight = 160;
            _gridPopuler.Columns["Kategori"]!.Visible = false;
            _gridPopuler.Columns["OduncSayisi"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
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

    private void RaporSatirRenklendir(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || _gridRapor.Rows[e.RowIndex].DataBoundItem is not OduncIslem islem || e.CellStyle == null) return;
        if (islem.GecikmedeMi)
        {
            e.CellStyle.BackColor = Tema.GecikmeArka;
            e.CellStyle.ForeColor = Tema.GecikmeMetin;
        }
        else if (_gridRapor.Columns[e.ColumnIndex].Name == nameof(OduncIslem.Durum))
        {
            e.CellStyle.ForeColor = islem.Durum == OduncIslem.DurumIadeEdildi ? Tema.IadeMetin : Tema.Turuncu;
            e.CellStyle.Font = Tema.YaziKalin;
        }
    }
}
